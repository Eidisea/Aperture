using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    /// <summary>Applies all 12 tenant code-keyed lookup tables (D3) with their seeded reference rows.</summary>
    public static class TenantLookupsConfiguration
    {
        public static void Apply(ModelBuilder builder)
        {
            Configure<PaymentMethodLookup>(builder, "PaymentMethods", 15, new[]
            {
                (PaymentMethods.Cash, "Cash"),
                (PaymentMethods.Card, "Card"),
                (PaymentMethods.EWallet, "E-Wallet"),
                (PaymentMethods.BankTransfer, "Bank Transfer")
            });

            Configure<InquiryChannelLookup>(builder, "InquiryChannels", 10, new[]
            {
                (InquiryChannels.WalkIn, "Walk-in"),
                (InquiryChannels.Phone, "Phone"),
                (InquiryChannels.Chat, "Chat"),
                (InquiryChannels.Email, "Email")
            });

            Configure<InquiryStatusLookup>(builder, "InquiryStatuses", 17, new[]
            {
                (InquiryStatus.Open, "Open"),
                (InquiryStatus.WaitingForStock, "Waiting for Stock"),
                (InquiryStatus.Converted, "Converted"),
                (InquiryStatus.Closed, "Closed")
            });

            Configure<WaitlistStatusLookup>(builder, "WaitlistStatuses", 14, new[]
            {
                (WaitlistStatus.Waiting, "Waiting"),
                (WaitlistStatus.Contacted, "Contacted"),
                (WaitlistStatus.Sold, "Sold"),
                (WaitlistStatus.NotInterested, "Not interested")
            });

            Configure<ComplaintPriorityLookup>(builder, "ComplaintPriorities", 6, new[]
            {
                (ComplaintPriority.Low, "Low"),
                (ComplaintPriority.Medium, "Medium"),
                (ComplaintPriority.High, "High")
            });

            Configure<ComplaintStatusLookup>(builder, "ComplaintStatuses", 12, new[]
            {
                (ComplaintStatus.Open, "Open"),
                (ComplaintStatus.InProgress, "In Progress"),
                (ComplaintStatus.Resolved, "Resolved")
            });

            Configure<RetentionStatusLookup>(builder, "RetentionStatuses", 20, new[]
            {
                (RetentionStatus.Pending, "Pending"),
                (RetentionStatus.Retained, "Retained"),
                (RetentionStatus.NoResponse, "No response"),
                (RetentionStatus.Lost, "Lost")
            });

            Configure<InsightSourceLookup>(builder, "InsightSources", 40,
                InsightSources.All.Select(s => (s, s)).ToArray());

            Configure<EmailSendStatusLookup>(builder, "EmailSendStatuses", 12, new[]
            {
                (EmailSendStatus.Sending, "Sending"),
                (EmailSendStatus.Sent, "Sent"),
                (EmailSendStatus.Failed, "Failed")
            });

            Configure<CustomFieldTypeLookup>(builder, "CustomFieldTypes", 8, new[]
            {
                (CustomFieldTypes.Text, "Text"),
                (CustomFieldTypes.Number, "Number"),
                (CustomFieldTypes.Date, "Date"),
                (CustomFieldTypes.Choice, "Choice")
            });

            Configure<CategoryKindLookup>(builder, "CategoryKinds", 8, new[]
            {
                (CategoryKinds.Product, "Product"),
                (CategoryKinds.Service, "Service")
            });

            Configure<GmailConnectionStatusLookup>(builder, "GmailConnectionStatuses", 12, new[]
            {
                (GmailStatus.Connected, "Connected"),
                (GmailStatus.Expired, "Expired")
            });

            Configure<RestockStatusLookup>(builder, "RestockStatuses", 20, new[]
            {
                (RestockStatus.OnOrder, "On order"),
                (RestockStatus.Received, "Received"),
                (RestockStatus.Cancelled, "Cancelled")
            });
        }

        private static void Configure<T>(ModelBuilder builder, string table, int codeMaxLength, (string Code, string Display)[] rows)
            where T : TenantLookupBase, new()
        {
            var e = builder.Entity<T>();
            e.ToTable(table);
            e.HasKey(x => x.Code);
            e.Property(x => x.Code).HasMaxLength(codeMaxLength).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(60).IsRequired();
            e.HasData(rows.Select((r, i) => new T
            {
                Code = r.Code,
                DisplayName = r.Display,
                SortOrder = (short)(i + 1)
            }).ToArray());
        }
    }
}
