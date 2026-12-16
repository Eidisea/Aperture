using System.Net;
using System.Text;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Requests;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;
using Google.Apis.Http;
using Google.Apis.Services;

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

    /// <summary>
    /// Google OAuth 2.0 (PKCE) and Gmail v1 client backed by Google's official NuGet libraries
    /// (<c>Google.Apis.Auth</c> and <c>Google.Apis.Gmail.v1</c>).
    /// </summary>
    internal sealed class GmailClient : IGmailClient
    {
        public static readonly string Scope = GmailService.Scope.GmailSend;
        public const string HttpClientName = "GoogleGmail";
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

        private readonly EmailOptions _options;
        private readonly Google.Apis.Http.IHttpClientFactory _httpFactory;
        private readonly ExponentialBackOffPolicy _backOffPolicy;

        public GmailClient(EmailOptions options, System.Net.Http.IHttpMessageHandlerFactory handlerFactory)
            : this(options, new DelegatingGoogleHttpClientFactory(() => handlerFactory.CreateHandler(HttpClientName), RequestTimeout),
                ExponentialBackOffPolicy.UnsuccessfulResponse503)
        { }

        /// <summary>Testing constructor: routes every Google SDK HTTP call through a caller-supplied fake handler with no network I/O.</summary>
        internal GmailClient(EmailOptions options, HttpMessageHandler testHandler)
            : this(options, new DelegatingGoogleHttpClientFactory(() => new NonDisposingHandler(testHandler), RequestTimeout),
                ExponentialBackOffPolicy.None)
        { }

        private GmailClient(EmailOptions options, Google.Apis.Http.IHttpClientFactory httpFactory, ExponentialBackOffPolicy backOffPolicy)
        {
            _options = options;
            _httpFactory = httpFactory;
            _backOffPolicy = backOffPolicy;
        }

        public string AuthorizationUrl(string redirectUri, string codeChallenge, string state)
        {
            using var flow = CreateFlow();
            var request = (GoogleAuthorizationCodeRequestUrl)flow.CreateAuthorizationCodeRequest(redirectUri);
            request.State = state;
            request.CodeChallenge = codeChallenge;
            request.CodeChallengeMethod = "S256";
            return request.Build().AbsoluteUri;
        }

        public async Task<GoogleTokens> ExchangeCodeAsync(string code, string codeVerifier, string redirectUri, CancellationToken ct)
        {
            using var flow = CreateFlow();
            try
            {
                var token = await flow.ExchangeCodeForTokenAsync(
                    userId: "me", code: code, codeVerifier: codeVerifier, redirectUri: redirectUri, taskCancellationToken: ct);
                return ToTokens(token);
            }
            catch (TokenResponseException ex) { throw MapTokenError(ex); }
        }

        public async Task<GoogleTokens> RefreshAsync(string refreshToken, CancellationToken ct)
        {
            using var flow = CreateFlow();
            try
            {
                var token = await flow.RefreshTokenAsync("me", refreshToken, ct);
                return ToTokens(token);
            }
            catch (TokenResponseException ex) { throw MapTokenError(ex); }
        }

        public async Task<string> SendAsync(string accessToken, string mime, CancellationToken ct)
        {
            using var gmail = new GmailService(new BaseClientService.Initializer
            {
                HttpClientInitializer = GoogleCredential.FromAccessToken(accessToken),
                HttpClientFactory = _httpFactory,
                ApplicationName = "Aperture CRM",
                GZipEnabled = false,
                DefaultExponentialBackOffPolicy = _backOffPolicy
            });

            var message = new Message
            {
                Raw = EmailComposer.Base64Url(Encoding.UTF8.GetBytes(mime))
            };

            try
            {
                var sent = await gmail.Users.Messages.Send(message, "me").ExecuteAsync(ct);
                return sent.Id;
            }
            catch (GoogleApiException ex) { throw MapApiError(ex); }
        }

        public async Task RevokeAsync(string token, CancellationToken ct)
        {
            using var flow = CreateFlow();
            try { await flow.RevokeTokenAsync("me", token, ct); }
            catch (HttpRequestException) { }       // best effort: the row is deleted either way
            catch (TokenResponseException) { }     // best effort: Google returns 400 if the token is already revoked
        }

        private PkceGoogleAuthorizationCodeFlow CreateFlow() => new(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets
            {
                ClientId = _options.ClientId,
                ClientSecret = _options.ClientSecret
            },
            Scopes = new[] { Scope },
            Prompt = "consent",
            HttpClientFactory = _httpFactory,
            DefaultExponentialBackOffPolicy = _backOffPolicy
        });

        private static GoogleTokens ToTokens(TokenResponse token) => new(
            token.AccessToken,
            token.ExpiresInSeconds is > 0 and <= int.MaxValue ? (int)token.ExpiresInSeconds.Value : 3600,
            token.RefreshToken);

        /// <summary>Maps an OAuth token error to <see cref="GmailException"/>. Keeps only the error code (never the body or tokens).</summary>
        private static GmailException MapTokenError(TokenResponseException ex)
        {
            var status = (int)(ex.StatusCode ?? HttpStatusCode.BadRequest);
            var code = !string.IsNullOrWhiteSpace(ex.Error?.Error) ? ex.Error.Error : "http_" + status;
            return Classify(status, code);
        }

        /// <summary>Maps a Gmail REST API error to <see cref="GmailException"/>. Keeps only the reason/status code (never the body or tokens).</summary>
        private static GmailException MapApiError(GoogleApiException ex)
        {
            var status = (int)ex.HttpStatusCode;
            var reason = ex.Error?.Errors?.FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Reason))?.Reason;
            var code = !string.IsNullOrWhiteSpace(reason) ? reason : "http_" + status;
            return Classify(status, code);
        }

        private static GmailException Classify(int status, string code)
        {
            if (code is "invalid_grant" || status == 401) return new GmailException(GmailFailure.InvalidGrant, code, "invalid_grant");
            if (code is "dailyLimitExceeded" or "quotaExceeded") return new GmailException(GmailFailure.DailyLimit, code, code);
            if (status == 429 || status >= 500 || code is "rateLimitExceeded" or "userRateLimitExceeded" or "backendError")
                return new GmailException(GmailFailure.Busy, code, code);
            return new GmailException(GmailFailure.Rejected, code, code);
        }

        /// <summary>Bridges ASP.NET Core's pooled handler factory or a test <see cref="HttpMessageHandler"/> into Google's SDK.</summary>
        private sealed class DelegatingGoogleHttpClientFactory : Google.Apis.Http.HttpClientFactory, Google.Apis.Http.IHttpClientFactory
        {
            private readonly Func<HttpMessageHandler> _createHandler;
            private readonly TimeSpan _timeout;

            public DelegatingGoogleHttpClientFactory(Func<HttpMessageHandler> createHandler, TimeSpan timeout)
            {
                _createHandler = createHandler;
                _timeout = timeout;
            }

            protected override HttpMessageHandler CreateHandler(CreateHttpClientArgs args) => _createHandler();

            ConfigurableHttpClient Google.Apis.Http.IHttpClientFactory.CreateHttpClient(CreateHttpClientArgs args)
            {
                var client = base.CreateHttpClient(args);
                client.Timeout = _timeout;
                return client;
            }
        }

        /// <summary>Prevents per-call Google SDK disposal from disposing a shared fake <see cref="HttpMessageHandler"/> in offline checks.</summary>
        private sealed class NonDisposingHandler : DelegatingHandler
        {
            public NonDisposingHandler(HttpMessageHandler inner) : base(inner) { }
            protected override void Dispose(bool disposing) { }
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
