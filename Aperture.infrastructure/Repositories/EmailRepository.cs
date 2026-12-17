using Aperture.Domain.Entities;
using Aperture.Domain.Entities.Manager.ReportsAndAnalytics;
using Aperture.Domain.Entities.Shared.ReportsAndAnalytics;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Email;
using Aperture.Domain.Models.Retention;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class EmailRepository : IEmailRepository
    {
        private readonly ITenantDbContextFactory _factory;
        private readonly MasterCrmDbContext _master;
        private readonly UserManager<ApplicationUser> _um;

        public EmailRepository(ITenantDbContextFactory factory, MasterCrmDbContext master, UserManager<ApplicationUser> um)
        {
            _factory = factory;
            _master = master;
            _um = um;
        }

        public async Task<EmailStatusData> GetStatusDataAsync(int companyId, string callerUserId)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var c = await db.GmailConnections.AsNoTracking()
                .Select(x => new
                {
                    x.Status, x.ConnectedAt, x.LastError,
                    ConnectedByName = x.ConnectedByUser != null ? x.ConnectedByUser.FullName : null
                })
                .FirstOrDefaultAsync();
            var s = await db.TenantSettings.AsNoTracking().FirstAsync();
            var today = StoreClock.Today;
            var sent = await db.EmailSends.CountAsync(x => x.SentAt >= today && x.Status != EmailSendStatus.Failed);
            var callerEmail = (await _um.FindByIdAsync(callerUserId))?.Email;
            return new EmailStatusData(c == null ? "Not connected" : c.Status, c?.ConnectedAt, c?.ConnectedByName,
                c?.LastError, sent, s.PromoDailyCap, s.PromoCooldownDays, callerEmail);
        }

        public async Task SaveConnectionAsync(int companyId, string refreshTokenEnc, string connectedByUserId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.GmailConnections.FindAsync(new object[] { GmailConnection.SingleRowId }, ct);
            if (row == null) db.GmailConnections.Add(row = new GmailConnection());
            row.RefreshTokenEnc = refreshTokenEnc;
            row.ConnectedAt = StoreClock.Now;
            row.ConnectedByUserId = connectedByUserId;
            row.Status = GmailStatus.Connected;
            row.LastError = null;
            row.LastErrorAt = null;
            await db.SaveChangesAsync(ct);
        }

        public async Task<string?> RemoveConnectionAsync(int companyId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.GmailConnections.FindAsync(new object[] { GmailConnection.SingleRowId }, ct);
            if (row == null) return null;
            var enc = row.RefreshTokenEnc;
            db.GmailConnections.Remove(row);
            await db.SaveChangesAsync(ct);
            return enc;
        }

        public async Task<RepoResult<PromoSettingsResponse>> UpdatePromoSettingsAsync(int companyId, PromoSettingsSave body)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var s = await db.TenantSettings.FindAsync(TenantSetting.SingleRowId);
            if (s == null) return RepoResult<PromoSettingsResponse>.Fail(RepoErrors.NotFound("The store settings"));
            s.PromoCooldownDays = body.PromoCooldownDays ?? s.PromoCooldownDays;
            s.PromoDailyCap = body.PromoDailyCap ?? s.PromoDailyCap;
            s.PromoConversionWindowDays = body.PromoConversionWindowDays ?? s.PromoConversionWindowDays;
            s.PromoHoldoutPercent = body.PromoHoldoutPercent ?? s.PromoHoldoutPercent;
            await db.SaveChangesAsync();
            return RepoResult<PromoSettingsResponse>.Ok(new PromoSettingsResponse(s.PromoCooldownDays, s.PromoDailyCap, s.PromoConversionWindowDays, s.PromoHoldoutPercent));
        }

        public async Task<PromotionHoldoutSummary> GetHoldoutSummaryAsync(int companyId, DateTime? from, DateTime? to, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var s = await db.TenantSettings.AsNoTracking().FirstAsync(ct);
            var end = (to ?? StoreClock.Today).Date;
            var start = (from ?? end.AddMonths(-12).AddDays(1)).Date;
            var endExcl = end.AddDays(1);

            var sentQ = db.EmailSends.AsNoTracking()
                .Where(x => !x.TestMode && x.Status == EmailSendStatus.Sent && x.SentAt >= start && x.SentAt < endExcl);
            var sentCount = await sentQ.CountAsync(ct);
            var sentConverted = await sentQ.CountAsync(x => x.ConvertedReceiptId != null, ct);

            var holdQ = db.PromotionHoldouts.AsNoTracking()
                .Where(h => h.HeldOutAt >= start && h.HeldOutAt < endExcl);
            var holdCount = await holdQ.CountAsync(ct);
            var holdConverted = await holdQ.CountAsync(h => h.ConvertedReceiptId != null, ct);

            var items = await holdQ.OrderByDescending(h => h.HeldOutAt).Take(100)
                .Select(h => new PromotionHoldoutRow(
                    h.HoldoutId, h.CustomerId, h.Customer!.CustomerName, h.TemplateId, h.Template!.Name,
                    h.RuleId, h.HeldOutAt, h.Segment, h.LifetimeValue, h.ConversionWindowDays,
                    h.ConvertedReceiptId, h.ConvertedAt))
                .ToListAsync(ct);

            static decimal? Pct(int n, int d) => d == 0 ? null : Math.Round(100m * n / d, 1);
            var sentRate = Pct(sentConverted, sentCount);
            var holdRate = Pct(holdConverted, holdCount);
            decimal? lift = sentRate != null && holdRate != null ? Math.Round(sentRate.Value - holdRate.Value, 1) : null;

            return new PromotionHoldoutSummary(s.PromoHoldoutPercent, s.PromoConversionWindowDays,
                sentCount, sentConverted, sentRate, holdCount, holdConverted, holdRate, lift, items);
        }

        public async Task<Paged<EmailTemplateDto>> ListTemplatesAsync(int companyId, bool includeInactive, int? page, int? size)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await db.EmailTemplates.AsNoTracking().Where(t => includeInactive || t.IsActive)
                .OrderBy(t => t.SortOrder).ThenBy(t => t.Name)
                .Select(t => new EmailTemplateDto(t.TemplateId, t.Name, t.Subject, t.Body, t.SortOrder, t.IsActive))
                .ToPagedAsync(page, size);
        }

        public async Task<RepoResult<EmailTemplateDto>> CreateTemplateAsync(int companyId, string name, string subject, string body, short sortOrder, bool isActive)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (await db.EmailTemplates.AsNoTracking().AnyAsync(t => t.Name == name))
                return RepoResult<EmailTemplateDto>.Fail(RepoErrors.Field("name", $"A template named '{name}' already exists.", 409));
            var row = new EmailTemplate { Name = name, Subject = subject, Body = body, SortOrder = sortOrder, IsActive = isActive };
            db.EmailTemplates.Add(row);
            await db.SaveChangesAsync();
            return RepoResult<EmailTemplateDto>.Ok(new EmailTemplateDto(row.TemplateId, row.Name, row.Subject, row.Body, row.SortOrder, row.IsActive));
        }

        public async Task<RepoResult<EmailTemplateDto>> UpdateTemplateAsync(int companyId, int id, string name, string subject, string body, short sortOrder, bool isActive)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.EmailTemplates.FindAsync(id);
            if (row == null) return RepoResult<EmailTemplateDto>.Fail(RepoErrors.NotFound("The template"));
            if (await db.EmailTemplates.AsNoTracking().AnyAsync(t => t.Name == name && t.TemplateId != id))
                return RepoResult<EmailTemplateDto>.Fail(RepoErrors.Field("name", $"A template named '{name}' already exists.", 409));
            row.Name = name; row.Subject = subject; row.Body = body; row.SortOrder = sortOrder; row.IsActive = isActive;
            await db.SaveChangesAsync();
            return RepoResult<EmailTemplateDto>.Ok(new EmailTemplateDto(row.TemplateId, row.Name, row.Subject, row.Body, row.SortOrder, row.IsActive));
        }

        public async Task<(int CooldownDays, List<EmailEligibility> Rows)> LoadRecipientsAsync(int companyId, List<int> ids)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var settings = await db.TenantSettings.AsNoTracking().FirstAsync();
            var rows = await EligibilityAsync(db, ids);
            return (settings.PromoCooldownDays, rows);
        }

        public async Task<RepoResult<EmailPreviewData>> LoadPreviewDataAsync(int companyId, string callerUserId, int? templateId, List<int> ids)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var templateRow = templateId is int tid
                ? await db.EmailTemplates.AsNoTracking().Where(t => t.TemplateId == tid && t.IsActive)
                    .Select(t => new { t.TemplateId, t.Name, t.Subject, t.Body, t.PreviewText, t.SortOrder, t.IsActive })
                    .FirstOrDefaultAsync()
                : null;
            if (templateRow == null) return RepoResult<EmailPreviewData>.Fail(RepoErrors.Field("templateId", "Pick a template."));
            var template = new EmailTemplateDto(templateRow.TemplateId, templateRow.Name, templateRow.Subject, templateRow.Body, templateRow.SortOrder, templateRow.IsActive);
            var blocks = await LoadBlocksAsync(db, templateRow.TemplateId);
            var blockSet = blocks.Count > 0 ? new EmailBlockSet(templateRow.PreviewText, blocks) : null;
            var callerEmail = (await _um.FindByIdAsync(callerUserId))?.Email;
            var rows = await EligibilityAsync(db, ids);
            var ruleIds = rows.Where(r => r.MatchedRuleId != null).Select(r => r.MatchedRuleId!.Value).Distinct().ToList();
            var rules = await db.RetentionRules.AsNoTracking().Where(r => ruleIds.Contains(r.RuleId))
                .Select(r => new PreviewRule(r.RuleId, r.Name, r.BusinessReason, r.DefaultTemplateId)).ToListAsync();
            var categories = await db.EmailTemplateCategories.AsNoTracking().Where(tc => tc.TemplateId == templateRow.TemplateId)
                .Select(tc => tc.Category!.Name).ToListAsync();
            var cooldown = (await RepoHelpers.GetSettingsAsync(db)).PromoCooldownDays;
            return RepoResult<EmailPreviewData>.Ok(new EmailPreviewData(template, callerEmail, rows, blockSet, rules, categories, cooldown));
        }

        public async Task<string?> GetUserEmailAsync(string userId) =>
            (await _um.FindByIdAsync(userId))?.Email;

        public async Task<RepoResult<List<QueuedEmailItem>>> ReserveSendBatchAsync(
            int companyId, Actor actor, SendBatchReserveInput input, CancellationToken ct = default)
        {
            var assignee = !string.IsNullOrWhiteSpace(input.AssignedToUserId) ? await _um.FindByIdAsync(input.AssignedToUserId) : null;
            if (assignee == null || assignee.CompanyId != companyId || !assignee.IsActive)
                return RepoResult<List<QueuedEmailItem>>.Fail(RepoErrors.Field("assignedToUserId", "Pick who will follow up."));
            var role = (await _um.GetRolesAsync(assignee)).FirstOrDefault();
            if (role is not (AppRoles.Staff or AppRoles.Manager))
                return RepoResult<List<QueuedEmailItem>>.Fail(RepoErrors.Field("assignedToUserId", "Assign it to Staff or a Manager."));

            await using var db = await _factory.CreateAsync(companyId);
            var connection = await db.GmailConnections.AsNoTracking().FirstOrDefaultAsync(ct);
            if (connection == null) return RepoResult<List<QueuedEmailItem>>.Fail(RepoErrors.Conflict("Connect Gmail in Store settings first."));
            if (connection.Status == GmailStatus.Expired) return RepoResult<List<QueuedEmailItem>>.Fail(RepoErrors.Conflict("Gmail needs reconnecting in Store settings."));
            var template = await db.EmailTemplates.AsNoTracking()
                .Where(t => t.TemplateId == input.TemplateId && t.IsActive)
                .Select(t => new EmailTemplateDto(t.TemplateId, t.Name, t.Subject, t.Body, t.SortOrder, t.IsActive))
                .FirstOrDefaultAsync(ct);
            if (template == null) return RepoResult<List<QueuedEmailItem>>.Fail(RepoErrors.Field("templateId", "Pick a template."));
            var typeId = await db.RetentionActionTypes.Where(t => t.Code == ActionTypeCodes.EmailOffer)
                .Select(t => (int?)t.ActionTypeId).FirstOrDefaultAsync(ct);
            if (typeId == null)
                return RepoResult<List<QueuedEmailItem>>.Fail(RepoErrors.Problem(500, "The Email offer action type is missing (run the RetentionEmail migration)."));

            var queued = new List<(EmailEligibility Who, RetentionAction Action, EmailSend Send)>();
            await using (var tx = await db.Database.BeginTransactionAsync(ct))
            {
                await db.Database.ExecuteSqlRawAsync("EXEC sp_getapplock @Resource = N'email-send', @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 15000", ct);
                var settings = await db.TenantSettings.AsNoTracking().FirstAsync(ct);
                var rows = await EligibilityAsync(db, input.CustomerIds);
                var missing = input.CustomerIds.Except(rows.Select(r => r.CustomerId)).ToList();
                if (missing.Count > 0) return RepoResult<List<QueuedEmailItem>>.Fail(RepoErrors.NotFound($"Customer {missing[0]}"));
                var refused = rows.Select(r => input.ToRecipient(r, settings.PromoCooldownDays)).Where(r => !r.CanEmail).ToList();
                if (refused.Count > 0)
                    return RepoResult<List<QueuedEmailItem>>.Fail(RepoErrors.Conflict(
                        string.Join(" ", refused.Select(r => $"{r.CustomerName}: {r.Reason}.")),
                        new Dictionary<string, object?> { ["field"] = "customerIds", ["refused"] = refused }));
                var today = StoreClock.Today;
                var sentToday = await db.EmailSends.CountAsync(s => s.SentAt >= today && s.Status != EmailSendStatus.Failed, ct);
                // final round P7: the facts behind each action and the reason for this offer, frozen with the send
                var evidence = await PromotionEvidence.LoadAsync(db, input.CustomerIds, ct);
                var templateCategories = await db.EmailTemplateCategories.AsNoTracking().Where(tc => tc.TemplateId == input.TemplateId)
                    .Select(tc => tc.Category!.Name).ToListAsync(ct);
                var ruleTemplates = await db.RetentionRules.AsNoTracking().Where(k => k.DefaultTemplateId != null)
                    .Select(k => new { k.RuleId, k.DefaultTemplateId }).ToDictionaryAsync(k => k.RuleId, k => k.DefaultTemplateId, ct);
                var position = 0;
                if (sentToday + rows.Count > settings.PromoDailyCap)
                    return RepoResult<List<QueuedEmailItem>>.Fail(RepoErrors.Conflict(
                        $"Today's limit is {settings.PromoDailyCap}: {sentToday} sent, {rows.Count} selected.",
                        new Dictionary<string, object?> { ["field"] = "customerIds" }));

                foreach (var r in rows)
                {
                    var (to, subject, text) = input.Composer(r, template);
                    var action = new RetentionAction
                    {
                        CustomerId = r.CustomerId, ActionTypeId = typeId.Value, InsightSource = input.InsightSource, RiskReasons = r.Reasons,
                        TriggeredRuleId = r.MatchedRuleId,
                        Justification = input.Justification, AssignedToUserId = assignee.Id, DueDate = input.DueDate.Date,
                        Status = RetentionStatus.Pending, CreatedByUserId = actor.UserId, CreatedAt = StoreClock.Now,
                        BranchId = actor.BranchId
                    };
                    var send = new EmailSend
                    {
                        Action = action, CustomerId = r.CustomerId, ToAddress = to, IntendedAddress = r.Email!, Subject = subject, Body = text,
                        Status = EmailSendStatus.Sending, TestMode = input.TestMode, SentAt = StoreClock.Now,
                        SentByUserId = actor.UserId
                    };
                    db.RetentionActions.Add(action);
                    foreach (var (reasonId, summary) in RiskReasonParser.Parse(r.Reasons, r.Segment))
                        db.RetentionActionReasons.Add(new RetentionActionReason { Action = action, ReasonId = reasonId, ObservedSummary = summary });
                    db.EmailSends.Add(send);
                    db.RetentionActionEvidence.AddRange(PromotionEvidence.For(evidence, r.CustomerId, action, settings));
                    evidence.Facts.TryGetValue(r.CustomerId, out var facts);
                    var categoryMatch = r.LastCategory != null ? templateCategories.FirstOrDefault(c => string.Equals(c, r.LastCategory, StringComparison.OrdinalIgnoreCase)) : null;
                    var ruleDefault = r.MatchedRuleId is int mr && ruleTemplates.TryGetValue(mr, out var dt) && dt == input.TemplateId;
                    db.EmailSendEvidence.Add(new Aperture.Domain.Entities.Shared.ReportsAndAnalytics.EmailSendEvidence
                    {
                        Send = send, CheckedAt = StoreClock.Now,
                        ConsentOptIn = r.OptIn, ConsentAt = r.OptInAt, ConsentSource = r.OptInSource, Unsubscribed = r.OptOutAt != null,
                        AddressValid = true, CooldownDays = settings.PromoCooldownDays, LastPromoAt = r.LastSent,
                        CooldownPassed = r.LastSent == null || (today - r.LastSent.Value.Date).Days >= settings.PromoCooldownDays,
                        SentTodayBefore = sentToday + position, DailyCap = settings.PromoDailyCap, Segment = r.Segment ?? "",
                        TemplateId = input.TemplateId, RuleId = r.MatchedRuleId,
                        TemplateReason = ruleDefault ? Aperture.Domain.Entities.Shared.ReportsAndAnalytics.OfferReasons.RuleDefault
                            : categoryMatch != null ? Aperture.Domain.Entities.Shared.ReportsAndAnalytics.OfferReasons.CategoryMatch
                            : Aperture.Domain.Entities.Shared.ReportsAndAnalytics.OfferReasons.StaffChoice,
                        LastCategory = r.LastCategory, CategoryMatch = categoryMatch,
                        ValueBand = facts?.ValueBand, LifetimeValue = facts?.LifetimeValue
                    });
                    position++;
                    queued.Add((r, action, send));
                }
                try { await db.SaveChangesAsync(ct); }
                catch (DbUpdateException)
                {
                    return RepoResult<List<QueuedEmailItem>>.Fail(RepoErrors.Conflict("Someone else just logged an action for one of these customers. Refresh the list."));
                }
                await tx.CommitAsync(ct);
            }

            return RepoResult<List<QueuedEmailItem>>.Ok(queued.Select(q => new QueuedEmailItem(
                q.Who.CustomerId, q.Who.CustomerName, q.Action.ActionId, q.Send.SendId, q.Who.UnsubscribeToken,
                q.Send.ToAddress, q.Send.Subject, q.Send.Body, q.Send.TestMode)).ToList());
        }

        public async Task<RepoResult<(SendView Send, Guid? UnsubscribeToken, string? CallerEmail)>> PrepareRetryAsync(
            int companyId, string callerUserId, int sendId, TimeSpan staleSending,
            Func<string, string, string?, (bool CanSend, string To, string Subject, bool TestMode)> routeAndPrepare,
            CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var send = await db.EmailSends.Include(s => s.SentByUser).FirstOrDefaultAsync(s => s.SendId == sendId, ct);
            if (send == null) return RepoResult<(SendView, Guid?, string?)>.Fail(RepoErrors.NotFound("The email"));
            var stale = send.Status == EmailSendStatus.Sending && StoreClock.Now - send.SentAt > staleSending;
            if (send.Status != EmailSendStatus.Failed && !stale)
                return RepoResult<(SendView, Guid?, string?)>.Fail(RepoErrors.Conflict("Only a failed email can be sent again."));
            var customer = await db.Customers.AsNoTracking().Where(c => c.CustomerId == send.CustomerId)
                .Select(c => new { c.EmailOptIn, c.EmailOptOutAt, c.UnsubscribeToken }).FirstAsync(ct);
            if (!customer.EmailOptIn || customer.EmailOptOutAt != null)
                return RepoResult<(SendView, Guid?, string?)>.Fail(RepoErrors.Conflict("This customer has unsubscribed since. Nothing was sent."));

            var callerEmail = (await _um.FindByIdAsync(callerUserId))?.Email;
            var (canSend, to, subject, testMode) = routeAndPrepare(send.IntendedAddress, send.Subject, callerEmail);
            if (!canSend)
                return RepoResult<(SendView, Guid?, string?)>.Fail(RepoErrors.Field("testRecipients", "", 409));

            send.ToAddress = to;
            send.Subject = subject;
            send.TestMode = testMode;
            send.Attempts++;
            send.Status = EmailSendStatus.Sending;
            send.Error = null;
            send.SentAt = StoreClock.Now;
            await db.SaveChangesAsync(ct);
            return RepoResult<(SendView, Guid?, string?)>.Ok((ToView(send, staleSending), customer.UnsubscribeToken, callerEmail));
        }

        public async Task<(string? RefreshTokenEnc, string? Status)> GetConnectionForSendAsync(int companyId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.GmailConnections.AsNoTracking().FirstOrDefaultAsync(ct);
            return row == null ? (null, null) : (row.RefreshTokenEnc, row.Status);
        }

        public async Task<SendView?> UpdateSendOutcomeAsync(int companyId, int sendId, string status, string? gmailMessageId, string? error, TimeSpan staleSending)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var send = await db.EmailSends.Include(s => s.SentByUser).FirstOrDefaultAsync(s => s.SendId == sendId);
            if (send == null) return null;
            send.Status = status;
            if (gmailMessageId != null) send.GmailMessageId = gmailMessageId;
            send.Error = error;
            await db.SaveChangesAsync(CancellationToken.None);
            return ToView(send, staleSending);
        }

        public async Task MarkConnectionExpiredAsync(int companyId, string code)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var now = StoreClock.Now;
            await db.GmailConnections.ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, GmailStatus.Expired)
                .SetProperty(c => c.LastError, "Google: " + code).SetProperty(c => c.LastErrorAt, now));
        }

        public async Task<SendEvidenceView?> GetSendEvidenceAsync(int companyId, Actor actor, int sendId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var s = await db.EmailSends.AsNoTracking().Where(x => x.SendId == sendId)
                .Select(x => new
                {
                    x.SendId, x.ActionId, x.CustomerId, x.SentAt, x.TestMode, x.Status, x.ConvertedReceiptId, x.ConvertedAt, x.ConversionWindowDays,
                    CustomerName = db.Customers.Where(c => c.CustomerId == x.CustomerId).Select(c => c.CustomerName).FirstOrDefault(),
                    ReceiptNo = db.Receipts.Where(r => r.ReceiptId == x.ConvertedReceiptId).Select(r => r.ReceiptNo).FirstOrDefault()
                }).FirstOrDefaultAsync(ct);
            if (s == null) return null;
            var action = await RetentionRepository.ActionEvidenceAsync(db, actor, s.ActionId, ct);
            if (action == null) return null;   // not visible to this user
            var e = await db.EmailSendEvidence.AsNoTracking().Where(x => x.SendId == sendId)
                .Select(x => new
                {
                    x.CheckedAt, x.ConsentOptIn, x.ConsentAt, x.ConsentSource, x.Unsubscribed, x.AddressValid, x.CooldownDays, x.LastPromoAt,
                    x.CooldownPassed, x.SentTodayBefore, x.DailyCap, x.Segment, x.TemplateId, x.RuleId, x.TemplateReason, x.LastCategory,
                    x.CategoryMatch, x.ValueBand, x.LifetimeValue,
                    TemplateName = db.EmailTemplates.Where(t => t.TemplateId == x.TemplateId).Select(t => t.Name).FirstOrDefault(),
                    RuleName = db.RetentionRules.Where(r => r.RuleId == x.RuleId).Select(r => r.Name).FirstOrDefault(),
                    RulePriority = db.RetentionRules.Where(r => r.RuleId == x.RuleId).Select(r => (short?)r.Priority).FirstOrDefault()
                }).FirstOrDefaultAsync(ct);

            // Phase C: Enrich with 4-Pillar Promotion Grounds Dossier (anchor CRM records + deterministic rationale)
            var lastReceipt = await db.Receipts.AsNoTracking()
                .Where(r => r.CustomerId == s.CustomerId && r.Lines.Any(p => !p.IsVoided))
                .OrderByDescending(r => r.PurchaseDate).ThenByDescending(r => r.ReceiptId)
                .Select(r => new
                {
                    r.ReceiptNo, r.PurchaseDate,
                    Items = r.Lines.Where(p => !p.IsVoided).Select(p => p.ItemName).Take(3).ToList()
                })
                .FirstOrDefaultAsync(ct);
            var purchaseCount = await db.Receipts.AsNoTracking()
                .CountAsync(r => r.CustomerId == s.CustomerId && r.Lines.Any(p => !p.IsVoided), ct);
            var openComplaintId = await db.Complaints.AsNoTracking()
                .Where(c => c.CustomerId == s.CustomerId && c.Status != ComplaintStatus.Resolved)
                .OrderBy(c => c.CreatedAt)
                .Select(c => (int?)c.ComplaintId).FirstOrDefaultAsync(ct);
            var recentRatingAvg = await db.CustomerRisk.AsNoTracking()
                .Where(r => r.CustomerId == s.CustomerId)
                .Select(r => r.RecentAvgRating).FirstOrDefaultAsync(ct);
            decimal? convertedAmount = s.ConvertedReceiptId == null ? null
                : await db.Purchases.AsNoTracking()
                    .Where(p => p.ReceiptId == s.ConvertedReceiptId && !p.IsVoided)
                    .SumAsync(p => (decimal?)p.Amount, ct);
            var heldOut = await db.PromotionHoldouts.AsNoTracking()
                .AnyAsync(h => h.CustomerId == s.CustomerId && h.HeldOutAt >= s.SentAt.AddDays(-1) && h.HeldOutAt <= s.SentAt.AddDays(1), ct);

            var triggerRuleId = e?.RuleId ?? action.RuleId;
            var triggerRuleName = e?.RuleName ?? action.RuleName;
            var itemsSummary = lastReceipt == null || lastReceipt.Items.Count == 0 ? null : string.Join(", ", lastReceipt.Items);
            var triggerGrounds = new TriggerGroundsView(
                triggerRuleId, triggerRuleName, action.RuleBusinessReason, e?.RulePriority,
                action.Items, lastReceipt?.ReceiptNo, lastReceipt?.PurchaseDate, itemsSummary,
                openComplaintId, recentRatingAvg);

            var ltvText = e?.LifetimeValue is decimal ltv ? $"₱{ltv:N2}" : "recorded spend";
            var bandText = string.IsNullOrWhiteSpace(e?.ValueBand) ? "customer" : $"{e!.ValueBand} tier";
            var catText = string.IsNullOrWhiteSpace(e?.LastCategory) ? "camera gear" : e!.LastCategory;
            var reasonText = e?.TemplateReason switch
            {
                "RuleDefault" => $"template \"{e.TemplateName ?? "selected"}\" is the default offer for rule \"{triggerRuleName ?? "retention rule"}\"",
                "CategoryMatch" => $"template \"{e.TemplateName ?? "selected"}\" promotes {e.CategoryMatch ?? catText}",
                _ => $"template \"{e?.TemplateName ?? "selected"}\" was chosen by store staff"
            };
            var rationale = $"Selected because customer is in {bandText} ({ltvText}, {purchaseCount} receipt{(purchaseCount == 1 ? "" : "s")}), last bought {catText}"
                + (lastReceipt != null ? $" ({lastReceipt.ReceiptNo} on {lastReceipt.PurchaseDate:MMM d, yyyy})" : "")
                + $", and {reasonText}.";

            var offerGrounds = new OfferGroundsView(
                e?.ValueBand, e?.LifetimeValue, purchaseCount, e?.LastCategory, e?.CategoryMatch,
                e?.TemplateReason ?? "StaffChoice", e?.TemplateId, e?.TemplateName, rationale);

            ComplianceGroundsView? complianceGrounds = e == null ? null : new ComplianceGroundsView(
                e.CheckedAt, e.ConsentOptIn, e.ConsentAt, e.ConsentSource, e.Unsubscribed, e.AddressValid,
                e.CooldownDays, e.LastPromoAt, e.CooldownPassed, e.SentTodayBefore, e.DailyCap,
                e.ConsentOptIn && !e.Unsubscribed && e.AddressValid && e.CooldownPassed && e.SentTodayBefore < e.DailyCap);

            int? daysToConvert = s.ConvertedAt.HasValue ? Math.Max(0, (s.ConvertedAt.Value.Date - s.SentAt.Date).Days) : null;
            var attributionGrounds = new AttributionGroundsView(
                s.ConvertedReceiptId != null, s.ReceiptNo, convertedAmount, s.ConvertedAt,
                daysToConvert, s.ConversionWindowDays, heldOut);

            var dossier = new PromotionGroundsDossier(triggerGrounds, offerGrounds, complianceGrounds, attributionGrounds);

            return new SendEvidenceView(s.SendId, s.ActionId, s.CustomerId, s.CustomerName ?? "", s.SentAt, s.TestMode, s.Status,
                e == null ? null : new SendEligibilityView(e.CheckedAt, e.ConsentOptIn, e.ConsentAt, e.ConsentSource, e.Unsubscribed, e.AddressValid,
                    e.CooldownDays, e.LastPromoAt, e.CooldownPassed, e.SentTodayBefore, e.DailyCap, e.Segment),
                e == null ? null : new SendOfferView(e.TemplateId, e.TemplateName, e.TemplateReason, e.RuleId, e.RuleName, e.LastCategory,
                    e.CategoryMatch, e.ValueBand, e.LifetimeValue),
                new SendConversionView(s.ConvertedReceiptId != null, s.ReceiptNo, s.ConvertedAt, s.ConversionWindowDays),
                action, dossier);
        }

        public async Task<List<SendView>> ListSendsAsync(int companyId, int? actionId, int? customerId, TimeSpan staleSending)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var q = db.EmailSends.AsNoTracking().Include(s => s.SentByUser).AsQueryable();
            if (actionId != null) q = q.Where(s => s.ActionId == actionId);
            if (customerId != null) q = q.Where(s => s.CustomerId == customerId);
            return (await q.OrderByDescending(s => s.SentAt).Take(50).ToListAsync()).Select(s => ToView(s, staleSending)).ToList();
        }

        public async Task<(string StoreName, int UpdatedRows)> UnsubscribeByTokenAsync(int companyId, Guid token)
        {
            var store = await _master.Companies.AsNoTracking().Where(c => c.CompanyId == companyId)
                .Select(c => c.CompanyName).FirstOrDefaultAsync() ?? "the store";
            await using var db = await _factory.CreateAsync(companyId);
            var now = StoreClock.Now;
            var n = await db.Customers.Where(c => c.UnsubscribeToken == token && c.EmailOptOutAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.EmailOptOutAt, now).SetProperty(c => c.EmailOptIn, false));
            return (store, n);
        }

        // ---------------- B2: email template blocks & images ----------------

        public async Task<RepoResult<EmailBlockSet>> GetTemplateBlocksAsync(int companyId, int templateId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var tpl = await db.EmailTemplates.AsNoTracking()
                .Where(t => t.TemplateId == templateId)
                .Select(t => new { t.TemplateId, t.PreviewText })
                .FirstOrDefaultAsync(ct);
            if (tpl == null) return RepoResult<EmailBlockSet>.Fail(RepoErrors.NotFound("The template"));
            var blocks = await LoadBlocksAsync(db, templateId, ct);
            return RepoResult<EmailBlockSet>.Ok(new EmailBlockSet(tpl.PreviewText, blocks));
        }

        public async Task<RepoResult<EmailBlockSet>> SaveTemplateBlocksAsync(
            int companyId, int templateId, string? previewText, List<EmailBlockDto> blocks, string generatedPlainBody, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var tpl = await db.EmailTemplates.FirstOrDefaultAsync(t => t.TemplateId == templateId, ct);
            if (tpl == null) return RepoResult<EmailBlockSet>.Fail(RepoErrors.NotFound("The template"));

            var imageIds = blocks.Where(b => b.ImageId != null).Select(b => b.ImageId!.Value).Distinct().ToList();
            if (imageIds.Count > 0)
            {
                var foundIds = await db.EmailImages.AsNoTracking()
                    .Where(i => imageIds.Contains(i.ImageId))
                    .Select(i => i.ImageId)
                    .ToListAsync(ct);
                var missing = imageIds.Except(foundIds).FirstOrDefault();
                if (missing > 0)
                    return RepoResult<EmailBlockSet>.Fail(RepoErrors.Field("blocks", $"Image #{missing} was not found."));
            }

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var existing = await db.EmailTemplateBlocks.Where(b => b.TemplateId == templateId).ToListAsync(ct);
            if (existing.Count > 0)
            {
                db.EmailTemplateBlocks.RemoveRange(existing);
                await db.SaveChangesAsync(ct);
            }

            short order = 1;
            foreach (var b in blocks)
            {
                var typeId = EmailBlockTypeCodes.IdOf(b.Type)!.Value;
                db.EmailTemplateBlocks.Add(new EmailTemplateBlock
                {
                    TemplateId = templateId,
                    BlockTypeId = typeId,
                    SortOrder = order++,
                    Text = b.Text,
                    ImageId = b.ImageId,
                    AltText = b.AltText,
                    LinkUrl = b.LinkUrl
                });
            }

            tpl.PreviewText = previewText;
            tpl.Body = generatedPlainBody.Length <= 4000 ? generatedPlainBody : generatedPlainBody[..4000];
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var saved = await LoadBlocksAsync(db, templateId, ct);
            return RepoResult<EmailBlockSet>.Ok(new EmailBlockSet(tpl.PreviewText, saved));
        }

        public async Task<RepoResult<EmailImageInfo>> SaveImageAsync(
            int companyId, string fileName, string contentType, int width, int height, byte[] bytes, string uploadedByUserId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = new EmailImage
            {
                FileName = fileName.Length <= 120 ? fileName : fileName[..120],
                ContentType = contentType,
                Width = width,
                Height = height,
                SizeBytes = bytes.Length,
                Bytes = bytes,
                UploadedAt = StoreClock.Now,
                UploadedByUserId = uploadedByUserId
            };
            db.EmailImages.Add(row);
            await db.SaveChangesAsync(ct);
            return RepoResult<EmailImageInfo>.Ok(new EmailImageInfo(row.ImageId, row.Width, row.Height, row.SizeBytes));
        }

        public async Task<EmailImageBinary?> GetImageAsync(int companyId, int imageId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await db.EmailImages.AsNoTracking()
                .Where(i => i.ImageId == imageId)
                .Select(i => new EmailImageBinary(i.ImageId, i.FileName, i.ContentType, i.Bytes))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<List<EmailImageBinary>> GetImagesAsync(int companyId, IEnumerable<int> imageIds, CancellationToken ct = default)
        {
            var ids = imageIds.Distinct().ToList();
            if (ids.Count == 0) return new List<EmailImageBinary>();
            await using var db = await _factory.CreateAsync(companyId);
            return await db.EmailImages.AsNoTracking()
                .Where(i => ids.Contains(i.ImageId))
                .Select(i => new EmailImageBinary(i.ImageId, i.FileName, i.ContentType, i.Bytes))
                .ToListAsync(ct);
        }

        public async Task<RepoResult<List<EmailTemplateCategoryLink>>> GetTemplateCategoriesAsync(int companyId, int templateId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (!await db.EmailTemplates.AsNoTracking().AnyAsync(t => t.TemplateId == templateId, ct))
                return RepoResult<List<EmailTemplateCategoryLink>>.Fail(RepoErrors.NotFound("The template"));
            var list = await db.EmailTemplateCategories.AsNoTracking()
                .Where(x => x.TemplateId == templateId)
                .OrderBy(x => x.Category!.Name)
                .Select(x => new EmailTemplateCategoryLink(x.CategoryId, x.Category!.Name, x.Category.Kind))
                .ToListAsync(ct);
            return RepoResult<List<EmailTemplateCategoryLink>>.Ok(list);
        }

        public async Task<RepoResult<List<EmailTemplateCategoryLink>>> SaveTemplateCategoriesAsync(int companyId, int templateId, List<int> categoryIds, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (!await db.EmailTemplates.AsNoTracking().AnyAsync(t => t.TemplateId == templateId, ct))
                return RepoResult<List<EmailTemplateCategoryLink>>.Fail(RepoErrors.NotFound("The template"));

            var distinct = categoryIds.Distinct().ToList();
            if (distinct.Count > 0)
            {
                var validCount = await db.ProductCategories.AsNoTracking().CountAsync(c => distinct.Contains(c.CategoryId) && c.IsActive, ct);
                if (validCount != distinct.Count)
                    return RepoResult<List<EmailTemplateCategoryLink>>.Fail(RepoErrors.Field("categoryIds", "One or more selected categories do not exist or are inactive."));
            }

            var existing = await db.EmailTemplateCategories.Where(x => x.TemplateId == templateId).ToListAsync(ct);
            db.EmailTemplateCategories.RemoveRange(existing);
            foreach (var cid in distinct)
                db.EmailTemplateCategories.Add(new EmailTemplateCategory { TemplateId = templateId, CategoryId = cid });
            await db.SaveChangesAsync(ct);

            var updated = await db.EmailTemplateCategories.AsNoTracking()
                .Where(x => x.TemplateId == templateId)
                .OrderBy(x => x.Category!.Name)
                .Select(x => new EmailTemplateCategoryLink(x.CategoryId, x.Category!.Name, x.Category.Kind))
                .ToListAsync(ct);
            return RepoResult<List<EmailTemplateCategoryLink>>.Ok(updated);
        }

        private static Task<List<EmailBlockDto>> LoadBlocksAsync(TenantCrmDbContext db, int templateId, CancellationToken ct = default) =>
            db.EmailTemplateBlocks.AsNoTracking()
                .Where(b => b.TemplateId == templateId)
                .OrderBy(b => b.SortOrder)
                .Select(b => new EmailBlockDto(b.BlockId, b.BlockType!.Name, b.SortOrder, b.Text, b.ImageId, b.AltText, b.LinkUrl))
                .ToListAsync(ct);

        private static SendView ToView(EmailSend s, TimeSpan staleSending)
        {
            var status = s.Status == EmailSendStatus.Sending && StoreClock.Now - s.SentAt > staleSending ? "Not confirmed" : s.Status;
            var error = status == "Not confirmed" ? "Not confirmed: check the account's Sent folder before sending again." : s.Error;
            return new SendView(s.SendId, s.ActionId, s.CustomerId, s.ToAddress, s.IntendedAddress, s.Subject, s.Body, status, error,
                s.GmailMessageId, s.TestMode, s.SentAt, s.SentByUser?.FullName ?? "", s.Attempts);
        }

        private static Task<List<EmailEligibility>> EligibilityAsync(TenantCrmDbContext db, List<int> ids) =>
            db.Customers.AsNoTracking().Where(c => ids.Contains(c.CustomerId)).Select(c => new EmailEligibility(
                c.CustomerId, c.CustomerName, c.EmailAddress, c.IsActive, c.EmailOptIn, c.EmailOptOutAt, c.UnsubscribeToken,
                db.CustomerRisk.Where(r => r.CustomerId == c.CustomerId).Select(r => r.Segment).FirstOrDefault(),
                db.CustomerRisk.Where(r => r.CustomerId == c.CustomerId).Select(r => r.Reasons).FirstOrDefault(),
                db.RetentionActions.Any(a => a.CustomerId == c.CustomerId && a.Status == RetentionStatus.Pending),
                db.EmailSends.Where(s => s.CustomerId == c.CustomerId && s.Status != EmailSendStatus.Failed).Max(s => (DateTime?)s.SentAt),
                db.Purchases.Where(x => x.Receipt!.CustomerId == c.CustomerId && !x.IsVoided).OrderByDescending(x => x.Receipt!.PurchaseDate)
                    .Select(x => x.Category!.Name).FirstOrDefault(),
                db.CustomerRisk.Where(r => r.CustomerId == c.CustomerId).Select(r => r.MatchedRuleId).FirstOrDefault(),
                c.EmailOptInAt, c.EmailOptInSource))
            .ToListAsync();
    }
}
