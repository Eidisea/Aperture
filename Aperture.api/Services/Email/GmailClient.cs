using System.Net.Http.Headers;
using System.Text.Json;

namespace Aperture.Api.Services.Email
{
    /// <summary>
    /// Phase 8 (D7) configuration. Email:TestMode defaults to true and only the person running the API can turn it off; a store
    /// setting can't. Google:ClientId and Google:ClientSecret (a Desktop app OAuth client) and Email:TestRecipients come from
    /// dotnet user-secrets on the laptop, the host's configuration when hosted (docs\GMAIL-SETUP.md).
    /// </summary>
    public sealed class EmailOptions
    {
        public bool TestMode { get; init; } = true;
        public string[] TestRecipients { get; init; } = Array.Empty<string>();
        /// <summary>The address the unsubscribe link starts with; empty = the API's own address as the request reached it.</summary>
        public string? PublicBaseUrl { get; init; }
        public string? ClientId { get; init; }
        public string? ClientSecret { get; init; }
        /// <summary>Development only: answer Gmail calls with <see cref="FakeGmailClient"/> (the phase 8 check scripts).</summary>
        public bool UseFakeGmail { get; init; }

        public bool HasGoogleClient => UseFakeGmail || (!string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret));

        public static EmailOptions From(IConfiguration c) => new()
        {
            TestMode = c.GetValue("Email:TestMode", true),
            TestRecipients = (c["Email:TestRecipients"] ?? "").Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            PublicBaseUrl = c["Email:PublicBaseUrl"],
            ClientId = c["Google:ClientId"],
            ClientSecret = c["Google:ClientSecret"],
            UseFakeGmail = c.GetValue("Email:UseFakeGmail", false)
        };
    }

    /// <summary>Why a Google call failed, in the terms the screens need.</summary>
    public enum GmailFailure { InvalidGrant, Busy, DailyLimit, Rejected }

    public sealed class GmailException : Exception
    {
        public GmailFailure Failure { get; }
        public string Code { get; }
        public GmailException(GmailFailure failure, string code, string message) : base(message) { Failure = failure; Code = code; }

        /// <summary>The words a manager sees for this failure.</summary>
        public string ForPeople => Failure switch
        {
            GmailFailure.InvalidGrant => "Gmail needs reconnecting in Store settings.",
            GmailFailure.Busy => "Gmail is busy. Try again in a minute.",
            GmailFailure.DailyLimit => "Gmail's daily sending limit is reached. Try again tomorrow.",
            _ => "Gmail refused this email (" + Code + ")."
        };
    }

    internal sealed record GoogleTokens(string AccessToken, int ExpiresInSeconds, string? RefreshToken);

    /// <summary>The three Google calls the API makes: the code exchange, the refresh, the send (and a best-effort revoke).</summary>
    internal interface IGmailClient
    {
        string AuthorizationUrl(string redirectUri, string codeChallenge, string state);
        Task<GoogleTokens> ExchangeCodeAsync(string code, string codeVerifier, string redirectUri, CancellationToken ct);
        Task<GoogleTokens> RefreshAsync(string refreshToken, CancellationToken ct);
        /// <summary>Sends one RFC 2822 message; returns Gmail's message id.</summary>
        Task<string> SendAsync(string accessToken, string mime, CancellationToken ct);
        Task RevokeAsync(string token, CancellationToken ct);
    }

    /// <summary>Google's OAuth and Gmail REST endpoints over one HttpClient (no Google SDK: two endpoints and a MIME string).</summary>
    internal sealed class GmailClient : IGmailClient
    {
        public const string Scope = "https://www.googleapis.com/auth/gmail.send";
        private const string AuthEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
        private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
        private const string RevokeEndpoint = "https://oauth2.googleapis.com/revoke";
        private const string SendEndpoint = "https://gmail.googleapis.com/gmail/v1/users/me/messages/send";
        private readonly HttpClient _http;
        private readonly EmailOptions _options;

        public GmailClient(HttpClient http, EmailOptions options) { _http = http; _options = options; }

        public string AuthorizationUrl(string redirectUri, string codeChallenge, string state) =>
            AuthEndpoint + "?" + string.Join("&", new[]
            {
                ("client_id", _options.ClientId!), ("redirect_uri", redirectUri), ("response_type", "code"), ("scope", Scope),
                ("code_challenge", codeChallenge), ("code_challenge_method", "S256"), ("state", state),
                ("access_type", "offline"), ("prompt", "consent")
            }.Select(p => p.Item1 + "=" + Uri.EscapeDataString(p.Item2)));

        public Task<GoogleTokens> ExchangeCodeAsync(string code, string codeVerifier, string redirectUri, CancellationToken ct) =>
            TokenAsync(new()
            {
                ["code"] = code, ["code_verifier"] = codeVerifier, ["redirect_uri"] = redirectUri, ["grant_type"] = "authorization_code",
                ["client_id"] = _options.ClientId!, ["client_secret"] = _options.ClientSecret!
            }, ct);

        public Task<GoogleTokens> RefreshAsync(string refreshToken, CancellationToken ct) =>
            TokenAsync(new()
            {
                ["refresh_token"] = refreshToken, ["grant_type"] = "refresh_token",
                ["client_id"] = _options.ClientId!, ["client_secret"] = _options.ClientSecret!
            }, ct);

        private async Task<GoogleTokens> TokenAsync(Dictionary<string, string> form, CancellationToken ct)
        {
            using var response = await _http.PostAsync(TokenEndpoint, new FormUrlEncodedContent(form), ct);
            var text = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode) throw Failure((int)response.StatusCode, text);
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            return new GoogleTokens(root.GetProperty("access_token").GetString()!,
                root.TryGetProperty("expires_in", out var e) ? e.GetInt32() : 3600,
                root.TryGetProperty("refresh_token", out var r) ? r.GetString() : null);
        }

        public async Task<string> SendAsync(string accessToken, string mime, CancellationToken ct)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, SendEndpoint)
            {
                Content = JsonContent.Create(new { raw = EmailComposer.Base64Url(System.Text.Encoding.UTF8.GetBytes(mime)) })
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await _http.SendAsync(request, ct);
            var text = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode) throw Failure((int)response.StatusCode, text);
            using var doc = JsonDocument.Parse(text);
            return doc.RootElement.GetProperty("id").GetString()!;
        }

        public async Task RevokeAsync(string token, CancellationToken ct)
        {
            try { using var _ = await _http.PostAsync(RevokeEndpoint, new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = token }), ct); }
            catch (HttpRequestException) { }   // best effort: the row is deleted either way
        }

        /// <summary>Google's error body to a failure kind. Only the error code is kept (never the body, which may echo a token).</summary>
        private static GmailException Failure(int status, string body)
        {
            var code = "http_" + status;
            try
            {
                using var doc = JsonDocument.Parse(body);
                var err = doc.RootElement.GetProperty("error");
                if (err.ValueKind == JsonValueKind.String) code = err.GetString()!;   // OAuth: {"error":"invalid_grant"}
                else if (err.TryGetProperty("errors", out var list) && list.GetArrayLength() > 0 && list[0].TryGetProperty("reason", out var reason))
                    code = reason.GetString()!;                                    // Gmail: {"error":{"errors":[{"reason":"rateLimitExceeded"}]}}
            }
            catch (Exception) { }
            if (code is "invalid_grant" || status == 401) return new GmailException(GmailFailure.InvalidGrant, code, "invalid_grant");
            if (code is "dailyLimitExceeded" or "quotaExceeded") return new GmailException(GmailFailure.DailyLimit, code, code);
            if (status == 429 || status >= 500 || code is "rateLimitExceeded" or "userRateLimitExceeded" or "backendError")
                return new GmailException(GmailFailure.Busy, code, code);
            return new GmailException(GmailFailure.Rejected, code, code);
        }
    }

    /// <summary>
    /// Development only (Email:UseFakeGmail, refused outside Development): answers like Google without the network, so the phase 8
    /// checks run before the user has made a Google client. Code "bad-code" gives invalid_grant at the exchange; a code
    /// containing "expired" gives a connection whose sends and refreshes answer invalid_grant; a recipient containing "gmail-busy"
    /// gives a 429 once per message.
    /// </summary>
    internal sealed class FakeGmailClient : IGmailClient
    {
        private static readonly HashSet<string> BusyOnce = new();

        public string AuthorizationUrl(string redirectUri, string codeChallenge, string state) =>
            redirectUri + "?code=fake-code&state=" + Uri.EscapeDataString(state);

        public Task<GoogleTokens> ExchangeCodeAsync(string code, string codeVerifier, string redirectUri, CancellationToken ct) =>
            code == "bad-code" ? throw new GmailException(GmailFailure.InvalidGrant, "invalid_grant", "invalid_grant")
                : Task.FromResult(new GoogleTokens((code.Contains("expired") ? "fake-access-expired-" : "fake-access-") + Guid.NewGuid().ToString("N"), 3600,
                    (code.Contains("expired") ? "fake-refresh-expired-" : "fake-refresh-") + Guid.NewGuid().ToString("N")));

        public Task<GoogleTokens> RefreshAsync(string refreshToken, CancellationToken ct) =>
            refreshToken.Contains("expired") ? throw new GmailException(GmailFailure.InvalidGrant, "invalid_grant", "invalid_grant")
                : Task.FromResult(new GoogleTokens("fake-access-" + Guid.NewGuid().ToString("N"), 3600, null));

        public Task<string> SendAsync(string accessToken, string mime, CancellationToken ct)
        {
            if (accessToken.Contains("expired")) throw new GmailException(GmailFailure.InvalidGrant, "invalid_grant", "invalid_grant");
            var to = mime.Split("\r\n").FirstOrDefault(l => l.StartsWith("To: ")) ?? "";
            if (to.Contains("gmail-busy"))
                lock (BusyOnce) if (BusyOnce.Add(mime.GetHashCode().ToString())) throw new GmailException(GmailFailure.Busy, "rateLimitExceeded", "rateLimitExceeded");
            return Task.FromResult("fake-" + Guid.NewGuid().ToString("N")[..16]);
        }

        public Task RevokeAsync(string token, CancellationToken ct) => Task.CompletedTask;
    }
}

namespace Aperture.Api.Services.Email
{
    /// <summary>
    /// The server key (Secrets:MasterKey) as the email routes see it: Protector is null when the key is missing or not 32 bytes,
    /// and those routes then answer 503 "Email isn't set up on the server" instead of the API failing to start.
    /// </summary>
    public sealed class ServerKey
    {
        public Aperture.Infrastructure.Security.SecretProtector? Protector { get; }
        public ServerKey(IConfiguration c) => Protector = Aperture.Infrastructure.Security.SecretProtector.FromBase64(c[Aperture.Infrastructure.Security.SecretProtector.ConfigKey]);
    }
}
