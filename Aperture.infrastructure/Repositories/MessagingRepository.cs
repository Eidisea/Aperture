using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Messaging;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class MessagingRepository : IMessagingRepository
    {
        private readonly ITenantDbContextFactory _factory;
        private readonly MasterCrmDbContext _master;

        public MessagingRepository(ITenantDbContextFactory factory, MasterCrmDbContext master)
        {
            _factory = factory;
            _master = master;
        }

        // ---------------- Shared membership & notification helpers ----------------

        public static async Task<int> EnsureBranchTeamConversationAsync(TenantCrmDbContext db, int branchId, CancellationToken ct = default)
        {
            var existingId = await db.Conversations.AsNoTracking()
                .Where(c => c.KindId == ConversationKindCodes.BranchTeamId && c.BranchId == branchId)
                .Select(c => c.ConversationId)
                .FirstOrDefaultAsync(ct);
            if (existingId > 0) return existingId;

            var conv = new Conversation
            {
                KindId = ConversationKindCodes.BranchTeamId,
                BranchId = branchId,
                CreatedAt = StoreClock.Now
            };
            db.Conversations.Add(conv);
            try
            {
                await db.SaveChangesAsync(ct);
                return conv.ConversationId;
            }
            catch (DbUpdateException)
            {
                db.Entry(conv).State = EntityState.Detached;
                return await db.Conversations.AsNoTracking()
                    .Where(c => c.KindId == ConversationKindCodes.BranchTeamId && c.BranchId == branchId)
                    .Select(c => c.ConversationId)
                    .FirstAsync(ct);
            }
        }

        public static async Task SyncUserBranchTeamAsync(TenantCrmDbContext db, string userId, int branchId, bool isActive, CancellationToken ct = default)
        {
            var branchMemberships = await db.ConversationMembers
                .Where(m => m.UserId == userId && m.Conversation!.KindId == ConversationKindCodes.BranchTeamId)
                .Include(m => m.Conversation)
                .ToListAsync(ct);

            if (!isActive)
            {
                if (branchMemberships.Count > 0)
                {
                    db.ConversationMembers.RemoveRange(branchMemberships);
                    await db.SaveChangesAsync(ct);
                }
                return;
            }

            var targetConvId = await EnsureBranchTeamConversationAsync(db, branchId, ct);
            var changed = false;
            foreach (var m in branchMemberships)
            {
                if (m.ConversationId != targetConvId)
                {
                    db.ConversationMembers.Remove(m);
                    changed = true;
                }
            }
            if (!branchMemberships.Any(m => m.ConversationId == targetConvId))
            {
                db.ConversationMembers.Add(new ConversationMember
                {
                    ConversationId = targetConvId,
                    UserId = userId,
                    JoinedAt = StoreClock.Now
                });
                changed = true;
            }
            if (changed) await db.SaveChangesAsync(ct);
        }

        public static async Task NotifyBackInStockAsync(
            TenantCrmDbContext db, int productId, int branchId, int waitingCount, CancellationToken ct = default)
        {
            if (waitingCount <= 0) return;
            var productName = await db.Products.AsNoTracking()
                .Where(p => p.ProductId == productId)
                .Select(p => p.ProductName)
                .FirstOrDefaultAsync(ct);
            if (string.IsNullOrWhiteSpace(productName)) return;

            var today = StoreClock.Today;
            var now = StoreClock.Now;
            var recipients = await db.Users.AsNoTracking()
                .Where(u => u.IsActive && u.BranchId == branchId && (u.Role == AppRoles.Manager || u.Role == AppRoles.Staff))
                .Select(u => u.UserId)
                .ToListAsync(ct);
            if (recipients.Count == 0) return;

            var already = await db.Notifications.AsNoTracking()
                .Where(n => n.KindId == NotificationKindCodes.BackInStockId
                            && n.ItemId == productId
                            && n.NoticeDay == today
                            && recipients.Contains(n.UserId))
                .Select(n => n.UserId)
                .ToListAsync(ct);
            var skip = already.ToHashSet(StringComparer.OrdinalIgnoreCase);

            var title = TrimTitle($"{productName} is back in stock ({waitingCount} waiting)");
            var added = false;
            foreach (var uid in recipients)
            {
                if (skip.Contains(uid)) continue;
                db.Notifications.Add(new Notification
                {
                    UserId = uid,
                    KindId = NotificationKindCodes.BackInStockId,
                    Title = title,
                    ItemId = productId,
                    CreatedAt = now,
                    NoticeDay = today
                });
                added = true;
            }
            if (added)
            {
                try { await db.SaveChangesAsync(ct); }
                catch (DbUpdateException) { /* concurrent duplicate daily notice ignored */ }
            }
        }

        public static async Task NotifyAssignedRetentionActionAsync(
            TenantCrmDbContext db, int actionId, int customerId, string customerName, string assignedToUserId, Actor actor, CancellationToken ct = default)
        {
            if (string.Equals(assignedToUserId, actor.UserId, StringComparison.OrdinalIgnoreCase)) return;
            if (!await db.Users.AsNoTracking().AnyAsync(u => u.UserId == assignedToUserId && u.IsActive, ct)) return;

            db.Notifications.Add(new Notification
            {
                UserId = assignedToUserId,
                KindId = NotificationKindCodes.AssignedToYouId,
                Title = TrimTitle($"{actor.Name} assigned a retention action for {customerName}"),
                ActionId = actionId,
                CustomerId = customerId,
                CreatedAt = StoreClock.Now
            });
            await db.SaveChangesAsync(ct);
        }

        // ---------------- Endpoints ----------------

        public async Task<List<StaffPerson>> ListStaffAsync(int companyId, string currentUserId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await db.Users.AsNoTracking()
                .Where(u => u.IsActive && u.UserId != currentUserId
                            && (u.Role == AppRoles.Staff || u.Role == AppRoles.Manager || u.Role == AppRoles.AdminClient))
                .OrderBy(u => u.FullName)
                .Select(u => new StaffPerson(
                    u.UserId,
                    u.FullName,
                    u.Role,
                    u.Branch != null ? u.Branch.BranchName : ""))
                .ToListAsync(ct);
        }

        public async Task<List<ConversationView>> ListConversationsAsync(int companyId, Actor actor, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var me = actor.UserId;

            var convs = await db.ConversationMembers.AsNoTracking()
                .Where(m => m.UserId == me)
                .Select(m => new
                {
                    m.ConversationId,
                    m.Conversation!.KindId,
                    KindName = m.Conversation.Kind!.Name,
                    m.Conversation.BranchId,
                    BranchName = m.Conversation.Branch != null ? m.Conversation.Branch.BranchName : null,
                    m.Conversation.CreatedAt,
                    m.LastReadMessageId,
                    Other = m.Conversation.Members
                        .Where(om => om.UserId != me)
                        .Select(om => new { om.UserId, om.User!.FullName })
                        .FirstOrDefault(),
                    Last = m.Conversation.Messages
                        .OrderByDescending(msg => msg.MessageId)
                        .Select(msg => new { msg.Body, msg.SentAt })
                        .FirstOrDefault(),
                    Unread = m.Conversation.Messages.Count(msg =>
                        msg.SenderUserId != me && (m.LastReadMessageId == null || msg.MessageId > m.LastReadMessageId.Value))
                })
                .ToListAsync(ct);

            return convs
                .OrderByDescending(c => c.Last != null ? c.Last.SentAt : c.CreatedAt)
                .ThenByDescending(c => c.ConversationId)
                .Select(c => new ConversationView(
                    c.ConversationId,
                    c.KindName,
                    c.KindId == ConversationKindCodes.BranchTeamId
                        ? (c.BranchName ?? $"Branch {c.BranchId}")
                        : (c.Other?.FullName ?? "Direct message"),
                    c.BranchId,
                    c.KindId == ConversationKindCodes.DirectId ? c.Other?.UserId : null,
                    c.Last?.Body,
                    c.Last?.SentAt,
                    c.Unread))
                .ToList();
        }

        public async Task<RepoResult<ConversationView>> GetOrCreateDirectAsync(
            int companyId, Actor actor, string otherUserId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var me = actor.UserId;
            if (string.Equals(me, otherUserId, StringComparison.OrdinalIgnoreCase))
                return RepoResult<ConversationView>.Fail(RepoErrors.Field("userId", "Pick someone else to message."));

            var other = await db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == otherUserId && u.IsActive
                    && (u.Role == AppRoles.Staff || u.Role == AppRoles.Manager || u.Role == AppRoles.AdminClient), ct);
            if (other == null)
                return RepoResult<ConversationView>.Fail(RepoErrors.Field("userId", "The selected staff member was not found.", 404));

            var existingId = await db.Conversations.AsNoTracking()
                .Where(c => c.KindId == ConversationKindCodes.DirectId
                            && c.Members.Any(m => m.UserId == me)
                            && c.Members.Any(m => m.UserId == other.UserId)
                            && c.Members.Count() == 2)
                .Select(c => c.ConversationId)
                .FirstOrDefaultAsync(ct);

            if (existingId == 0)
            {
                var now = StoreClock.Now;
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                var conv = new Conversation
                {
                    KindId = ConversationKindCodes.DirectId,
                    BranchId = null,
                    CreatedAt = now
                };
                db.Conversations.Add(conv);
                await db.SaveChangesAsync(ct);

                db.ConversationMembers.Add(new ConversationMember { ConversationId = conv.ConversationId, UserId = me, JoinedAt = now });
                db.ConversationMembers.Add(new ConversationMember { ConversationId = conv.ConversationId, UserId = other.UserId, JoinedAt = now });
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                existingId = conv.ConversationId;
            }

            var view = await BuildConversationViewAsync(db, existingId, me, ct);
            return RepoResult<ConversationView>.Ok(view!);
        }

        public async Task<RepoResult<Paged<StaffMessageView>>> ListMessagesAsync(
            int companyId, Actor actor, int conversationId, int? after, int? before, int size, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var isMember = await db.ConversationMembers.AsNoTracking()
                .AnyAsync(m => m.ConversationId == conversationId && m.UserId == actor.UserId, ct);
            if (!isMember)
            {
                var exists = await db.Conversations.AsNoTracking().AnyAsync(c => c.ConversationId == conversationId, ct);
                return RepoResult<Paged<StaffMessageView>>.Fail(
                    exists ? RepoErrors.Forbidden("You are not a member of this conversation.")
                           : RepoErrors.NotFound("The conversation"));
            }

            var take = Math.Clamp(size <= 0 ? 50 : size, 1, 100);
            var baseQuery = db.StaffMessages.AsNoTracking().Where(m => m.ConversationId == conversationId);
            var total = await baseQuery.CountAsync(ct);

            IQueryable<StaffMessage> pageQuery;
            bool reverse;
            if (after != null)
            {
                pageQuery = baseQuery.Where(m => m.MessageId > after.Value).OrderBy(m => m.MessageId).Take(take);
                reverse = false;
            }
            else if (before != null)
            {
                pageQuery = baseQuery.Where(m => m.MessageId < before.Value).OrderByDescending(m => m.MessageId).Take(take);
                reverse = true;
            }
            else
            {
                pageQuery = baseQuery.OrderByDescending(m => m.MessageId).Take(take);
                reverse = true;
            }

            var raw = await pageQuery
                .Select(m => new
                {
                    m.MessageId,
                    m.SenderUserId,
                    SenderName = m.Sender != null ? m.Sender.FullName : "",
                    m.Body,
                    m.SentAt,
                    m.CustomerId,
                    CustomerName = m.Customer != null ? m.Customer.CustomerName : null,
                    m.ComplaintId,
                    ComplaintSubject = m.Complaint != null ? (m.Complaint.ComplaintType != null ? m.Complaint.ComplaintType.Name : m.Complaint.Details) : null,
                    m.InquiryId,
                    InquirySubject = m.Inquiry != null ? m.Inquiry.Subject : null,
                    m.ItemId,
                    ItemName = m.Item != null ? m.Item.ProductName : null
                })
                .ToListAsync(ct);

            if (reverse) raw.Reverse();

            var items = raw.Select(m => new StaffMessageView(
                m.MessageId,
                m.SenderUserId,
                m.SenderName,
                m.Body,
                m.SentAt,
                BuildMessageLink(m.CustomerId, m.CustomerName, m.ComplaintId, m.ComplaintSubject, m.InquiryId, m.InquirySubject, m.ItemId, m.ItemName)))
                .ToList();

            return RepoResult<Paged<StaffMessageView>>.Ok(new Paged<StaffMessageView>(items, total));
        }

        public async Task<RepoResult<StaffMessageView>> SendMessageAsync(
            int companyId, Actor actor, int conversationId, string body, MessageLinkInput? link, string[]? mentions, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var conv = await db.Conversations
                .Include(c => c.Branch)
                .Include(c => c.Members)
                .FirstOrDefaultAsync(c => c.ConversationId == conversationId, ct);
            if (conv == null)
                return RepoResult<StaffMessageView>.Fail(RepoErrors.NotFound("The conversation"));

            var senderMember = conv.Members.FirstOrDefault(m => m.UserId == actor.UserId);
            if (senderMember == null)
                return RepoResult<StaffMessageView>.Fail(RepoErrors.Forbidden("You are not a member of this conversation."));

            int? customerId = null, complaintId = null, inquiryId = null, itemId = null;
            string? linkLabel = null;
            if (link != null)
            {
                var kind = Clean(link.Kind);
                switch (kind)
                {
                    case MessageLinkKinds.Customer:
                        linkLabel = await db.Customers.AsNoTracking().Where(c => c.CustomerId == link.Id).Select(c => c.CustomerName).FirstOrDefaultAsync(ct);
                        if (linkLabel == null) return RepoResult<StaffMessageView>.Fail(RepoErrors.Field("link", "The linked customer was not found."));
                        customerId = link.Id;
                        break;
                    case MessageLinkKinds.Complaint:
                        linkLabel = await db.Complaints.AsNoTracking().Where(c => c.ComplaintId == link.Id)
                            .Select(c => c.ComplaintType != null ? c.ComplaintType.Name : c.Details).FirstOrDefaultAsync(ct);
                        if (linkLabel == null) return RepoResult<StaffMessageView>.Fail(RepoErrors.Field("link", "The linked complaint was not found."));
                        complaintId = link.Id;
                        break;
                    case MessageLinkKinds.Inquiry:
                        linkLabel = await db.Inquiries.AsNoTracking().Where(i => i.InquiryId == link.Id).Select(i => i.Subject).FirstOrDefaultAsync(ct);
                        if (linkLabel == null) return RepoResult<StaffMessageView>.Fail(RepoErrors.Field("link", "The linked inquiry was not found."));
                        inquiryId = link.Id;
                        break;
                    case MessageLinkKinds.Item:
                        linkLabel = await db.Products.AsNoTracking().Where(p => p.ProductId == link.Id).Select(p => p.ProductName).FirstOrDefaultAsync(ct);
                        if (linkLabel == null) return RepoResult<StaffMessageView>.Fail(RepoErrors.Field("link", "The linked item was not found."));
                        itemId = link.Id;
                        break;
                    default:
                        return RepoResult<StaffMessageView>.Fail(RepoErrors.Field("link", "Link kind must be Customer, Complaint, Inquiry, or Item."));
                }
            }

            var memberIds = conv.Members.Select(m => m.UserId).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var validMentions = (mentions ?? Array.Empty<string>())
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Select(u => u.Trim())
                .Where(u => memberIds.Contains(u) && !string.Equals(u, actor.UserId, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var now = StoreClock.Now;
            var convTitle = conv.KindId == ConversationKindCodes.BranchTeamId
                ? (conv.Branch?.BranchName ?? "Branch team")
                : "direct message";

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var msg = new StaffMessage
            {
                ConversationId = conv.ConversationId,
                SenderUserId = actor.UserId,
                Body = body,
                CustomerId = customerId,
                ComplaintId = complaintId,
                InquiryId = inquiryId,
                ItemId = itemId,
                SentAt = now
            };
            db.StaffMessages.Add(msg);
            await db.SaveChangesAsync(ct);

            // Advance sender's read marker so own messages are never unread
            if (senderMember.LastReadMessageId == null || msg.MessageId > senderMember.LastReadMessageId.Value)
                senderMember.LastReadMessageId = msg.MessageId;

            foreach (var uid in validMentions)
            {
                db.MessageMentions.Add(new MessageMention { MessageId = msg.MessageId, UserId = uid });
                db.Notifications.Add(new Notification
                {
                    UserId = uid,
                    KindId = NotificationKindCodes.MentionId,
                    Title = TrimTitle($"{actor.Name} mentioned you in {convTitle}"),
                    MessageId = msg.MessageId,
                    CustomerId = customerId,
                    ComplaintId = complaintId,
                    InquiryId = inquiryId,
                    ItemId = itemId,
                    CreatedAt = now
                });
            }

            if (conv.KindId == ConversationKindCodes.DirectId)
            {
                var otherMember = conv.Members.FirstOrDefault(m => !string.Equals(m.UserId, actor.UserId, StringComparison.OrdinalIgnoreCase));
                if (otherMember != null)
                {
                    db.Notifications.Add(new Notification
                    {
                        UserId = otherMember.UserId,
                        KindId = NotificationKindCodes.DirectMessageId,
                        Title = TrimTitle($"{actor.Name} sent you a message"),
                        MessageId = msg.MessageId,
                        CustomerId = customerId,
                        ComplaintId = complaintId,
                        InquiryId = inquiryId,
                        ItemId = itemId,
                        CreatedAt = now
                    });
                }
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var recordLink = link != null && linkLabel != null
                ? new RecordLink(link.Kind!.Trim(), link.Id, linkLabel)
                : null;
            return RepoResult<StaffMessageView>.Ok(new StaffMessageView(
                msg.MessageId, msg.SenderUserId, actor.Name, msg.Body, msg.SentAt, recordLink));
        }

        public async Task<RepoError?> MarkConversationReadAsync(
            int companyId, Actor actor, int conversationId, int messageId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var member = await db.ConversationMembers
                .FirstOrDefaultAsync(m => m.ConversationId == conversationId && m.UserId == actor.UserId, ct);
            if (member == null)
            {
                var exists = await db.Conversations.AsNoTracking().AnyAsync(c => c.ConversationId == conversationId, ct);
                return exists
                    ? RepoErrors.Forbidden("You are not a member of this conversation.")
                    : RepoErrors.NotFound("The conversation");
            }

            if (messageId > 0 && (member.LastReadMessageId == null || messageId > member.LastReadMessageId.Value))
            {
                member.LastReadMessageId = messageId;
                await db.SaveChangesAsync(ct);
            }
            return null;
        }

        public async Task<NotificationPage> ListNotificationsAsync(
            int companyId, Actor actor, int? after, int size, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var me = actor.UserId;
            var take = Math.Clamp(size <= 0 ? 30 : size, 1, 100);

            // Cheap poll path (prompts\05 §4): when ?after= is passed and nothing newer exists, run ONE indexed query.
            if (after != null)
            {
                var poll = await db.Users.AsNoTracking()
                    .Where(u => u.UserId == me)
                    .Select(u => new
                    {
                        Unread = db.Notifications.Count(n => n.UserId == me && n.ReadAt == null),
                        HasNew = db.Notifications.Any(n => n.UserId == me && n.NotificationId > after.Value)
                    })
                    .FirstOrDefaultAsync(ct);

                if (poll == null || !poll.HasNew)
                    return new NotificationPage(new List<NotificationView>(), 0, poll?.Unread ?? 0);
            }

            var baseQuery = db.Notifications.AsNoTracking().Where(n => n.UserId == me);
            var unread = await baseQuery.CountAsync(n => n.ReadAt == null, ct);
            var filtered = after != null ? baseQuery.Where(n => n.NotificationId > after.Value) : baseQuery;
            var total = await filtered.CountAsync(ct);

            var rows = await filtered
                .OrderByDescending(n => n.NotificationId)
                .Take(take)
                .Select(n => new
                {
                    n.NotificationId,
                    Kind = n.Kind!.Name,
                    n.Title,
                    n.CreatedAt,
                    Read = n.ReadAt != null,
                    n.MessageId,
                    n.ActionId,
                    ActionCustomer = n.Action != null && n.Action.Customer != null ? n.Action.Customer.CustomerName : null,
                    n.ComplaintId,
                    ComplaintSubject = n.Complaint != null ? (n.Complaint.ComplaintType != null ? n.Complaint.ComplaintType.Name : n.Complaint.Details) : null,
                    n.InquiryId,
                    InquirySubject = n.Inquiry != null ? n.Inquiry.Subject : null,
                    n.ItemId,
                    ItemName = n.Item != null ? n.Item.ProductName : null,
                    n.CustomerId,
                    CustomerName = n.Customer != null ? n.Customer.CustomerName : null
                })
                .ToListAsync(ct);

            var items = rows.Select(n => new NotificationView(
                n.NotificationId,
                n.Kind,
                n.Title,
                n.CreatedAt,
                n.Read,
                BuildNotificationLink(
                    n.Kind, n.MessageId, n.ActionId, n.ActionCustomer,
                    n.ComplaintId, n.ComplaintSubject, n.InquiryId, n.InquirySubject,
                    n.ItemId, n.ItemName, n.CustomerId, n.CustomerName)))
                .ToList();

            return new NotificationPage(items, total, unread);
        }

        public async Task MarkNotificationsReadAsync(
            int companyId, Actor actor, int[]? ids, bool all, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var now = StoreClock.Now;
            var me = actor.UserId;

            if (all)
            {
                await db.Notifications
                    .Where(n => n.UserId == me && n.ReadAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now), ct);
                return;
            }

            if (ids == null || ids.Length == 0) return;
            var cleanIds = ids.Where(id => id > 0).Distinct().ToArray();
            if (cleanIds.Length == 0) return;

            await db.Notifications
                .Where(n => n.UserId == me && n.ReadAt == null && cleanIds.Contains(n.NotificationId))
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now), ct);
        }

        // ---------------- 15-minute background due notices ----------------

        public async Task<int> GenerateDueNoticesForAllActiveTenantsAsync(CancellationToken ct = default)
        {
            var today = StoreClock.Today;
            var activeCompanyIds = await _master.Companies.AsNoTracking()
                .Where(c => c.Status == CompanyStatus.Active && c.SubscriptionEnd >= today)
                .Select(c => c.CompanyId)
                .ToListAsync(ct);

            var totalInserted = 0;
            foreach (var companyId in activeCompanyIds)
            {
                ct.ThrowIfCancellationRequested();
                totalInserted += await GenerateDueNoticesForTenantAsync(companyId, ct);
            }
            return totalInserted;
        }

        private async Task<int> GenerateDueNoticesForTenantAsync(int companyId, CancellationToken ct)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var settings = await GetSettingsAsync(db);
            var today = StoreClock.Today;
            var now = StoreClock.Now;
            var slaDays = Math.Max(1, settings.ComplaintTimeLimitDays);

            var branchUsers = await db.Users.AsNoTracking()
                .Where(u => u.IsActive && (u.Role == AppRoles.Manager || u.Role == AppRoles.Staff))
                .Select(u => new { u.UserId, u.BranchId })
                .ToListAsync(ct);
            var usersByBranch = branchUsers
                .GroupBy(u => u.BranchId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.UserId).ToList());
            var activeUserIds = branchUsers.Select(u => u.UserId).ToHashSet(StringComparer.OrdinalIgnoreCase);

            var existingToday = await db.Notifications.AsNoTracking()
                .Where(n => n.NoticeDay == today && (n.ComplaintId != null || n.ActionId != null))
                .Select(n => new { n.UserId, n.KindId, n.ComplaintId, n.ActionId })
                .ToListAsync(ct);
            var seenComplaint = existingToday
                .Where(x => x.ComplaintId != null)
                .Select(x => (x.UserId, x.KindId, x.ComplaintId!.Value))
                .ToHashSet();
            var seenAction = existingToday
                .Where(x => x.ActionId != null)
                .Select(x => (x.UserId, x.KindId, x.ActionId!.Value))
                .ToHashSet();

            var inserted = 0;

            // 1. Open/In Progress complaints near limit (1 day left) or past limit (>= slaDays)
            var nearCutoff = today.AddDays(-(slaDays - 1));
            var openComplaints = await db.Complaints.AsNoTracking()
                .Where(c => c.Status != ComplaintStatus.Resolved && c.CreatedAt.Date <= nearCutoff)
                .Select(c => new
                {
                    c.ComplaintId,
                    c.BranchId,
                    c.CustomerId,
                    CustomerName = c.Customer != null ? c.Customer.CustomerName : "",
                    Subject = c.ComplaintType != null ? c.ComplaintType.Name : c.Details,
                    CreatedDate = c.CreatedAt.Date
                })
                .ToListAsync(ct);

            foreach (var c in openComplaints)
            {
                var ageDays = (int)(today - c.CreatedDate).TotalDays;
                byte? kindId = ageDays >= slaDays
                    ? NotificationKindCodes.ComplaintPastLimitId
                    : (ageDays == slaDays - 1 ? NotificationKindCodes.ComplaintNearLimitId : null);
                if (kindId == null) continue;
                if (!usersByBranch.TryGetValue(c.BranchId, out var recipients)) continue;

                var title = kindId == NotificationKindCodes.ComplaintPastLimitId
                    ? TrimTitle($"Complaint past limit: {c.CustomerName} — {c.Subject}")
                    : TrimTitle($"Complaint near limit (1 day left): {c.CustomerName} — {c.Subject}");

                foreach (var uid in recipients)
                {
                    if (!seenComplaint.Add((uid, kindId.Value, c.ComplaintId))) continue;
                    db.Notifications.Add(new Notification
                    {
                        UserId = uid,
                        KindId = kindId.Value,
                        Title = title,
                        ComplaintId = c.ComplaintId,
                        CustomerId = c.CustomerId,
                        CreatedAt = now,
                        NoticeDay = today
                    });
                    inserted++;
                }
            }

            // 2. Pending retention actions due today or overdue
            var dueActions = await db.RetentionActions.AsNoTracking()
                .Where(a => a.Status == RetentionStatus.Pending && a.DueDate <= today)
                .Select(a => new
                {
                    a.ActionId,
                    a.CustomerId,
                    CustomerName = a.Customer != null ? a.Customer.CustomerName : "",
                    ActionType = a.ActionType != null ? a.ActionType.Name : "Retention action",
                    a.AssignedToUserId,
                    a.DueDate
                })
                .ToListAsync(ct);

            foreach (var a in dueActions)
            {
                if (!activeUserIds.Contains(a.AssignedToUserId)) continue;
                if (!seenAction.Add((a.AssignedToUserId, NotificationKindCodes.RetentionActionDueId, a.ActionId))) continue;

                var prefix = a.DueDate < today ? "Overdue retention action" : "Retention action due today";
                db.Notifications.Add(new Notification
                {
                    UserId = a.AssignedToUserId,
                    KindId = NotificationKindCodes.RetentionActionDueId,
                    Title = TrimTitle($"{prefix}: {a.CustomerName} ({a.ActionType})"),
                    ActionId = a.ActionId,
                    CustomerId = a.CustomerId,
                    CreatedAt = now,
                    NoticeDay = today
                });
                inserted++;
            }

            if (inserted > 0)
            {
                try { await db.SaveChangesAsync(ct); }
                catch (DbUpdateException) { /* duplicate daily notice race ignored */ }
            }
            return inserted;
        }

        // ---------------- Helpers ----------------

        private static async Task<ConversationView?> BuildConversationViewAsync(
            TenantCrmDbContext db, int conversationId, string me, CancellationToken ct)
        {
            var c = await db.ConversationMembers.AsNoTracking()
                .Where(m => m.ConversationId == conversationId && m.UserId == me)
                .Select(m => new
                {
                    m.ConversationId,
                    m.Conversation!.KindId,
                    KindName = m.Conversation.Kind!.Name,
                    m.Conversation.BranchId,
                    BranchName = m.Conversation.Branch != null ? m.Conversation.Branch.BranchName : null,
                    m.LastReadMessageId,
                    Other = m.Conversation.Members
                        .Where(om => om.UserId != me)
                        .Select(om => new { om.UserId, om.User!.FullName })
                        .FirstOrDefault(),
                    Last = m.Conversation.Messages
                        .OrderByDescending(msg => msg.MessageId)
                        .Select(msg => new { msg.Body, msg.SentAt })
                        .FirstOrDefault(),
                    Unread = m.Conversation.Messages.Count(msg =>
                        msg.SenderUserId != me && (m.LastReadMessageId == null || msg.MessageId > m.LastReadMessageId.Value))
                })
                .FirstOrDefaultAsync(ct);

            if (c == null) return null;
            return new ConversationView(
                c.ConversationId,
                c.KindName,
                c.KindId == ConversationKindCodes.BranchTeamId
                    ? (c.BranchName ?? $"Branch {c.BranchId}")
                    : (c.Other?.FullName ?? "Direct message"),
                c.BranchId,
                c.KindId == ConversationKindCodes.DirectId ? c.Other?.UserId : null,
                c.Last?.Body,
                c.Last?.SentAt,
                c.Unread);
        }

        private static RecordLink? BuildMessageLink(
            int? customerId, string? customerName,
            int? complaintId, string? complaintSubject,
            int? inquiryId, string? inquirySubject,
            int? itemId, string? itemName)
        {
            if (customerId != null) return new RecordLink(MessageLinkKinds.Customer, customerId.Value, customerName ?? $"Customer #{customerId}");
            if (complaintId != null) return new RecordLink(MessageLinkKinds.Complaint, complaintId.Value, complaintSubject ?? $"Complaint #{complaintId}");
            if (inquiryId != null) return new RecordLink(MessageLinkKinds.Inquiry, inquiryId.Value, inquirySubject ?? $"Inquiry #{inquiryId}");
            if (itemId != null) return new RecordLink(MessageLinkKinds.Item, itemId.Value, itemName ?? $"Item #{itemId}");
            return null;
        }

        private static RecordLink? BuildNotificationLink(
            string kind, int? messageId,
            int? actionId, string? actionCustomer,
            int? complaintId, string? complaintSubject,
            int? inquiryId, string? inquirySubject,
            int? itemId, string? itemName,
            int? customerId, string? customerName)
        {
            if ((kind == NotificationKindCodes.Mention || kind == NotificationKindCodes.DirectMessage) && messageId != null)
                return new RecordLink(MessageLinkKinds.Message, messageId.Value, kind);
            if (actionId != null) return new RecordLink(MessageLinkKinds.Action, actionId.Value, actionCustomer ?? $"Action #{actionId}");
            if (complaintId != null) return new RecordLink(MessageLinkKinds.Complaint, complaintId.Value, complaintSubject ?? $"Complaint #{complaintId}");
            if (inquiryId != null) return new RecordLink(MessageLinkKinds.Inquiry, inquiryId.Value, inquirySubject ?? $"Inquiry #{inquiryId}");
            if (itemId != null) return new RecordLink(MessageLinkKinds.Item, itemId.Value, itemName ?? $"Item #{itemId}");
            if (customerId != null) return new RecordLink(MessageLinkKinds.Customer, customerId.Value, customerName ?? $"Customer #{customerId}");
            if (messageId != null) return new RecordLink(MessageLinkKinds.Message, messageId.Value, kind);
            return null;
        }

        private static string TrimTitle(string value)
        {
            var t = value.Trim();
            return t.Length <= 200 ? t : t[..197] + "...";
        }
    }
}
