using Aperture.Domain.Entities;
using Aperture.Domain.Entities.Manager.ReportsAndAnalytics;
using Aperture.Domain.Entities.Shared.CustomerManagement;
using Aperture.Domain.Entities.Shared.ReportsAndAnalytics;
using Aperture.Infrastructure.Data.Configurations.Tenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Aperture.Infrastructure.Data
{
    public class TenantCrmDbContext : DbContext
    {
        public TenantCrmDbContext(
            DbContextOptions<TenantCrmDbContext> options)
            : base(options)
        {
        }

        /// <summary>The company whose database this context opened (set by TenantDbContextFactory; 0 when made another way).</summary>
        public int CompanyId { get; internal set; }

        /// <summary>
        /// The app's cache, for values read from this tenant database (PERF-04). Keys always include <see cref="CompanyId"/>, so a value
        /// cached from one store's database is never served to another. Null when the context was not made by TenantDbContextFactory.
        /// </summary>
        public IMemoryCache? Cache { get; internal set; }

        public DbSet<Product> Products => Set<Product>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Inventory> Inventories => Set<Inventory>();
        public DbSet<Branch> Branches => Set<Branch>();
        public DbSet<TenantUser> Users => Set<TenantUser>();
        public DbSet<Receipt> Receipts => Set<Receipt>();
        public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
        public DbSet<ComplaintType> ComplaintTypes => Set<ComplaintType>();
        public DbSet<CustomField> CustomFields => Set<CustomField>();
        public DbSet<CustomFieldOption> CustomFieldOptions => Set<CustomFieldOption>();
        public DbSet<CustomerFieldValue> CustomerFieldValues => Set<CustomerFieldValue>();
        public DbSet<Inquiry> Inquiries => Set<Inquiry>();
        public DbSet<Complaint> Complaints => Set<Complaint>();
        public DbSet<Feedback> Feedback => Set<Feedback>();
        public DbSet<InquiryStatusChange> InquiryStatusChanges => Set<InquiryStatusChange>();
        public DbSet<ComplaintStatusChange> ComplaintStatusChanges => Set<ComplaintStatusChange>();
        public DbSet<StockCountLog> StockCountLogs => Set<StockCountLog>();
        public DbSet<RestockRequest> RestockRequests => Set<RestockRequest>();
        public DbSet<Purchase> Purchases => Set<Purchase>();
        public DbSet<TenantSetting> TenantSettings => Set<TenantSetting>();
        public DbSet<CustomerRisk> CustomerRisk => Set<CustomerRisk>();
        public DbSet<ItemAvailabilityView> ItemAvailability => Set<ItemAvailabilityView>();
        public DbSet<RetentionActionType> RetentionActionTypes => Set<RetentionActionType>();
        public DbSet<RetentionAction> RetentionActions => Set<RetentionAction>();
        public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
        public DbSet<EmailSend> EmailSends => Set<EmailSend>();
        public DbSet<GmailConnection> GmailConnections => Set<GmailConnection>();
        public DbSet<PaymentMethodLookup> PaymentMethods => Set<PaymentMethodLookup>();
        public DbSet<InquiryChannelLookup> InquiryChannels => Set<InquiryChannelLookup>();
        public DbSet<InquiryStatusLookup> InquiryStatuses => Set<InquiryStatusLookup>();
        public DbSet<WaitlistStatusLookup> WaitlistStatuses => Set<WaitlistStatusLookup>();
        public DbSet<ComplaintPriorityLookup> ComplaintPriorities => Set<ComplaintPriorityLookup>();
        public DbSet<ComplaintStatusLookup> ComplaintStatuses => Set<ComplaintStatusLookup>();
        public DbSet<RetentionStatusLookup> RetentionStatuses => Set<RetentionStatusLookup>();
        public DbSet<InsightSourceLookup> InsightSources => Set<InsightSourceLookup>();
        public DbSet<EmailSendStatusLookup> EmailSendStatuses => Set<EmailSendStatusLookup>();
        public DbSet<CustomFieldTypeLookup> CustomFieldTypes => Set<CustomFieldTypeLookup>();
        public DbSet<CategoryKindLookup> CategoryKinds => Set<CategoryKindLookup>();
        public DbSet<GmailConnectionStatusLookup> GmailConnectionStatuses => Set<GmailConnectionStatusLookup>();
        public DbSet<ConversationKind> ConversationKinds => Set<ConversationKind>();
        public DbSet<Conversation> Conversations => Set<Conversation>();
        public DbSet<ConversationMember> ConversationMembers => Set<ConversationMember>();
        public DbSet<StaffMessage> StaffMessages => Set<StaffMessage>();
        public DbSet<MessageMention> MessageMentions => Set<MessageMention>();
        public DbSet<NotificationKind> NotificationKinds => Set<NotificationKind>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<EmailBlockType> EmailBlockTypes => Set<EmailBlockType>();
        public DbSet<EmailImage> EmailImages => Set<EmailImage>();
        public DbSet<EmailTemplateBlock> EmailTemplateBlocks => Set<EmailTemplateBlock>();
        public DbSet<RestockStatusLookup> RestockStatuses => Set<RestockStatusLookup>();
        public DbSet<RiskReason> RiskReasons => Set<RiskReason>();
        public DbSet<RetentionActionReason> RetentionActionReasons => Set<RetentionActionReason>();
        public DbSet<EmailTemplateCategory> EmailTemplateCategories => Set<EmailTemplateCategory>();
        public DbSet<Aperture.Domain.Entities.AdminClient.StoreAdministration.RetentionRule> RetentionRules => Set<Aperture.Domain.Entities.AdminClient.StoreAdministration.RetentionRule>();
        public DbSet<Aperture.Domain.Entities.AdminClient.StoreAdministration.RetentionRuleCondition> RetentionRuleConditions => Set<Aperture.Domain.Entities.AdminClient.StoreAdministration.RetentionRuleCondition>();
        public DbSet<Aperture.Domain.Entities.AdminClient.StoreAdministration.RetentionRuleAudit> RetentionRuleAudits => Set<Aperture.Domain.Entities.AdminClient.StoreAdministration.RetentionRuleAudit>();
        public DbSet<Aperture.Domain.Entities.AdminClient.StoreAdministration.RetentionAutomationRun> RetentionAutomationRuns => Set<Aperture.Domain.Entities.AdminClient.StoreAdministration.RetentionAutomationRun>();
        public DbSet<RetentionActionEvidence> RetentionActionEvidence => Set<RetentionActionEvidence>();
        public DbSet<Aperture.Domain.Entities.Shared.ReportsAndAnalytics.EmailSendEvidence> EmailSendEvidence => Set<Aperture.Domain.Entities.Shared.ReportsAndAnalytics.EmailSendEvidence>();
        public DbSet<Aperture.Domain.Entities.Shared.ReportsAndAnalytics.PromotionHoldout> PromotionHoldouts => Set<Aperture.Domain.Entities.Shared.ReportsAndAnalytics.PromotionHoldout>();
        public DbSet<Supplier> Suppliers => Set<Supplier>();
        public DbSet<ProductSupplier> ProductSuppliers => Set<ProductSupplier>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            TenantLookupsConfiguration.Apply(builder);

            builder.ApplyConfiguration(new ProductConfiguration());
            builder.ApplyConfiguration(new InventoryConfiguration());
            builder.ApplyConfiguration(new BranchConfiguration());
            builder.ApplyConfiguration(new TenantUserConfiguration());
            builder.ApplyConfiguration(new CustomerConfiguration());
            builder.ApplyConfiguration(new ReceiptConfiguration());
            builder.ApplyConfiguration(new ProductCategoryConfiguration());
            builder.ApplyConfiguration(new ComplaintTypeConfiguration());
            builder.ApplyConfiguration(new CustomFieldConfiguration());
            builder.ApplyConfiguration(new CustomFieldOptionConfiguration());
            builder.ApplyConfiguration(new CustomerFieldValueConfiguration());
            builder.ApplyConfiguration(new InquiryConfiguration());
            builder.ApplyConfiguration(new ComplaintConfiguration());
            builder.ApplyConfiguration(new InquiryStatusChangeConfiguration());
            builder.ApplyConfiguration(new ComplaintStatusChangeConfiguration());
            builder.ApplyConfiguration(new StockCountLogConfiguration());
            builder.ApplyConfiguration(new RestockRequestConfiguration());
            builder.ApplyConfiguration(new FeedbackConfiguration());
            builder.ApplyConfiguration(new PurchaseConfiguration());
            builder.ApplyConfiguration(new TenantSettingConfiguration());
            builder.ApplyConfiguration(new RetentionActionTypeConfiguration());
            builder.ApplyConfiguration(new RetentionActionConfiguration());
            builder.ApplyConfiguration(new EmailTemplateConfiguration());
            builder.ApplyConfiguration(new EmailSendConfiguration());
            builder.ApplyConfiguration(new GmailConnectionConfiguration());
            builder.ApplyConfiguration(new CustomerRiskConfiguration());
            builder.ApplyConfiguration(new ItemAvailabilityViewConfiguration());
            builder.ApplyConfiguration(new ConversationKindConfiguration());
            builder.ApplyConfiguration(new ConversationConfiguration());
            builder.ApplyConfiguration(new ConversationMemberConfiguration());
            builder.ApplyConfiguration(new StaffMessageConfiguration());
            builder.ApplyConfiguration(new MessageMentionConfiguration());
            builder.ApplyConfiguration(new NotificationKindConfiguration());
            builder.ApplyConfiguration(new NotificationConfiguration());
            builder.ApplyConfiguration(new EmailBlockTypeConfiguration());
            builder.ApplyConfiguration(new EmailImageConfiguration());
            builder.ApplyConfiguration(new EmailTemplateBlockConfiguration());
            builder.ApplyConfiguration(new RiskReasonConfiguration());
            builder.ApplyConfiguration(new RetentionActionReasonConfiguration());
            builder.ApplyConfiguration(new EmailTemplateCategoryConfiguration());
            builder.ApplyConfiguration(new SupplierConfiguration());
            builder.ApplyConfiguration(new ProductSupplierConfiguration());
            builder.ApplyConfiguration(new RetentionRuleConfiguration());
            builder.ApplyConfiguration(new RetentionRuleConditionConfiguration());
            builder.ApplyConfiguration(new RetentionRuleAuditConfiguration());
            builder.ApplyConfiguration(new RetentionAutomationRunConfiguration());
            builder.ApplyConfiguration(new RetentionActionEvidenceConfiguration());
            builder.ApplyConfiguration(new EmailSendEvidenceConfiguration());
            builder.ApplyConfiguration(new PromotionHoldoutConfiguration());

            // Revisions R1 / R7 (D9): SyncedAt and ClientRowId on every table staff write during daily work (ISyncTracked).
            foreach (var type in builder.Model.GetEntityTypes().Where(t => typeof(ISyncTracked).IsAssignableFrom(t.ClrType)).ToList())
            {
                var e = builder.Entity(type.ClrType);
                e.Property(nameof(ISyncTracked.SyncedAt)).HasColumnType("datetime2");
                e.HasIndex(nameof(ISyncTracked.ClientRowId)).IsUnique()
                    .HasFilter("[ClientRowId] IS NOT NULL").HasDatabaseName($"UX_{type.GetTableName()}_ClientRowId");
            }
        }
    }
}
