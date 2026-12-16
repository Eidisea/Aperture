using System.Net;
using System.Text;
using System.Text.Json;
using System.Web;
using Aperture.Api.Services.Email;
using Microsoft.Extensions.DependencyInjection;

// Offline proof for P8 (Note 5): exercises the real GmailClient (backed by Google.Apis.Auth + Google.Apis.Gmail.v1)
// through a fake HttpMessageHandler. Makes zero real network calls and sends zero emails.

var pass = 0;
var fail = 0;

void Check(string name, bool ok, string detail = "")
{
    if (ok)
    {
        pass++;
        Console.WriteLine($"PASS  {name}{(string.IsNullOrEmpty(detail) ? "" : " -- " + detail)}");
    }
    else
    {
        fail++;
        Console.WriteLine($"FAIL  {name}{(string.IsNullOrEmpty(detail) ? "" : " -- " + detail)}");
    }
}

var opts = new EmailOptions
{
    ClientId = "test-client-id.apps.googleusercontent.com",
    ClientSecret = "test-client-secret",
    TestMode = true
};

var handler = new RecordingHandler();
var client = new GmailClient(opts, handler);

// 1. AuthorizationUrl (PKCE + offline + consent + gmail.send)
var authUrl = client.AuthorizationUrl("http://127.0.0.1:43210/", "challenge_value_1234567890", "state-xyz");
var parsedUri = new Uri(authUrl);
var qs = HttpUtility.ParseQueryString(parsedUri.Query);
Check("AuthorizationUrl uses Google v2 OAuth endpoint",
    parsedUri.Scheme == "https" && parsedUri.Host == "accounts.google.com" && parsedUri.AbsolutePath == "/o/oauth2/v2/auth",
    parsedUri.GetLeftPart(UriPartial.Path));
Check("AuthorizationUrl carries PKCE S256, offline, consent, and gmail.send scope",
    qs["client_id"] == opts.ClientId
    && qs["redirect_uri"] == "http://127.0.0.1:43210/"
    && qs["response_type"] == "code"
    && qs["scope"] == GmailClient.Scope
    && qs["access_type"] == "offline"
    && qs["prompt"] == "consent"
    && qs["code_challenge"] == "challenge_value_1234567890"
    && qs["code_challenge_method"] == "S256"
    && qs["state"] == "state-xyz",
    $"scope={qs["scope"]}, access_type={qs["access_type"]}, prompt={qs["prompt"]}, method={qs["code_challenge_method"]}");

// 2. ExchangeCodeAsync (PKCE code_verifier -> token endpoint)
handler.Enqueue(HttpStatusCode.OK, """{"access_token":"ya29.test-access","expires_in":3599,"refresh_token":"1//test-refresh","token_type":"Bearer"}""");
var exchanged = await client.ExchangeCodeAsync("auth-code-1", "verifier-abc", "http://127.0.0.1:43210/", CancellationToken.None);
var exReq = handler.Last!;
var exForm = HttpUtility.ParseQueryString(exReq.Body);
Check("ExchangeCodeAsync POSTs PKCE form to oauth2.googleapis.com/token",
    exReq.Method == HttpMethod.Post
    && exReq.Uri == "https://oauth2.googleapis.com/token"
    && exForm["grant_type"] == "authorization_code"
    && exForm["code"] == "auth-code-1"
    && exForm["code_verifier"] == "verifier-abc"
    && exForm["redirect_uri"] == "http://127.0.0.1:43210/"
    && exForm["client_id"] == opts.ClientId
    && exForm["client_secret"] == opts.ClientSecret,
    exReq.Uri);
Check("ExchangeCodeAsync parses access, expires_in, and refresh tokens",
    exchanged.AccessToken == "ya29.test-access" && exchanged.ExpiresInSeconds == 3599 && exchanged.RefreshToken == "1//test-refresh",
    $"expires={exchanged.ExpiresInSeconds}, hasRefresh={exchanged.RefreshToken != null}");

// 3. RefreshAsync
handler.Enqueue(HttpStatusCode.OK, """{"access_token":"ya29.refreshed","expires_in":1800,"token_type":"Bearer"}""");
var refreshed = await client.RefreshAsync("1//test-refresh", CancellationToken.None);
var refReq = handler.Last!;
var refForm = HttpUtility.ParseQueryString(refReq.Body);
Check("RefreshAsync POSTs refresh_token grant to oauth2.googleapis.com/token",
    refReq.Method == HttpMethod.Post
    && refReq.Uri == "https://oauth2.googleapis.com/token"
    && refForm["grant_type"] == "refresh_token"
    && refForm["refresh_token"] == "1//test-refresh"
    && refForm["client_id"] == opts.ClientId
    && refForm["client_secret"] == opts.ClientSecret,
    refReq.Uri);
Check("RefreshAsync returns refreshed access token and expiry",
    refreshed.AccessToken == "ya29.refreshed" && refreshed.ExpiresInSeconds == 1800,
    $"expires={refreshed.ExpiresInSeconds}, refreshToken={refreshed.RefreshToken ?? "<null>"}");

// 4. SendAsync via Google.Apis.Gmail.v1.GmailService
var mime = "To: buyer@example.com\r\nSubject: Hello\r\n\r\nTest body";
var expectedRaw = EmailComposer.Base64Url(Encoding.UTF8.GetBytes(mime));
handler.Enqueue(HttpStatusCode.OK, """{"id":"18f9a001deadbeef","threadId":"18f9a001deadbeef"}""");
var msgId = await client.SendAsync("ya29.refreshed", mime, CancellationToken.None);
var sendReq = handler.Last!;
using var sendDoc = JsonDocument.Parse(sendReq.Body);
var rawSent = sendDoc.RootElement.GetProperty("raw").GetString();
Check("SendAsync calls Gmail v1 users/me/messages/send with Bearer auth",
    sendReq.Method == HttpMethod.Post
    && sendReq.Uri.StartsWith("https://gmail.googleapis.com/gmail/v1/users/me/messages/send", StringComparison.Ordinal)
    && sendReq.Authorization == "Bearer ya29.refreshed",
    sendReq.Uri);
Check("SendAsync sends base64url MIME in raw field and returns Gmail message id",
    rawSent == expectedRaw && msgId == "18f9a001deadbeef",
    $"id={msgId}");

// 5. RevokeAsync (200 OK, 400 already-revoked, and network failure all succeed best-effort)
handler.Enqueue(HttpStatusCode.OK, "");
await client.RevokeAsync("1//test-refresh", CancellationToken.None);
var revReq = handler.Last!;
Check("RevokeAsync calls oauth2.googleapis.com/revoke with token",
    revReq.Uri.StartsWith("https://oauth2.googleapis.com/revoke", StringComparison.Ordinal)
    && (revReq.Uri.Contains("token=", StringComparison.Ordinal) || revReq.Body.Contains("token=", StringComparison.Ordinal)),
    $"{revReq.Method} {revReq.Uri.Split('?')[0]}");

handler.Enqueue(HttpStatusCode.BadRequest, """{"error":"invalid_token"}""");
var revoke400Ok = true;
try { await client.RevokeAsync("1//already-revoked", CancellationToken.None); }
catch { revoke400Ok = false; }
Check("RevokeAsync swallows 400 already-revoked best-effort", revoke400Ok);

handler.EnqueueNetworkFailure();
var revokeNetOk = true;
try { await client.RevokeAsync("1//offline", CancellationToken.None); }
catch { revokeNetOk = false; }
Check("RevokeAsync swallows HttpRequestException best-effort", revokeNetOk);

// 6. Error mapping parity + no secret leakage
async Task CheckError(string name, Func<Task> call, GmailFailure expectedFailure, string expectedCode, string? secretNotInMsg = null)
{
    try
    {
        await call();
        Check(name, false, "did not throw");
    }
    catch (GmailException ex)
    {
        var noLeak = secretNotInMsg == null || (!ex.Message.Contains(secretNotInMsg, StringComparison.Ordinal) && !ex.Code.Contains(secretNotInMsg, StringComparison.Ordinal));
        Check(name, ex.Failure == expectedFailure && ex.Code == expectedCode && noLeak,
            $"failure={ex.Failure}, code={ex.Code}, noLeak={noLeak}");
    }
    catch (Exception ex)
    {
        Check(name, false, $"unexpected {ex.GetType().Name}: {ex.Message}");
    }
}

handler.Enqueue(HttpStatusCode.BadRequest, """{"error":"invalid_grant","error_description":"token=SUPER_SECRET_LEAK_TEST"}""");
await CheckError("OAuth invalid_grant -> InvalidGrant (no body/token echo)",
    () => client.RefreshAsync("1//bad", CancellationToken.None),
    GmailFailure.InvalidGrant, "invalid_grant", "SUPER_SECRET_LEAK_TEST");

handler.Enqueue(HttpStatusCode.Unauthorized, """{"error":{"code":401,"message":"Invalid Credentials","errors":[{"reason":"authError"}]}}""");
await CheckError("Gmail 401 -> InvalidGrant",
    () => client.SendAsync("ya29.expired", mime, CancellationToken.None),
    GmailFailure.InvalidGrant, "authError");

handler.Enqueue(HttpStatusCode.Forbidden, """{"error":{"code":403,"message":"Daily Limit Exceeded","errors":[{"reason":"dailyLimitExceeded"}]}}""");
await CheckError("Gmail 403 dailyLimitExceeded -> DailyLimit",
    () => client.SendAsync("ya29.ok", mime, CancellationToken.None),
    GmailFailure.DailyLimit, "dailyLimitExceeded");

handler.Enqueue(HttpStatusCode.Forbidden, """{"error":{"code":403,"message":"Quota Exceeded","errors":[{"reason":"quotaExceeded"}]}}""");
await CheckError("Gmail 403 quotaExceeded -> DailyLimit",
    () => client.SendAsync("ya29.ok", mime, CancellationToken.None),
    GmailFailure.DailyLimit, "quotaExceeded");

handler.Enqueue((HttpStatusCode)429, """{"error":{"code":429,"message":"Rate Limit Exceeded","errors":[{"reason":"rateLimitExceeded"}]}}""");
await CheckError("Gmail 429 rateLimitExceeded -> Busy",
    () => client.SendAsync("ya29.ok", mime, CancellationToken.None),
    GmailFailure.Busy, "rateLimitExceeded");

handler.Enqueue(HttpStatusCode.InternalServerError, """{"error":{"code":500,"message":"Backend Error","errors":[{"reason":"backendError"}]}}""");
await CheckError("Gmail 500 backendError -> Busy",
    () => client.SendAsync("ya29.ok", mime, CancellationToken.None),
    GmailFailure.Busy, "backendError");

handler.Enqueue(HttpStatusCode.BadRequest, """{"error":{"code":400,"message":"Invalid To header","errors":[{"reason":"invalidArgument"}]}}""");
await CheckError("Gmail 400 invalidArgument -> Rejected",
    () => client.SendAsync("ya29.ok", mime, CancellationToken.None),
    GmailFailure.Rejected, "invalidArgument");

// 7. Network exception propagates from SendAsync (EmailService maps it to "Gmail couldn't be reached")
handler.EnqueueNetworkFailure();
var netPropagated = false;
try { await client.SendAsync("ya29.ok", mime, CancellationToken.None); }
catch (HttpRequestException) { netPropagated = true; }
Check("SendAsync propagates HttpRequestException on network failure", netPropagated);

// 8. Production DI registration resolves GmailClient via IHttpMessageHandlerFactory
var services = new ServiceCollection();
services.AddSingleton(opts);
services.AddHttpClient(GmailClient.HttpClientName);
services.AddSingleton<IGmailClient, GmailClient>();
using var sp = services.BuildServiceProvider();
var resolved = sp.GetRequiredService<IGmailClient>();
Check("Production DI registration resolves GmailClient via IHttpMessageHandlerFactory",
    resolved is GmailClient && resolved.AuthorizationUrl("http://127.0.0.1:43210/", "challenge_di", "state_di").StartsWith("https://accounts.google.com/o/oauth2/v2/auth?", StringComparison.Ordinal));

Console.WriteLine($"Summary: {pass} passed, {fail} failed, {handler.Count} intercepted fake HTTP calls (0 real network calls).");
return fail == 0 ? 0 : 1;

sealed record RecordedRequest(HttpMethod Method, string Uri, string? Authorization, string Body);

sealed class RecordingHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpResponseMessage>> _responses = new();
    public RecordedRequest? Last { get; private set; }
    public int Count { get; private set; }

    public void Enqueue(HttpStatusCode status, string jsonBody) =>
        _responses.Enqueue(() => new HttpResponseMessage(status)
        {
            Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
        });

    public void EnqueueNetworkFailure() =>
        _responses.Enqueue(() => throw new HttpRequestException("simulated offline network"));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content != null ? await request.Content.ReadAsStringAsync(cancellationToken) : "";
        Last = new RecordedRequest(request.Method, request.RequestUri?.AbsoluteUri ?? "", request.Headers.Authorization?.ToString(), body);
        Count++;
        if (_responses.Count == 0) throw new InvalidOperationException("Unexpected HTTP call: " + Last.Uri);
        return _responses.Dequeue()();
    }
}
