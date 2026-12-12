using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class ConversationKindConfiguration : IEntityTypeConfiguration<ConversationKind>
    {
        public void Configure(EntityTypeBuilder<ConversationKind> e)
        {
            e.ToTable("ConversationKinds");
            e.HasKey(x => x.KindId);
            e.Property(x => x.KindId).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UQ_ConversationKinds_Name");
            e.HasData(
                new ConversationKind { KindId = ConversationKindCodes.BranchTeamId, Name = ConversationKindCodes.BranchTeam },
                new ConversationKind { KindId = ConversationKindCodes.DirectId, Name = ConversationKindCodes.Direct });
        }
    }

    public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
    {
        public void Configure(EntityTypeBuilder<Conversation> e)
        {
            e.ToTable("Conversations", t =>
                t.HasCheckConstraint(
                    "CK_Conversations_KindBranch",
                    "([KindId]=(1) AND [BranchId] IS NOT NULL OR [KindId]=(2) AND [BranchId] IS NULL)"));
            e.HasKey(x => x.ConversationId);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.HasOne(x => x.Kind).WithMany().HasForeignKey(x => x.KindId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.BranchId)
                .IsUnique()
                .HasFilter("[KindId] = 1 AND [BranchId] IS NOT NULL")
                .HasDatabaseName("UX_Conversations_BranchTeam");
        }
    }

    public sealed class ConversationMemberConfiguration : IEntityTypeConfiguration<ConversationMember>
    {
        public void Configure(EntityTypeBuilder<ConversationMember> e)
        {
            e.ToTable("ConversationMembers");
            e.HasKey(x => new { x.ConversationId, x.UserId });
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.JoinedAt).HasColumnType("datetime2").HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.HasOne(x => x.Conversation).WithMany(c => c.Members).HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.UserId).HasDatabaseName("IX_ConversationMembers_UserId");
        }
    }

    public sealed class StaffMessageConfiguration : IEntityTypeConfiguration<StaffMessage>
    {
        public void Configure(EntityTypeBuilder<StaffMessage> e)
        {
            e.ToTable("StaffMessages", t =>
            {
                t.HasCheckConstraint("CK_StaffMessages_BodyNotBlank", "LEN(LTRIM(RTRIM([Body]))) > 0");
                t.HasCheckConstraint(
                    "CK_StaffMessages_AtMostOneLink",
                    "(CASE WHEN [CustomerId] IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN [ComplaintId] IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN [InquiryId] IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN [ItemId] IS NOT NULL THEN 1 ELSE 0 END) <= 1");
            });
            e.HasKey(x => x.MessageId);
            e.Property(x => x.SenderUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Body).HasMaxLength(2000).IsRequired();
            e.Property(x => x.SentAt).HasColumnType("datetime2").HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.HasOne(x => x.Conversation).WithMany(c => c.Messages).HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Complaint).WithMany().HasForeignKey(x => x.ComplaintId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Inquiry).WithMany().HasForeignKey(x => x.InquiryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ConversationId, x.MessageId }).HasDatabaseName("IX_StaffMessages_ConversationId_MessageId");
        }
    }

    public sealed class MessageMentionConfiguration : IEntityTypeConfiguration<MessageMention>
    {
        public void Configure(EntityTypeBuilder<MessageMention> e)
        {
            e.ToTable("MessageMentions");
            e.HasKey(x => new { x.MessageId, x.UserId });
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.HasOne(x => x.Message).WithMany(m => m.Mentions).HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public sealed class NotificationKindConfiguration : IEntityTypeConfiguration<NotificationKind>
    {
        public void Configure(EntityTypeBuilder<NotificationKind> e)
        {
            e.ToTable("NotificationKinds");
            e.HasKey(x => x.KindId);
            e.Property(x => x.KindId).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(40).IsRequired();
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UQ_NotificationKinds_Name");
            e.HasData(
                new NotificationKind { KindId = NotificationKindCodes.MentionId, Name = NotificationKindCodes.Mention },
                new NotificationKind { KindId = NotificationKindCodes.DirectMessageId, Name = NotificationKindCodes.DirectMessage },
                new NotificationKind { KindId = NotificationKindCodes.BackInStockId, Name = NotificationKindCodes.BackInStock },
                new NotificationKind { KindId = NotificationKindCodes.ComplaintNearLimitId, Name = NotificationKindCodes.ComplaintNearLimit },
                new NotificationKind { KindId = NotificationKindCodes.ComplaintPastLimitId, Name = NotificationKindCodes.ComplaintPastLimit },
                new NotificationKind { KindId = NotificationKindCodes.RetentionActionDueId, Name = NotificationKindCodes.RetentionActionDue },
                new NotificationKind { KindId = NotificationKindCodes.AssignedToYouId, Name = NotificationKindCodes.AssignedToYou });
        }
    }

    public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> e)
        {
            e.ToTable("Notifications", t =>
                t.HasCheckConstraint("CK_Notifications_TitleNotBlank", "LEN(LTRIM(RTRIM([Title]))) > 0"));
            e.HasKey(x => x.NotificationId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.Property(x => x.ReadAt).HasColumnType("datetime2");
            e.Property(x => x.NoticeDay).HasColumnType("date");

            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Kind).WithMany().HasForeignKey(x => x.KindId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Message).WithMany().HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Complaint).WithMany().HasForeignKey(x => x.ComplaintId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Inquiry).WithMany().HasForeignKey(x => x.InquiryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Action).WithMany().HasForeignKey(x => x.ActionId).OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => new { x.UserId, x.NotificationId })
                .IsDescending(false, true)
                .HasDatabaseName("IX_Notifications_UserId_NotificationId");
            e.HasIndex(x => x.UserId)
                .HasFilter("[ReadAt] IS NULL")
                .HasDatabaseName("IX_Notifications_UserId_Unread");
            e.HasIndex(x => new { x.UserId, x.KindId, x.ComplaintId, x.NoticeDay })
                .IsUnique()
                .HasFilter("[ComplaintId] IS NOT NULL AND [NoticeDay] IS NOT NULL")
                .HasDatabaseName("UX_Notifications_Daily_Complaint");
            e.HasIndex(x => new { x.UserId, x.KindId, x.ActionId, x.NoticeDay })
                .IsUnique()
                .HasFilter("[ActionId] IS NOT NULL AND [NoticeDay] IS NOT NULL")
                .HasDatabaseName("UX_Notifications_Daily_Action");
            e.HasIndex(x => new { x.UserId, x.KindId, x.ItemId, x.NoticeDay })
                .IsUnique()
                .HasFilter("[ItemId] IS NOT NULL AND [NoticeDay] IS NOT NULL")
                .HasDatabaseName("UX_Notifications_Daily_Item");
        }
    }
}
