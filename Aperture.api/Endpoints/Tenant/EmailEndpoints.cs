using System.Security.Claims;
using System.Text.RegularExpressions;
using Aperture.api.Auth;
using Aperture.api.Services.Email;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.identity;
using Aperture.infrastructure.services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    public sealed record EmailStatus(bool SetUp, string Connection, DateTime? ConnectedAt, string? ConnectedByName, string? LastError,
        bool TestMode, bool CanSend, int SentToday, int DailyCap, int CooldownDays);
    public sealed record ConnectStart(string? RedirectUri, string? CodeChallenge, string? State);
    public sealed record ConnectFinish(string? Code, string? CodeVerifier, string? RedirectUri);
    public sealed record TemplateSave(string? Name, string? Subject, string? Body, short SortOrder, bool IsActive);
    public sealed record PromoSettingsSave(int? PromoCooldownDays, int? PromoDailyCap);
    public sealed record Recipient(int CustomerId, string CustomerName, string? EmailAddress, bool CanEmail, string? Reason);
    public sealed record OfferRequest(int? TemplateId, List<int>? CustomerIds, string? VoucherCode, DateTime? ValidUntil,
        string? InsightSource, string? Justification, string? AssignedToUserId, DateTime? DueDate);
    public sealed record OfferPreview(int CustomerId, string CustomerName, string To, string Subject, string Body);
    public sealed record SendResult(int CustomerId, string CustomerName, int ActionId, int SendId, string Status, string To, string? Error);
    public sealed record SendView(int SendId, int ActionId, int CustomerId, string ToAddress, string IntendedAddress, string Subject,
        string Body, string Status, string? Error, string? GmailMessageId, bool TestMode, DateTime SentAt, string SentByName, short Attempts);

    /// <summary>
    /// Phase 8 (D7, RET-01 to RET-04): retention offers by email through the store's own Gmail account, inside UC-07. One email is
    /// one "Email offer" retention action plus one EmailSends row. Standard and Premium only; Manager and Admin Client send, the
    /// Admin Client connects Gmail and keeps the templates. Online only. Test mode (EmailRouter) is on unless the API's
    /// configuration turns it off. Tokens never leave the API: the refresh token is stored encrypted (SecretProtector), the access
    /// token lives in memory, neither is logged.
    /// </summary>
    public sealed record EmailTemplateDto(int TemplateId, string Name, string Subject, string Body, short SortOrder, bool IsActive);

    public static class EmailEndpoints
    {
        public const int MaxPerSend = 20;
        private static readonly TimeSpan StaleSending = TimeSpan.FromMinutes(5);
        private static readonly Regex EmailShape = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        private static IResult Field(string message, string field, int status = 400) =>
            Results.Problem(message, statusCode: status, extensions: new Dictionary<string, object?> { ["field"] = field });

        private static IResult? Gate(ClaimsPrincipal u) =>
            u.IsStandardOrUp() ? null : Forbidden("Retention comes with the Standard and Premium plans.");

        private static IResult NotSetUp() => Results.Problem("Email isn't set up on the server (see docs\\GMAIL-SETUP.md).", statusCode: 503);

        private static string CacheKey(ClaimsPrincipal u) => "gmail:" + u.RequireCompanyId();

        public static void MapEmailEndpoints(this RouteGroupBuilder tenant)
        {
            var g = tenant.MapGroup("/email");

            // ---------- status: Store settings and the send panel ----------
            g.MapGet("/status", async (ITenantDbContextFactory f, ClaimsPrincipal u, EmailOptions o, ServerKey sk,
                UserManager<ApplicationUser> um) =>
            {
                if (Gate(u) is IResult no) return no;
                var p = sk.Protector;
                await using var db = await f.OpenAsync(u);
                return Results.Ok(await StatusAsync(db, u, o, p, um));
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            // ---------- the Gmail connection (Admin Client) ----------
            g.MapPost("/connect/start", (ConnectStart body, ClaimsPrincipal u, EmailOptions o, ServerKey sk, IGmailClient gmail) =>
            {
                if (Gate(u) is IResult no) return no;
                var p = sk.Protector;
                if (p == null || !o.HasGoogleClient) return NotSetUp();
                if (!IsLoopback(body.RedirectUri)) return Field("The sign-in must come back to this computer (http://127.0.0.1).", "redirectUri");
                if (string.IsNullOrWhiteSpace(body.CodeChallenge) || body.CodeChallenge.Length is < 43 or > 128 || string.IsNullOrWhiteSpace(body.State))
                    return BadRequest("The sign-in request is incomplete.");
                return Results.Ok(new { url = gmail.AuthorizationUrl(body.RedirectUri!, body.CodeChallenge, body.State) });
            }).RequireAuthorization(Policies.AdminClient);

            g.MapPost("/connect/finish", async (ConnectFinish body, ITenantDbContextFactory f, ClaimsPrincipal u, EmailOptions o,
                ServerKey sk, IGmailClient gmail, IMemoryCache cache, UserManager<ApplicationUser> um, ILoggerFactory lf, CancellationToken ct) =>
            {
                if (Gate(u) is IResult no) return no;
                var p = sk.Protector;
                if (p == null || !o.HasGoogleClient) return NotSetUp();
                if (!IsLoopback(body.RedirectUri) || string.IsNullOrWhiteSpace(body.Code) || string.IsNullOrWhiteSpace(body.CodeVerifier))
                    return BadRequest("The sign-in request is incomplete.");
                GoogleTokens tokens;
                try { tokens = await gmail.ExchangeCodeAsync(body.Code, body.CodeVerifier, body.RedirectUri!, ct); }
                catch (GmailException ex) { return Results.Problem("Google didn't accept the sign-in (" + ex.Code + "). Try Connect Gmail again.", statusCode: 502); }
                if (string.IsNullOrEmpty(tokens.RefreshToken))
                    return Results.Problem("Google didn't give a lasting connection. Remove Aperture from the account's third-party access and connect again.", statusCode: 502);

                await using var db = await f.OpenAsync(u);
                var row = await db.GmailConnections.FindAsync(GmailConnection.SingleRowId);
                if (row == null) db.GmailConnections.Add(row = new GmailConnection());
                row.RefreshTokenEnc = p.Protect(tokens.RefreshToken);
                row.ConnectedAt = StoreClock.Now; row.ConnectedByName = u.Actor().Name;
                row.Status = GmailStatus.Connected; row.LastError = null; row.LastErrorAt = null;
                await db.SaveChangesAsync(ct);
                cache.Set(CacheKey(u), tokens.AccessToken, TimeSpan.FromSeconds(Math.Max(60, tokens.ExpiresInSeconds - 60)));
                lf.CreateLogger("Email").LogInformation("gmail connected company={Company} by={User}", u.RequireCompanyId(), u.GetUserId());
                return Results.Ok(await StatusAsync(db, u, o, p, um));
            }).RequireAuthorization(Policies.AdminClient);

            g.MapDelete("/connect", async (ITenantDbContextFactory f, ClaimsPrincipal u, EmailOptions o, ServerKey sk,
                IGmailClient gmail, IMemoryCache cache, UserManager<ApplicationUser> um, ILoggerFactory lf, CancellationToken ct) =>
            {
                if (Gate(u) is IResult no) return no;
                var p = sk.Protector;
                await using var db = await f.OpenAsync(u);
                var row = await db.GmailConnections.FindAsync(GmailConnection.SingleRowId);
                if (row != null)
                {
                    if (p != null) { try { await gmail.RevokeAsync(p.Unprotect(row.RefreshTokenEnc), ct); } catch (System.Security.Cryptography.CryptographicException) { } }
                    db.GmailConnections.Remove(row);
                    await db.SaveChangesAsync(ct);
                }
                cache.Remove(CacheKey(u));
                lf.CreateLogger("Email").LogInformation("gmail disconnected company={Company} by={User}", u.RequireCompanyId(), u.GetUserId());
                return Results.Ok(await StatusAsync(db, u, o, p, um));
            }).RequireAuthorization(Policies.AdminClient);

            // ---------- promo limits (Admin Client) ----------
            g.MapPut("/settings", async (PromoSettingsSave body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                if (body.PromoCooldownDays is < 7 or > 365) return Field("Wait between offers: 7 to 365 days.", "promoCooldownDays");
                if (body.PromoDailyCap is < 1 or > 400) return Field("Offers a day: 1 to 400 (Gmail allows about 500).", "promoDailyCap");
                await using var db = await f.OpenAsync(u);
                var s = await db.TenantSettings.FindAsync(TenantSetting.SingleRowId);
                if (s == null) return NotFound("The store settings");
                s.PromoCooldownDays = body.PromoCooldownDays ?? s.PromoCooldownDays;
                s.PromoDailyCap = body.PromoDailyCap ?? s.PromoDailyCap;
                await db.SaveChangesAsync();
                return Results.Ok(new { s.PromoCooldownDays, s.PromoDailyCap });
            }).RequireAuthorization(Policies.AdminClient);

            // ---------- templates: read by senders, kept by the Admin Client ----------
            g.MapGet("/templates", async (bool? includeInactive, int? page, int? size, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                await using var db = await f.OpenAsync(u);
                return Results.Ok(await db.EmailTemplates.AsNoTracking().Where(t => includeInactive == true || t.IsActive)
                    .OrderBy(t => t.SortOrder).ThenBy(t => t.Name)
                    .Select(t => new EmailTemplateDto(t.TemplateId, t.Name, t.Subject, t.Body, t.SortOrder, t.IsActive))
                    .ToPagedAsync(page, size));
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            g.MapPost("/templates", async (TemplateSave body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                if (CheckTemplate(body) is IResult bad) return bad;
                await using var db = await f.OpenAsync(u);
                var name = body.Name!.Trim();
                if (await db.EmailTemplates.AsNoTracking().AnyAsync(t => t.Name == name)) return Field($"A template named '{name}' already exists.", "name", 409);
                var row = new EmailTemplate { Name = name, Subject = body.Subject!.Trim(), Body = body.Body!.Trim(), SortOrder = body.SortOrder, IsActive = body.IsActive };
                db.EmailTemplates.Add(row);
                await db.SaveChangesAsync();
                return Results.Created($"/tenant/email/templates/{row.TemplateId}", new EmailTemplateDto(row.TemplateId, row.Name, row.Subject, row.Body, row.SortOrder, row.IsActive));
            }).RequireAuthorization(Policies.AdminClient);

            g.MapPut("/templates/{id:int}", async (int id, TemplateSave body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                if (CheckTemplate(body) is IResult bad) return bad;
                await using var db = await f.OpenAsync(u);
                var row = await db.EmailTemplates.FindAsync(id);
                if (row == null) return NotFound("The template");
                var name = body.Name!.Trim();
                if (await db.EmailTemplates.AsNoTracking().AnyAsync(t => t.Name == name && t.TemplateId != id)) return Field($"A template named '{name}' already exists.", "name", 409);
                row.Name = name; row.Subject = body.Subject!.Trim(); row.Body = body.Body!.Trim(); row.SortOrder = body.SortOrder; row.IsActive = body.IsActive;
                await db.SaveChangesAsync();
                return Results.Ok(new EmailTemplateDto(row.TemplateId, row.Name, row.Subject, row.Body, row.SortOrder, row.IsActive));
            }).RequireAuthorization(Policies.AdminClient);

            // ---------- who can be emailed, and why not ----------
            g.MapGet("/recipients", async (string? customerIds, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                var ids = ParseIds(customerIds);
                if (ids.Count == 0 || ids.Count > 200) return BadRequest("Give 1 to 200 customer ids.");
                await using var db = await f.OpenAsync(u);
                var settings = await db.TenantSettings.AsNoTracking().FirstAsync();
                var rows = await EligibilityAsync(db, ids);
                return Results.Ok(rows.Select(r => r.ToRecipient(settings.PromoCooldownDays)).ToList());
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            g.MapPost("/preview", async (OfferRequest body, HttpContext http, ITenantDbContextFactory f, ClaimsPrincipal u, EmailOptions o,
                UserManager<ApplicationUser> um) =>
            {
                if (Gate(u) is IResult no) return no;
                var ids = body.CustomerIds?.Distinct().ToList() ?? new();
                if (ids.Count == 0 || ids.Count > MaxPerSend) return Field($"Pick 1 to {MaxPerSend} customers.", "customerIds");
                await using var db = await f.OpenAsync(u);
                var template = body.TemplateId is int tid ? await db.EmailTemplates.AsNoTracking().FirstOrDefaultAsync(t => t.TemplateId == tid && t.IsActive) : null;
                if (template == null) return Field("Pick a template.", "templateId");
                var router = new EmailRouter(o, (await um.FindByIdAsync(u.GetUserId()))?.Email);
                var rows = await EligibilityAsync(db, ids);
                return Results.Ok(rows.Where(r => r.Email != null).Select(r =>
                {
                    var (to, subject, text) = Compose(r, template, body, u, router, BaseUrl(o, http));
                    return new OfferPreview(r.CustomerId, r.CustomerName, to, subject, text);
                }).ToList());
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            // ---------- send: one action and one email per customer ----------
            g.MapPost("/send", async (OfferRequest body, HttpContext http, ITenantDbContextFactory f, ClaimsPrincipal u, EmailOptions o,
                ServerKey sk, IGmailClient gmail, IMemoryCache cache, UserManager<ApplicationUser> um, ILoggerFactory lf, CancellationToken ct) =>
            {
                if (Gate(u) is IResult no) return no;
                var p = sk.Protector;
                if (p == null || !o.HasGoogleClient) return NotSetUp();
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

                var me = await um.FindByIdAsync(u.GetUserId());
                var router = new EmailRouter(o, me?.Email);
                if (!router.CanSend) return Field(EmailRouter.NoRecipientMessage, "testRecipients", 409);
                var assignee = Clean(body.AssignedToUserId) is string aid ? await um.FindByIdAsync(aid) : null;
                if (assignee == null || assignee.CompanyId != u.RequireCompanyId() || !assignee.IsActive) return Field("Pick who will follow up.", "assignedToUserId");
                var role = (await um.GetRolesAsync(assignee)).FirstOrDefault();
                if (role is not (AppRoles.Staff or AppRoles.Manager)) return Field("Assign it to Staff or a Manager.", "assignedToUserId");

                await using var db = await f.OpenAsync(u);
                var connection = await db.GmailConnections.AsNoTracking().FirstOrDefaultAsync(ct);
                if (connection == null) return Results.Problem("Connect Gmail in Store settings first.", statusCode: 409);
                if (connection.Status == GmailStatus.Expired) return Results.Problem("Gmail needs reconnecting in Store settings.", statusCode: 409);
                var template = body.TemplateId is int tid ? await db.EmailTemplates.AsNoTracking().FirstOrDefaultAsync(t => t.TemplateId == tid && t.IsActive, ct) : null;
                if (template == null) return Field("Pick a template.", "templateId");
                var typeId = await db.RetentionActionTypes.Where(t => t.Code == ActionTypeCodes.EmailOffer).Select(t => (int?)t.ActionTypeId).FirstOrDefaultAsync(ct);
                if (typeId == null) return Results.Problem("The Email offer action type is missing (run the RetentionEmail migration).", statusCode: 500);

                // checks and inserts one sender at a time per store: the cap, the cooldown and "one pending action" can't race
                var actor = u.Actor();
                var baseUrl = BaseUrl(o, http);
                var queued = new List<(Eligibility Who, RetentionAction Action, EmailSend Send)>();
                await using (var tx = await db.Database.BeginTransactionAsync(ct))
                {
                    await db.Database.ExecuteSqlRawAsync("EXEC sp_getapplock @Resource = N'email-send', @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 15000", ct);
                    var settings = await db.TenantSettings.AsNoTracking().FirstAsync(ct);
                    var rows = await EligibilityAsync(db, ids);
                    var missing = ids.Except(rows.Select(r => r.CustomerId)).ToList();
                    if (missing.Count > 0) return NotFound($"Customer {missing[0]}");
                    var refused = rows.Select(r => r.ToRecipient(settings.PromoCooldownDays)).Where(r => !r.CanEmail).ToList();
                    if (refused.Count > 0)
                        return Results.Problem(string.Join(" ", refused.Select(r => $"{r.CustomerName}: {r.Reason}.")), statusCode: 409,
                            extensions: new Dictionary<string, object?> { ["field"] = "customerIds", ["refused"] = refused });
                    var today = StoreClock.Today;
                    var sentToday = await db.EmailSends.CountAsync(s => s.SentAt >= today && s.Status != EmailSendStatus.Failed, ct);
                    if (sentToday + rows.Count > settings.PromoDailyCap)
                        return Results.Problem($"Today's limit is {settings.PromoDailyCap}: {sentToday} sent, {rows.Count} selected.", statusCode: 409,
                            extensions: new Dictionary<string, object?> { ["field"] = "customerIds" });

                    foreach (var r in rows)
                    {
                        var (to, subject, text) = Compose(r, template, body, u, router, baseUrl);
                        var action = new RetentionAction
                        {
                            CustomerId = r.CustomerId, ActionTypeId = typeId.Value, InsightSource = source, RiskReasons = r.Reasons,
                            Justification = why, AssignedToUserId = assignee.Id, AssignedToName = assignee.FullName, DueDate = body.DueDate.Value.Date,
                            Status = RetentionStatus.Pending, CreatedByUserId = actor.UserId, CreatedByName = actor.Name, CreatedAt = StoreClock.Now,
                            BranchId = actor.BranchId
                        };
                        var send = new EmailSend
                        {
                            Action = action, CustomerId = r.CustomerId, ToAddress = to, IntendedAddress = r.Email!, Subject = subject, Body = text,
                            Status = EmailSendStatus.Sending, TestMode = router.TestMode, SentAt = StoreClock.Now,
                            SentByUserId = actor.UserId, SentByName = actor.Name
                        };
                        db.RetentionActions.Add(action);
                        db.EmailSends.Add(send);
                        queued.Add((r, action, send));
                    }
                    try { await db.SaveChangesAsync(ct); }
                    catch (DbUpdateException) { return Results.Problem("Someone else just logged an action for one of these customers. Refresh the list.", statusCode: 409); }
                    await tx.CommitAsync(ct);
                }

                // the emails, outside the transaction: a slow Gmail never holds the store's rows
                var log = lf.CreateLogger("Email");
                var results = new List<SendResult>();
                foreach (var (who, action, send) in queued)
                {
                    await DeliverAsync(db, send, who.UnsubscribeToken, u, p, gmail, cache, baseUrl, log, ct);
                    results.Add(new SendResult(who.CustomerId, who.CustomerName, action.ActionId, send.SendId, send.Status, send.ToAddress, send.Error));
                }
                return Results.Ok(results);
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            // ---------- retry a failed email: the same row, the same text, through the router again ----------
            g.MapPost("/sends/{id:int}/retry", async (int id, HttpContext http, ITenantDbContextFactory f, ClaimsPrincipal u, EmailOptions o,
                ServerKey sk, IGmailClient gmail, IMemoryCache cache, UserManager<ApplicationUser> um, ILoggerFactory lf, CancellationToken ct) =>
            {
                if (Gate(u) is IResult no) return no;
                var p = sk.Protector;
                if (p == null || !o.HasGoogleClient) return NotSetUp();
                await using var db = await f.OpenAsync(u);
                var send = await db.EmailSends.FirstOrDefaultAsync(s => s.SendId == id, ct);
                if (send == null) return NotFound("The email");
                var stale = send.Status == EmailSendStatus.Sending && StoreClock.Now - send.SentAt > StaleSending;
                if (send.Status != EmailSendStatus.Failed && !stale) return Results.Problem("Only a failed email can be sent again.", statusCode: 409);
                var customer = await db.Customers.AsNoTracking().Where(c => c.CustomerId == send.CustomerId)
                    .Select(c => new { c.EmailOptIn, c.EmailOptOutAt, c.UnsubscribeToken }).FirstAsync(ct);
                if (!customer.EmailOptIn || customer.EmailOptOutAt != null) return Results.Problem("This customer has unsubscribed since. Nothing was sent.", statusCode: 409);
                var router = new EmailRouter(o, (await um.FindByIdAsync(u.GetUserId()))?.Email);
                if (!router.CanSend) return Field(EmailRouter.NoRecipientMessage, "testRecipients", 409);
                var to = router.Route(send.IntendedAddress, out var prefix);
                send.ToAddress = to;
                send.Subject = prefix + StripTestPrefix(send.Subject);
                send.TestMode = router.TestMode;
                send.Attempts++;
                send.Status = EmailSendStatus.Sending; send.Error = null; send.SentAt = StoreClock.Now;
                await db.SaveChangesAsync(ct);
                await DeliverAsync(db, send, customer.UnsubscribeToken, u, p, gmail, cache, BaseUrl(o, http), lf.CreateLogger("Email"), ct);
                return Results.Ok(ToView(send));
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            g.MapGet("/sends", async (int? actionId, int? customerId, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                if (actionId == null && customerId == null) return BadRequest("Give actionId or customerId.");
                await using var db = await f.OpenAsync(u);
                var q = db.EmailSends.AsNoTracking();
                if (actionId != null) q = q.Where(s => s.ActionId == actionId);
                if (customerId != null) q = q.Where(s => s.CustomerId == customerId);
                return Results.Ok((await q.OrderByDescending(s => s.SentAt).Take(50).ToListAsync()).Select(ToView).ToList());
            }).RequireAuthorization(Policies.ManagerOrAdmin);
        }

        // ---------- the public unsubscribe page (no sign-in) ----------
        public static void MapUnsubscribe(this IEndpointRouteBuilder app)
        {
            // GET from the link in the email; POST from the mail app's one-click button (RFC 8058). Both answer the same page, for
            // any token, so nobody can use it to learn which tokens exist.
            async Task<IResult> Unsubscribe(string? t, ITenantDbContextFactory f, MasterCrmDbContext master, ILoggerFactory lf)
            {
                var store = "the store";
                if (EmailComposer.TryReadUnsubscribeKey(t, out var companyId, out var token))
                {
                    try
                    {
                        store = await master.Companies.AsNoTracking().Where(c => c.CompanyId == companyId).Select(c => c.CompanyName).FirstOrDefaultAsync() ?? store;
                        await using var db = await f.CreateAsync(companyId);
                        var now = StoreClock.Now;
                        var n = await db.Customers.Where(c => c.UnsubscribeToken == token && c.EmailOptOutAt == null)
                            .ExecuteUpdateAsync(s => s.SetProperty(c => c.EmailOptOutAt, now).SetProperty(c => c.EmailOptIn, false));
                        if (n > 0) lf.CreateLogger("Email").LogInformation("unsubscribe company={Company}", companyId);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        lf.CreateLogger("Email").LogWarning("unsubscribe failed company={Company}: {Error}", companyId, ex.GetType().Name);
                    }
                }
                var html = "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\">" +
                    "<title>Unsubscribed</title></head><body style=\"font-family:Segoe UI,Arial,sans-serif;background:#F7F5F2;color:#1A1410;padding:48px\">" +
                    $"<h1 style=\"font-size:22px\">You're unsubscribed</h1><p>You won't get offers by email from {System.Net.WebUtility.HtmlEncode(store)} any more.</p></body></html>";
                return Results.Content(html, "text/html; charset=utf-8");
            }
            app.MapGet("/unsubscribe", Unsubscribe).AllowAnonymous();
            app.MapPost("/unsubscribe", Unsubscribe).AllowAnonymous().DisableAntiforgery();
        }

        // ---------- helpers ----------

        private static async Task<EmailStatus> StatusAsync(TenantCrmDbContext db, ClaimsPrincipal u, EmailOptions o, SecretProtector? p,
            UserManager<ApplicationUser> um)
        {
            var c = await db.GmailConnections.AsNoTracking().FirstOrDefaultAsync();
            var s = await db.TenantSettings.AsNoTracking().FirstAsync();
            var today = StoreClock.Today;
            var sent = await db.EmailSends.CountAsync(x => x.SentAt >= today && x.Status != EmailSendStatus.Failed);
            var router = new EmailRouter(o, (await um.FindByIdAsync(u.GetUserId()))?.Email);
            return new EmailStatus(p != null && o.HasGoogleClient, c == null ? "Not connected" : c.Status, c?.ConnectedAt, c?.ConnectedByName,
                c?.LastError, router.TestMode, router.CanSend, sent, s.PromoDailyCap, s.PromoCooldownDays);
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

        private static string UnsubscribeUrl(string baseUrl, ClaimsPrincipal u, Guid? token) =>
            baseUrl + "unsubscribe?t=" + EmailComposer.UnsubscribeKey(u.RequireCompanyId(), token ?? Guid.Empty);

        private static (string To, string Subject, string Body) Compose(Eligibility r, EmailTemplate t, OfferRequest b, ClaimsPrincipal u,
            EmailRouter router, string baseUrl)
        {
            var values = new OfferValues(EmailComposer.FirstName(r.CustomerName), u.GetCompanyName(), r.LastCategory ?? "camera gear",
                Clean(b.VoucherCode) ?? "", b.ValidUntil?.ToString("d MMM yyyy") ?? "");
            var to = router.Route(r.Email!, out var prefix);
            var text = EmailComposer.Fill(t.Body, values) + EmailComposer.Footer(u.GetCompanyName(), UnsubscribeUrl(baseUrl, u, r.UnsubscribeToken));
            return (to, prefix + EmailComposer.Fill(t.Subject, values), text);
        }

        private static string StripTestPrefix(string subject) => Regex.Replace(subject, @"^\[TEST for [^\]]*\] ", "");

        /// <summary>One email to Gmail; updates the row to Sent or Failed. invalid_grant marks the connection Expired.</summary>
        private static async Task DeliverAsync(TenantCrmDbContext db, EmailSend send, Guid? unsubscribeToken, ClaimsPrincipal u,
            SecretProtector p, IGmailClient gmail, IMemoryCache cache, string baseUrl, ILogger log, CancellationToken ct)
        {
            var started = System.Diagnostics.Stopwatch.StartNew();
            string? code = null;
            try
            {
                var access = await AccessTokenAsync(db, u, p, gmail, cache, ct);
                var mime = EmailComposer.Mime(send.ToAddress, send.Subject, send.Body, UnsubscribeUrl(baseUrl, u, unsubscribeToken));
                send.GmailMessageId = await gmail.SendAsync(access, mime, ct);
                send.Status = EmailSendStatus.Sent;
                send.Error = null;
            }
            catch (GmailException ex)
            {
                code = ex.Code;
                send.Status = EmailSendStatus.Failed;
                send.Error = ex.ForPeople;
                if (ex.Failure == GmailFailure.InvalidGrant) await MarkExpiredAsync(db, u, cache, ex.Code);
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                code = "decrypt";
                send.Status = EmailSendStatus.Failed;
                send.Error = "Gmail needs reconnecting in Store settings.";
                await MarkExpiredAsync(db, u, cache, "decrypt");
            }
            catch (HttpRequestException)
            {
                code = "network";
                send.Status = EmailSendStatus.Failed;
                send.Error = "Gmail couldn't be reached. Try again in a minute.";
            }
            await db.SaveChangesAsync(CancellationToken.None);   // the outcome is recorded even if the caller hung up
            log.LogInformation("email send action={Action} status={Status} gmail={Code} test={Test} ms={Ms}",
                send.ActionId, send.Status, code ?? "ok", send.TestMode, started.ElapsedMilliseconds);
        }

        private static async Task<string> AccessTokenAsync(TenantCrmDbContext db, ClaimsPrincipal u, SecretProtector p, IGmailClient gmail,
            IMemoryCache cache, CancellationToken ct)
        {
            if (cache.TryGetValue(CacheKey(u), out string? token) && token != null) return token;
            var row = await db.GmailConnections.AsNoTracking().FirstOrDefaultAsync(ct)
                ?? throw new GmailException(GmailFailure.InvalidGrant, "not_connected", "not connected");
            if (row.Status == GmailStatus.Expired) throw new GmailException(GmailFailure.InvalidGrant, "expired", "expired");
            var tokens = await gmail.RefreshAsync(p.Unprotect(row.RefreshTokenEnc), ct);
            cache.Set(CacheKey(u), tokens.AccessToken, TimeSpan.FromSeconds(Math.Max(60, tokens.ExpiresInSeconds - 60)));
            return tokens.AccessToken;
        }

        private static async Task MarkExpiredAsync(TenantCrmDbContext db, ClaimsPrincipal u, IMemoryCache cache, string code)
        {
            cache.Remove(CacheKey(u));
            var now = StoreClock.Now;
            await db.GmailConnections.ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, GmailStatus.Expired)
                .SetProperty(c => c.LastError, "Google: " + code).SetProperty(c => c.LastErrorAt, now));
        }

        private static SendView ToView(EmailSend s)
        {
            var status = s.Status == EmailSendStatus.Sending && StoreClock.Now - s.SentAt > StaleSending ? "Not confirmed" : s.Status;
            var error = status == "Not confirmed" ? "Not confirmed: check the account's Sent folder before sending again." : s.Error;
            return new SendView(s.SendId, s.ActionId, s.CustomerId, s.ToAddress, s.IntendedAddress, s.Subject, s.Body, status, error,
                s.GmailMessageId, s.TestMode, s.SentAt, s.SentByName, s.Attempts);
        }

        /// <summary>One customer's standing for an email offer (rule 2.3.1 of docs\RETENTION-EMAIL-DESIGN.md), read in one statement.</summary>
        private sealed record Eligibility(int CustomerId, string CustomerName, string? Email, bool IsActive, bool OptIn, DateTime? OptOutAt,
            Guid? UnsubscribeToken, string? Segment, string? Reasons, bool HasPending, DateTime? LastSent, string? LastCategory)
        {
            public Recipient ToRecipient(int cooldownDays)
            {
                var since = LastSent == null ? (int?)null : (StoreClock.Today - LastSent.Value.Date).Days;
                var reason =
                    // the specific reasons first: a customer just emailed is no longer "at risk" (the action counts as
                    // engagement), and "Has a pending action" says more than "Not at risk"
                    !IsActive ? "Inactive"
                    : Email == null || !EmailShape.IsMatch(Email) ? "No email"
                    : OptOutAt != null ? "Unsubscribed"
                    : !OptIn ? "No consent"
                    : HasPending ? "Has a pending action"
                    : since != null && since < cooldownDays ? $"Emailed {since} day{(since == 1 ? "" : "s")} ago (wait {cooldownDays})"
                    : Segment is not (RiskSegments.AtRisk or RiskSegments.Lost) ? "Not at risk"
                    : null;
                return new Recipient(CustomerId, CustomerName, Email, reason == null, reason);
            }
        }

        private static Task<List<Eligibility>> EligibilityAsync(TenantCrmDbContext db, List<int> ids) =>
            db.Customers.AsNoTracking().Where(c => ids.Contains(c.CustomerId)).Select(c => new Eligibility(
                c.CustomerId, c.CustomerName, c.EmailAddress, c.IsActive, c.EmailOptIn, c.EmailOptOutAt, c.UnsubscribeToken,
                db.CustomerRisk.Where(r => r.CustomerId == c.CustomerId).Select(r => r.Segment).FirstOrDefault(),
                db.CustomerRisk.Where(r => r.CustomerId == c.CustomerId).Select(r => r.Reasons).FirstOrDefault(),
                db.RetentionActions.Any(a => a.CustomerId == c.CustomerId && a.Status == RetentionStatus.Pending),
                db.EmailSends.Where(s => s.CustomerId == c.CustomerId && s.Status != EmailSendStatus.Failed).Max(s => (DateTime?)s.SentAt),
                db.Purchases.Where(x => x.CustomerId == c.CustomerId && !x.IsVoided).OrderByDescending(x => x.PurchaseDate)
                    .Select(x => x.Category!.Name).FirstOrDefault()))
            .ToListAsync();
    }
}
