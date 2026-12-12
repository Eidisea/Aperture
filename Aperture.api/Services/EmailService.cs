using System.Security.Claims;
using System.Text.RegularExpressions;
using Aperture.Api.Auth;
using Aperture.Api.Services.Email;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Security;
using Aperture.Infrastructure.Time;
using Microsoft.Extensions.Caching.Memory;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>
    /// Phase 8 (D7, RET-01 to RET-04): retention offers by email through Gmail, inside UC-07.
    /// OAuth, routing, MIME composition, and delivery live here; all DB/applock operations live in IEmailRepository.
    /// </summary>
    public sealed class EmailService
    {
        public const int MaxPerSend = 20;
        private static readonly TimeSpan StaleSending = TimeSpan.FromMinutes(5);
        private static readonly Regex EmailShape = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        private readonly IEmailRepository _repo;
        private readonly EmailOptions _options;
        private readonly ServerKey _serverKey;
        private readonly IGmailClient _gmail;
        private readonly IMemoryCache _cache;
        private readonly ILoggerFactory _loggerFactory;

        public EmailService(
            IEmailRepository repo,
            EmailOptions options,
            ServerKey serverKey,
            IMemoryCache cache,
            ILoggerFactory loggerFactory,
            IServiceProvider services)
        {
            _repo = repo;
            _options = options;
            _serverKey = serverKey;
            _gmail = services.GetRequiredService<IGmailClient>();
            _cache = cache;
            _loggerFactory = loggerFactory;
        }

        private static IResult Field(string message, string field, int status = 400) => FieldError(field, message, status);
        private static IResult? Gate(ClaimsPrincipal u) => u.IsStandardOrUp() ? null : Forbidden("Retention comes with the Standard and Premium plans.");
        private static IResult NotSetUp() => Results.Problem("Email isn't set up on the server (see docs\\GMAIL-SETUP.md).", statusCode: 503);
        private static string CacheKey(int companyId) => "gmail:" + companyId;

        public async Task<IResult> GetStatusAsync(ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            return Results.Ok(await BuildStatusAsync(u.RequireCompanyId(), u.GetUserId()));
        }

        public IResult ConnectStart(ConnectStart body, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            var p = _serverKey.Protector;
            if (p == null || !_options.HasGoogleClient) return NotSetUp();
            if (!IsLoopback(body.RedirectUri)) return Field("The sign-in must come back to this computer (http://127.0.0.1).", "redirectUri");
            if (string.IsNullOrWhiteSpace(body.CodeChallenge) || body.CodeChallenge.Length is < 43 or > 128 || string.IsNullOrWhiteSpace(body.State))
                return BadRequest("The sign-in request is incomplete.");
            return Results.Ok(new { url = _gmail.AuthorizationUrl(body.RedirectUri!, body.CodeChallenge, body.State) });
        }

        public async Task<IResult> ConnectFinishAsync(ConnectFinish body, ClaimsPrincipal u, CancellationToken ct)
        {
            if (Gate(u) is IResult no) return no;
            var p = _serverKey.Protector;
            if (p == null || !_options.HasGoogleClient) return NotSetUp();
            if (!IsLoopback(body.RedirectUri) || string.IsNullOrWhiteSpace(body.Code) || string.IsNullOrWhiteSpace(body.CodeVerifier))
                return BadRequest("The sign-in request is incomplete.");
            GoogleTokens tokens;
            try { tokens = await _gmail.ExchangeCodeAsync(body.Code, body.CodeVerifier, body.RedirectUri!, ct); }
            catch (GmailException ex) { return Results.Problem("Google didn't accept the sign-in (" + ex.Code + "). Try Connect Gmail again.", statusCode: 502); }
            if (string.IsNullOrEmpty(tokens.RefreshToken))
                return Results.Problem("Google didn't give a lasting connection. Remove Aperture from the account's third-party access and connect again.", statusCode: 502);

            var companyId = u.RequireCompanyId();
            var actor = u.Actor();
            await _repo.SaveConnectionAsync(companyId, p.Protect(tokens.RefreshToken), actor.UserId, actor.Name, ct);
            _cache.Set(CacheKey(companyId), tokens.AccessToken, TimeSpan.FromSeconds(Math.Max(60, tokens.ExpiresInSeconds - 60)));
            _loggerFactory.CreateLogger("Email").LogInformation("gmail connected company={Company} by={User}", companyId, u.GetUserId());
            return Results.Ok(await BuildStatusAsync(companyId, u.GetUserId()));
        }

        public async Task<IResult> DisconnectAsync(ClaimsPrincipal u, CancellationToken ct)
        {
            if (Gate(u) is IResult no) return no;
            var p = _serverKey.Protector;
            var companyId = u.RequireCompanyId();
            var enc = await _repo.RemoveConnectionAsync(companyId, ct);
            if (enc != null && p != null)
            {
                try { await _gmail.RevokeAsync(p.Unprotect(enc), ct); }
                catch (System.Security.Cryptography.CryptographicException) { }
            }
            _cache.Remove(CacheKey(companyId));
            _loggerFactory.CreateLogger("Email").LogInformation("gmail disconnected company={Company} by={User}", companyId, u.GetUserId());
            return Results.Ok(await BuildStatusAsync(companyId, u.GetUserId()));
        }

        public async Task<IResult> UpdateSettingsAsync(PromoSettingsSave body, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            if (body.PromoCooldownDays is < 7 or > 365) return Field("Wait between offers: 7 to 365 days.", "promoCooldownDays");
            if (body.PromoDailyCap is < 1 or > 400) return Field("Offers a day: 1 to 400 (Gmail allows about 500).", "promoDailyCap");
            var res = await _repo.UpdatePromoSettingsAsync(u.RequireCompanyId(), body);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> ListTemplatesAsync(bool? includeInactive, int? page, int? size, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            return Results.Ok(await _repo.ListTemplatesAsync(u.RequireCompanyId(), includeInactive == true, page, size));
        }

        public async Task<IResult> CreateTemplateAsync(TemplateSave body, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            if (CheckTemplate(body) is IResult bad) return bad;
            var res = await _repo.CreateTemplateAsync(u.RequireCompanyId(), body.Name!.Trim(), body.Subject!.Trim(), body.Body!.Trim(), body.SortOrder, body.IsActive);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/email/templates/{res.Value!.TemplateId}", res.Value);
        }

        public async Task<IResult> UpdateTemplateAsync(int id, TemplateSave body, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            if (CheckTemplate(body) is IResult bad) return bad;
            var res = await _repo.UpdateTemplateAsync(u.RequireCompanyId(), id, body.Name!.Trim(), body.Subject!.Trim(), body.Body!.Trim(), body.SortOrder, body.IsActive);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> RecipientsAsync(string? customerIds, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            var ids = ParseIds(customerIds);
            if (ids.Count == 0 || ids.Count > 200) return BadRequest("Give 1 to 200 customer ids.");
            var (cooldownDays, rows) = await _repo.LoadRecipientsAsync(u.RequireCompanyId(), ids);
            return Results.Ok(rows.Select(r => ToRecipient(r, cooldownDays)).ToList());
        }

        public async Task<IResult> PreviewAsync(OfferRequest body, HttpContext http, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            var ids = body.CustomerIds?.Distinct().ToList() ?? new();
            if (ids.Count == 0 || ids.Count > MaxPerSend) return Field($"Pick 1 to {MaxPerSend} customers.", "customerIds");
            var res = await _repo.LoadPreviewDataAsync(u.RequireCompanyId(), u.GetUserId(), body.TemplateId, ids);
            if (res.IsError) return ToErrorResult(res.Error!);
            var data = res.Value!;
            var router = new EmailRouter(_options, data.CallerEmail);
            var baseUrl = BaseUrl(_options, http);
            return Results.Ok(data.Rows.Where(r => r.Email != null).Select(r =>
            {
                var (to, subject, text) = Compose(r, data.Template, body, u, router, baseUrl);
                return new OfferPreview(r.CustomerId, r.CustomerName, to, subject, text);
            }).ToList());
        }

        public async Task<IResult> SendAsync(OfferRequest body, HttpContext http, ClaimsPrincipal u, CancellationToken ct)
        {
            if (Gate(u) is IResult no) return no;
            var p = _serverKey.Protector;
            if (p == null || !_options.HasGoogleClient) return NotSetUp();
            var ids = body.CustomerIds?.Distinct().ToList() ?? new();
            if (ids.Count == 0 || ids.Count > MaxPerSend) return Field($"Pick 1 to {MaxPerSend} customers.", "customerIds");
            var why = Clean(body.Justification);
            if (why == null || why.Length < 15) return Field("Write why this offer fits these customers.", "justification");
            if (why.Length > 500) return Field("Keep it under 500 characters.", "justification");
            var source = Clean(body.InsightSource);
            if (source == null || !InsightSources.All.Contains(source)) return Field("Pick the KPI or graph this is based on.", "insightSource");
            if (body.DueDate == null) return Field("Pick a date to record the outcome by.", "dueDate");
            if (body.DueDate.Value.Date < StoreClock.Today) return Field("The due date can't be in the past.", "dueDate");
            if (Clean(body.VoucherCode) is { Length: > 30 }) return Field("Voucher code: 30 characters or fewer.", "voucherCode");

            var callerEmail = await _repo.GetUserEmailAsync(u.GetUserId());
            var router = new EmailRouter(_options, callerEmail);
            if (!router.CanSend) return Field(EmailRouter.NoRecipientMessage, "testRecipients", 409);
            if (body.TemplateId is not int tid) return Field("Pick a template.", "templateId");

            var companyId = u.RequireCompanyId();
            var baseUrl = BaseUrl(_options, http);
            var input = new SendBatchReserveInput(
                ids, tid, source, why, Clean(body.AssignedToUserId) ?? "", body.DueDate.Value.Date,
                body.VoucherCode, body.ValidUntil, router.TestMode,
                (r, t) => Compose(r, t, body, u, router, baseUrl),
                ToRecipient);

            var reserved = await _repo.ReserveSendBatchAsync(companyId, u.Actor(), input, ct);
            if (reserved.IsError) return ToErrorResult(reserved.Error!);

            var log = _loggerFactory.CreateLogger("Email");
            var results = new List<SendResult>();
            foreach (var item in reserved.Value!)
            {
                var delivered = await DeliverAsync(companyId, item.SendId, item.ActionId, item.ToAddress, item.Subject,
                    item.Body, item.TestMode, item.UnsubscribeToken, p, baseUrl, log, ct);
                results.Add(new SendResult(item.CustomerId, item.CustomerName, item.ActionId, item.SendId,
                    delivered.Status, item.ToAddress, delivered.Error));
            }
            return Results.Ok(results);
        }

        public async Task<IResult> RetrySendAsync(int id, HttpContext http, ClaimsPrincipal u, CancellationToken ct)
        {
            if (Gate(u) is IResult no) return no;
            var p = _serverKey.Protector;
            if (p == null || !_options.HasGoogleClient) return NotSetUp();
            var companyId = u.RequireCompanyId();

            var prepared = await _repo.PrepareRetryAsync(companyId, u.GetUserId(), id, StaleSending, (intended, oldSubject, callerEmail) =>
            {
                var router = new EmailRouter(_options, callerEmail);
                if (!router.CanSend) return (false, "", "", router.TestMode);
                var to = router.Route(intended, out var prefix);
                return (true, to, prefix + StripTestPrefix(oldSubject), router.TestMode);
            }, ct);
            if (prepared.IsError)
            {
                if (prepared.Error!.Field == "testRecipients") return Field(EmailRouter.NoRecipientMessage, "testRecipients", 409);
                return ToErrorResult(prepared.Error!);
            }

            var (send, unsubToken, _) = prepared.Value;
            var baseUrl = BaseUrl(_options, http);
            var updated = await DeliverAsync(companyId, send.SendId, send.ActionId, send.ToAddress, send.Subject,
                send.Body, send.TestMode, unsubToken, p, baseUrl, _loggerFactory.CreateLogger("Email"), ct);
            return Results.Ok(updated);
        }

        public async Task<IResult> ListSendsAsync(int? actionId, int? customerId, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            if (actionId == null && customerId == null) return BadRequest("Give actionId or customerId.");
            return Results.Ok(await _repo.ListSendsAsync(u.RequireCompanyId(), actionId, customerId, StaleSending));
        }

        public async Task<string> UnsubscribeHtmlAsync(string? t)
        {
            var store = "the store";
            if (EmailComposer.TryReadUnsubscribeKey(t, out var companyId, out var token))
            {
                try
                {
                    var (storeName, n) = await _repo.UnsubscribeByTokenAsync(companyId, token);
                    store = storeName;
                    if (n > 0) _loggerFactory.CreateLogger("Email").LogInformation("unsubscribe company={Company}", companyId);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _loggerFactory.CreateLogger("Email").LogWarning("unsubscribe failed company={Company}: {Error}", companyId, ex.GetType().Name);
                }
            }
            return "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\">" +
                "<title>Unsubscribed</title></head><body style=\"font-family:Segoe UI,Arial,sans-serif;background:#F7F5F2;color:#1A1410;padding:48px\">" +
                $"<h1 style=\"font-size:22px\">You're unsubscribed</h1><p>You won't get offers by email from {System.Net.WebUtility.HtmlEncode(store)} any more.</p></body></html>";
        }

        private async Task<EmailStatus> BuildStatusAsync(int companyId, string callerUserId)
        {
            var d = await _repo.GetStatusDataAsync(companyId, callerUserId);
            var router = new EmailRouter(_options, d.CallerEmail);
            return new EmailStatus(_serverKey.Protector != null && _options.HasGoogleClient, d.ConnectionStatus,
                d.ConnectedAt, d.ConnectedByName, d.LastError, router.TestMode, router.CanSend, d.SentToday, d.DailyCap, d.CooldownDays);
        }

        private async Task<SendView> DeliverAsync(int companyId, int sendId, int actionId, string toAddress, string subject, string body,
            bool testMode, Guid? unsubscribeToken, SecretProtector p, string baseUrl, ILogger log, CancellationToken ct)
        {
            var started = System.Diagnostics.Stopwatch.StartNew();
            string? code = null;
            string status;
            string? gmailMessageId = null;
            string? error = null;
            try
            {
                var access = await AccessTokenAsync(companyId, p, ct);
                var mime = EmailComposer.Mime(toAddress, subject, body, UnsubscribeUrl(baseUrl, companyId, unsubscribeToken));
                gmailMessageId = await _gmail.SendAsync(access, mime, ct);
                status = EmailSendStatus.Sent;
            }
            catch (GmailException ex)
            {
                code = ex.Code;
                status = EmailSendStatus.Failed;
                error = ex.ForPeople;
                if (ex.Failure == GmailFailure.InvalidGrant) await MarkExpiredAsync(companyId, ex.Code);
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                code = "decrypt";
                status = EmailSendStatus.Failed;
                error = "Gmail needs reconnecting in Store settings.";
                await MarkExpiredAsync(companyId, "decrypt");
            }
            catch (HttpRequestException)
            {
                code = "network";
                status = EmailSendStatus.Failed;
                error = "Gmail couldn't be reached. Try again in a minute.";
            }
            var view = await _repo.UpdateSendOutcomeAsync(companyId, sendId, status, gmailMessageId, error, StaleSending);
            log.LogInformation("email send action={Action} status={Status} gmail={Code} test={Test} ms={Ms}",
                actionId, status, code ?? "ok", testMode, started.ElapsedMilliseconds);
            return view ?? new SendView(sendId, actionId, 0, toAddress, toAddress, subject, body, status, error, gmailMessageId, testMode, StoreClock.Now, "", 1);
        }

        private async Task<string> AccessTokenAsync(int companyId, SecretProtector p, CancellationToken ct)
        {
            if (_cache.TryGetValue(CacheKey(companyId), out string? token) && token != null) return token;
            var (refreshEnc, status) = await _repo.GetConnectionForSendAsync(companyId, ct);
            if (refreshEnc == null) throw new GmailException(GmailFailure.InvalidGrant, "not_connected", "not connected");
            if (status == GmailStatus.Expired) throw new GmailException(GmailFailure.InvalidGrant, "expired", "expired");
            var tokens = await _gmail.RefreshAsync(p.Unprotect(refreshEnc), ct);
            _cache.Set(CacheKey(companyId), tokens.AccessToken, TimeSpan.FromSeconds(Math.Max(60, tokens.ExpiresInSeconds - 60)));
            return tokens.AccessToken;
        }

        private async Task MarkExpiredAsync(int companyId, string code)
        {
            _cache.Remove(CacheKey(companyId));
            await _repo.MarkConnectionExpiredAsync(companyId, code);
        }

        private static bool IsLoopback(string? uri) =>
            Uri.TryCreate(uri, UriKind.Absolute, out var x) && x.Scheme == "http" && x.Host == "127.0.0.1" && x.Port > 1024 && x.AbsolutePath == "/";

        private static IResult? CheckTemplate(TemplateSave b)
        {
            if (Clean(b.Name) is not { Length: <= 60 }) return Field("Enter a template name (60 characters or fewer).", "name");
            if (Clean(b.Subject) is not { Length: <= 150 }) return Field("Enter a subject (150 characters or fewer).", "subject");
            if (Clean(b.Body) is not { Length: <= 4000 }) return Field("Write the email (4,000 characters or fewer).", "body");
            var unknown = EmailComposer.UnknownPlaceholders(b.Subject + " " + b.Body);
            if (unknown.Length > 0) return Field($"{unknown[0]} isn't a placeholder. Use {string.Join(", ", EmailTemplate.Placeholders)}.", "body");
            return null;
        }

        private static List<int> ParseIds(string? s) =>
            (s ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => int.TryParse(x.Trim(), out var i) ? i : 0).Where(i => i > 0).Distinct().ToList();

        private static string BaseUrl(EmailOptions o, HttpContext http) =>
            !string.IsNullOrWhiteSpace(o.PublicBaseUrl) ? o.PublicBaseUrl!.TrimEnd('/') + "/" : $"{http.Request.Scheme}://{http.Request.Host}/";

        private static string UnsubscribeUrl(string baseUrl, int companyId, Guid? token) =>
            baseUrl + "unsubscribe?t=" + EmailComposer.UnsubscribeKey(companyId, token ?? Guid.Empty);

        private static (string To, string Subject, string Body) Compose(EmailEligibility r, EmailTemplateDto t, OfferRequest b, ClaimsPrincipal u,
            EmailRouter router, string baseUrl)
        {
            var values = new OfferValues(EmailComposer.FirstName(r.CustomerName), u.GetCompanyName(), r.LastCategory ?? "camera gear",
                Clean(b.VoucherCode) ?? "", b.ValidUntil?.ToString("d MMM yyyy") ?? "");
            var to = router.Route(r.Email!, out var prefix);
            var text = EmailComposer.Fill(t.Body, values) + EmailComposer.Footer(u.GetCompanyName(), UnsubscribeUrl(baseUrl, u.RequireCompanyId(), r.UnsubscribeToken));
            return (to, prefix + EmailComposer.Fill(t.Subject, values), text);
        }

        private static string StripTestPrefix(string subject) => Regex.Replace(subject, @"^\[TEST for [^\]]*\] ", "");

        private static Recipient ToRecipient(EmailEligibility e, int cooldownDays)
        {
            var since = e.LastSent == null ? (int?)null : (StoreClock.Today - e.LastSent.Value.Date).Days;
            var reason =
                !e.IsActive ? "Inactive"
                : e.Email == null || !EmailShape.IsMatch(e.Email) ? "No email"
                : e.OptOutAt != null ? "Unsubscribed"
                : !e.OptIn ? "No consent"
                : e.HasPending ? "Has a pending action"
                : since != null && since < cooldownDays ? $"Emailed {since} day{(since == 1 ? "" : "s")} ago (wait {cooldownDays})"
                : e.Segment is not (RiskSegments.AtRisk or RiskSegments.Lost) ? "Not at risk"
                : null;
            return new Recipient(e.CustomerId, e.CustomerName, e.Email, reason == null, reason);
        }
    }
}
