using Aperture.domain.entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Aperture.infrastructure.data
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

        // ---------- First Lab CRM tables (Task 9) ----------
        public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();

        public DbSet<ComplaintType> ComplaintTypes => Set<ComplaintType>();

        public DbSet<CustomField> CustomFields => Set<CustomField>();

        public DbSet<CustomerFieldValue> CustomerFieldValues => Set<CustomerFieldValue>();

        public DbSet<Inquiry> Inquiries => Set<Inquiry>();

        public DbSet<Complaint> Complaints => Set<Complaint>();

        public DbSet<Feedback> Feedback => Set<Feedback>();
        public DbSet<StatusChange> StatusChanges => Set<StatusChange>();
        public DbSet<StockCountLog> StockCountLogs => Set<StockCountLog>();

        public DbSet<Purchase> Purchases => Set<Purchase>();

        public DbSet<TenantSetting> TenantSettings => Set<TenantSetting>();
        public DbSet<CustomerRisk> CustomerRisk => Set<CustomerRisk>();
        public DbSet<RetentionActionType> RetentionActionTypes => Set<RetentionActionType>();
        public DbSet<RetentionAction> RetentionActions => Set<RetentionAction>();
        // phase 8 (D7): retention emails
        public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
        public DbSet<EmailSend> EmailSends => Set<EmailSend>();
        public DbSet<GmailConnection> GmailConnections => Set<GmailConnection>();   // the view vw_CustomerRisk (Lab 2)

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Product>(entity =>
            {
                entity.HasKey(x => x.ProductId);

                entity.Property(x => x.ProductCode)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ProductName)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.UnitPrice)
                    .HasPrecision(18, 2);

                entity.HasIndex(x => x.ProductCode)
                    .IsUnique();
            });

            builder.Entity<Inventory>()
                .Property(x => x.QuantityOnHand)
                .HasPrecision(18, 2);

            builder.Entity<Inventory>()
                .Property(x => x.ReorderLevel)
                .HasPrecision(18, 2);

            // ---------- Branches (Task 4): every store starts with Branch 1 ----------
            builder.Entity<Branch>(entity =>
            {
                entity.HasKey(x => x.BranchId);
                entity.Property(x => x.BranchName).HasMaxLength(80).IsRequired();
                entity.Property(x => x.Address).HasMaxLength(200);
                entity.HasData(new Branch
                {
                    BranchId = Branch.MainBranchId,
                    BranchName = "Main Branch",
                    IsActive = true
                });
            });

            builder.Entity<Customer>(entity =>
            {
                entity.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
                entity.Property(x => x.CustomerCode).HasMaxLength(20).IsRequired();
                entity.Property(x => x.ContactNumber).HasMaxLength(11).IsRequired();
                entity.Property(x => x.EmailAddress).HasMaxLength(256);
                entity.HasIndex(x => x.ContactNumber).IsUnique();
                entity.HasIndex(x => x.CustomerCode).IsUnique();
                entity.HasIndex(x => x.CustomerName);
                entity.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
                entity.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(x => x.CreatedAt);   // PERF-15: new customers by date
                // FLD-02 (phase 8): promo-email consent
                entity.Property(x => x.EmailOptIn).HasDefaultValue(false);
                entity.Property(x => x.EmailOptInSource).HasMaxLength(20);
                entity.Property(x => x.EmailOptInBy).HasMaxLength(100);
                entity.HasIndex(x => x.UnsubscribeToken).IsUnique().HasFilter("[UnsubscribeToken] IS NOT NULL");
            });

            builder.Entity<Inventory>(entity =>
            {
                entity.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
                entity.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(x => new { x.ProductId, x.BranchId }).IsUnique();   // one stock row per product per branch
            });

            ConfigureCrmTables(builder);
        }

        /// <summary>Task 9: store lists, custom fields, interactions and purchases.</summary>
        private static void ConfigureCrmTables(ModelBuilder builder)
        {
            builder.Entity<Product>()
                .HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProductCategory>(e =>
            {
                e.HasKey(x => x.CategoryId);
                e.Property(x => x.Name).HasMaxLength(60).IsRequired();
                e.HasIndex(x => x.Name).IsUnique();
                e.Property(x => x.Kind).HasMaxLength(8).IsRequired().HasDefaultValue(CategoryKinds.Product);
                e.ToTable(t => t.HasCheckConstraint("CK_ProductCategories_Kind", "[Kind] IN ('Product', 'Service')"));
            });

            builder.Entity<ComplaintType>(e =>
            {
                e.HasKey(x => x.ComplaintTypeId);
                e.Property(x => x.Name).HasMaxLength(60).IsRequired();
                e.HasIndex(x => x.Name).IsUnique();
            });

            builder.Entity<CustomField>(e =>
            {
                e.HasKey(x => x.FieldId);
                e.Property(x => x.Label).HasMaxLength(60).IsRequired();
                e.HasIndex(x => x.Label).IsUnique();
                e.Property(x => x.FieldType).HasMaxLength(8).IsRequired().HasDefaultValue(CustomFieldTypes.Text);
                e.Property(x => x.Choices).HasMaxLength(400);
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_CustomFields_Type", "[FieldType] IN ('Text', 'Number', 'Date', 'Choice')");
                    t.HasCheckConstraint("CK_CustomFields_Choices",
                        "([FieldType] = 'Choice' AND [Choices] IS NOT NULL) OR ([FieldType] <> 'Choice' AND [Choices] IS NULL)");
                });
            });

            builder.Entity<CustomerFieldValue>(e =>
            {
                e.HasKey(x => new { x.CustomerId, x.FieldId });
                e.Property(x => x.Value).HasMaxLength(200).IsRequired();
                e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Field).WithMany().HasForeignKey(x => x.FieldId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Inquiry>(e =>
            {
                e.HasKey(x => x.InquiryId);
                e.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
                e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.Subject).HasMaxLength(150).IsRequired();
                e.Property(x => x.Channel).HasMaxLength(10).IsRequired();
                e.Property(x => x.Status).HasMaxLength(17).IsRequired().HasDefaultValue(InquiryStatus.Open);
                e.Property(x => x.CreatedBy).HasMaxLength(450).IsRequired();
                e.Property(x => x.CreatedByName).HasMaxLength(100).IsRequired();
                e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSDATETIME()");
                e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.ProductId, x.Status });
                e.Property(x => x.WaitlistStatus).HasMaxLength(14);
                e.Property(x => x.ConvertedReceiptNo).HasMaxLength(20);
                e.HasIndex(x => new { x.ProductId, x.WaitlistStatus });
                e.HasIndex(x => x.CreatedAt);   // PERF-15: date-ranged BI and lists
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_Inquiries_WaitlistStatus",
                        "[WaitlistStatus] IS NULL OR [WaitlistStatus] IN ('Waiting', 'Contacted', 'Sold', 'Not interested')");
                    t.HasCheckConstraint("CK_Inquiries_Channel", "[Channel] IN ('Walk-in', 'Phone', 'Chat', 'Email')");
                    t.HasCheckConstraint("CK_Inquiries_Status", "[Status] IN ('Open', 'Waiting for Stock', 'Converted', 'Closed')");
                    t.HasCheckConstraint("CK_Inquiries_Waiting", "[Status] <> 'Waiting for Stock' OR [ProductId] IS NOT NULL");
                });
            });

            builder.Entity<Complaint>(e =>
            {
                e.HasKey(x => x.ComplaintId);
                e.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
                e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.Priority).HasMaxLength(6).IsRequired();
                e.Property(x => x.Details).HasMaxLength(500).IsRequired();
                e.Property(x => x.Status).HasMaxLength(12).IsRequired().HasDefaultValue(ComplaintStatus.Open);
                e.Property(x => x.ResolutionNotes).HasMaxLength(500);
                e.Property(x => x.CreatedBy).HasMaxLength(450).IsRequired();
                e.Property(x => x.CreatedByName).HasMaxLength(100).IsRequired();
                e.Property(x => x.ResolvedBy).HasMaxLength(450);
                e.Property(x => x.ResolvedByName).HasMaxLength(100);
                e.Property(x => x.ReceiptNo).HasMaxLength(30);
                e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSDATETIME()");
                e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ComplaintType).WithMany().HasForeignKey(x => x.ComplaintTypeId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.CreatedAt);   // PERF-15
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_Complaints_Priority", "[Priority] IN ('Low', 'Medium', 'High')");
                    t.HasCheckConstraint("CK_Complaints_Status", "[Status] IN ('Open', 'In Progress', 'Resolved')");
                });
            });

            builder.Entity<StatusChange>(e =>
            {
                e.HasKey(x => x.StatusChangeId);
                e.Property(x => x.RecordKind).HasMaxLength(12).IsRequired();
                e.Property(x => x.FromStatus).HasMaxLength(20);
                e.Property(x => x.ToStatus).HasMaxLength(20).IsRequired();
                e.Property(x => x.Notes).HasMaxLength(500);
                e.Property(x => x.ChangedBy).HasMaxLength(450).IsRequired();
                e.Property(x => x.ChangedByName).HasMaxLength(100).IsRequired();
                e.HasIndex(x => new { x.RecordKind, x.RecordId, x.ChangedAt });
                e.ToTable(t => t.HasCheckConstraint("CK_StatusChanges_RecordKind", "[RecordKind] IN ('Inquiry', 'Complaint')"));
            });

            builder.Entity<StockCountLog>(e =>
            {
                e.HasKey(x => x.StockCountLogId);
                e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.CountedBy).HasMaxLength(450).IsRequired();
                e.Property(x => x.CountedByName).HasMaxLength(100).IsRequired();
                e.HasIndex(x => new { x.ProductId, x.BranchId, x.CountedAt });
                e.ToTable(t => t.HasCheckConstraint("CK_StockCountLogs_Counted", "[CountedQty] >= 0"));
            });

            builder.Entity<Feedback>(e =>
            {
                e.HasKey(x => x.FeedbackId);
                e.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
                e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.Comment).HasMaxLength(500);
                e.HasIndex(x => x.CreatedAt);   // PERF-15
                e.Property(x => x.CreatedBy).HasMaxLength(450).IsRequired();
                e.Property(x => x.CreatedByName).HasMaxLength(100).IsRequired();
                e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSDATETIME()");
                e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_Feedback_Rating", "[Rating] BETWEEN 1 AND 5"));
            });

            builder.Entity<Purchase>(e =>
            {
                e.HasKey(x => x.PurchaseId);
                e.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
                e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.ReceiptNo).HasMaxLength(30);
                e.Property(x => x.ItemName).HasMaxLength(200).IsRequired();
                e.Property(x => x.SerialNo).HasMaxLength(40);
                e.Property(x => x.Amount).HasPrecision(12, 2);
                e.Property(x => x.PaymentMethod).HasMaxLength(15).IsRequired().HasDefaultValue(PaymentMethods.Cash);
                e.Property(x => x.PurchaseDate).HasColumnType("date");
                e.Property(x => x.VoidReason).HasMaxLength(200);
                e.Property(x => x.VoidNote).HasMaxLength(200);
                e.Property(x => x.VoidedBy).HasMaxLength(450);
                e.Property(x => x.CreatedBy).HasMaxLength(450).IsRequired();
                e.Property(x => x.CreatedByName).HasMaxLength(100).IsRequired();
                e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSDATETIME()");
                e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
                // PERF-15: the customer list's and the record's per-customer totals read only this index (count, value, last date, sales)
                e.HasIndex(x => new { x.CustomerId, x.IsVoided }).IncludeProperties(x => new { x.Amount, x.PurchaseDate, x.ReceiptNo });
                e.HasIndex(x => x.PurchaseDate);
                e.HasIndex(x => x.ReceiptNo);   // a sale = the Purchases rows sharing one receipt number
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_Purchases_Quantity", "[Quantity] > 0");
                    t.HasCheckConstraint("CK_Purchases_Amount", "[Amount] > 0");
                    t.HasCheckConstraint("CK_Purchases_Payment", "[PaymentMethod] IN ('Cash', 'Card', 'E-Wallet', 'Bank Transfer')");
                });
            });

            builder.Entity<Inventory>()
                .ToTable(t => t.HasCheckConstraint("CK_Inventories_Qty", "[QuantityOnHand] >= 0"));

            builder.Entity<TenantSetting>(e =>
            {
                e.HasKey(x => x.SettingsId);
                e.Property(x => x.SettingsId).ValueGeneratedNever();
                e.Property(x => x.InquiryFollowUpDays).HasDefaultValue(3);
                e.Property(x => x.LowStockThreshold).HasDefaultValue(2);
                e.Property(x => x.ComplaintTimeLimitDays).HasDefaultValue(7);
                e.Property(x => x.MinPurchasesForPersonalCycle).HasDefaultValue(3);
                e.Property(x => x.DefaultCycleDays).HasDefaultValue(365);
                e.Property(x => x.MinCycleDays).HasDefaultValue(30);
                e.Property(x => x.RecencyMultiplier).HasPrecision(4, 2).HasDefaultValue(1.5m);
                e.Property(x => x.LostMultiplier).HasPrecision(4, 2).HasDefaultValue(3.0m);
                e.Property(x => x.EngagementWindowDays).HasDefaultValue(60);
                e.Property(x => x.RatingWindow).HasDefaultValue(3);
                e.Property(x => x.LowRatingThreshold).HasPrecision(3, 1).HasDefaultValue(2.5m);
                e.Property(x => x.NewCustomerDays).HasDefaultValue(30);
                e.Property(x => x.PromoCooldownDays).HasDefaultValue(30);
                e.Property(x => x.PromoDailyCap).HasDefaultValue(100);
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_TenantSettings_RiskMultipliers",
                        "[RecencyMultiplier] BETWEEN 1.0 AND 10 AND [LostMultiplier] BETWEEN 1.0 AND 10 AND [LostMultiplier] > [RecencyMultiplier]");
                    t.HasCheckConstraint("CK_TenantSettings_RiskDays",
                        "[DefaultCycleDays] BETWEEN 1 AND 3650 AND [MinCycleDays] BETWEEN 1 AND 3650 AND [EngagementWindowDays] BETWEEN 1 AND 3650 AND [NewCustomerDays] BETWEEN 1 AND 3650");
                    t.HasCheckConstraint("CK_TenantSettings_RiskCounts",
                        "[MinPurchasesForPersonalCycle] BETWEEN 2 AND 50 AND [RatingWindow] BETWEEN 1 AND 50 AND [LowRatingThreshold] BETWEEN 1.0 AND 5.0");
                    t.HasCheckConstraint("CK_TenantSettings_SingleRow", "[SettingsId] = 1");
                    t.HasCheckConstraint("CK_TenantSettings_FollowUp", "[InquiryFollowUpDays] BETWEEN 1 AND 60");
                    t.HasCheckConstraint("CK_TenantSettings_LowStock", "[LowStockThreshold] BETWEEN 0 AND 1000");
                    t.HasCheckConstraint("CK_TenantSettings_ComplaintLimit", "[ComplaintTimeLimitDays] BETWEEN 1 AND 90");
                    t.HasCheckConstraint("CK_TenantSettings_Promo", "[PromoCooldownDays] BETWEEN 7 AND 365 AND [PromoDailyCap] BETWEEN 1 AND 400");
                });
                e.HasData(new TenantSetting());   // the store starts with the defaults
            });

            builder.Entity<RetentionActionType>(e =>
            {
                e.HasKey(x => x.ActionTypeId);
                e.Property(x => x.Name).HasMaxLength(60).IsRequired();
                e.HasIndex(x => x.Name).IsUnique();
                // phase 8: a fixed code for the types the program relies on ("EMAIL_OFFER"); store-added types have none
                e.Property(x => x.Code).HasMaxLength(20);
                e.HasIndex(x => x.Code).IsUnique().HasFilter("[Code] IS NOT NULL");
                e.HasData(   // the Lab 2 plan's starting list; the store renames or adds its own in Store settings
                    new RetentionActionType { ActionTypeId = 1, Name = "Maintenance voucher", SortOrder = 1 },
                    new RetentionActionType { ActionTypeId = 2, Name = "Sensor cleaning reminder", SortOrder = 2 },
                    new RetentionActionType { ActionTypeId = 3, Name = "Personal offer", SortOrder = 3 },
                    new RetentionActionType { ActionTypeId = 4, Name = "Follow-up call", SortOrder = 4 },
                    new RetentionActionType { ActionTypeId = 5, Name = "Priority service", SortOrder = 5 },
                    new RetentionActionType { ActionTypeId = 6, Name = "Loyalty discount", SortOrder = 6 });
            });

            builder.Entity<RetentionAction>(e =>
            {
                e.HasKey(x => x.ActionId);
                e.Property(x => x.InsightSource).HasMaxLength(40).IsRequired();
                e.Property(x => x.RiskReasons).HasMaxLength(500);
                e.Property(x => x.Justification).HasMaxLength(500).IsRequired();
                e.Property(x => x.AssignedToUserId).HasMaxLength(450).IsRequired();
                e.Property(x => x.AssignedToName).HasMaxLength(100).IsRequired();
                e.Property(x => x.DueDate).HasColumnType("date");
                e.Property(x => x.Status).HasMaxLength(20).IsRequired().HasDefaultValue(RetentionStatus.Pending);
                e.Property(x => x.OutcomeNotes).HasMaxLength(500);
                e.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
                e.Property(x => x.CreatedByName).HasMaxLength(100).IsRequired();
                e.Property(x => x.OutcomeByName).HasMaxLength(100);
                e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSDATETIME()");
                e.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
                e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ActionType).WithMany().HasForeignKey(x => x.ActionTypeId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                // only one Pending action per customer
                e.HasIndex(x => x.CustomerId).IsUnique().HasFilter("[Status] = N'Pending'").HasDatabaseName("UX_RetentionActions_OnePending");
                e.HasIndex(x => new { x.Status, x.AssignedToUserId, x.DueDate });
                e.HasIndex(x => x.OutcomeAt);   // PERF-15: retention BI by outcome date
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_RetentionActions_Status", "[Status] IN (N'Pending', N'Retained', N'No response', N'Lost')");
                    t.HasCheckConstraint("CK_RetentionActions_Justification", "LEN([Justification]) >= 15");
                    t.HasCheckConstraint("CK_RetentionActions_LostNotes", "[Status] <> N'Lost' OR LEN(ISNULL([OutcomeNotes], N'')) > 0");
                });
            });

            // ---------- phase 8 (D7): retention emails ----------
            builder.Entity<EmailTemplate>(e =>
            {
                e.HasKey(x => x.TemplateId);
                e.Property(x => x.Name).HasMaxLength(60).IsRequired();
                e.HasIndex(x => x.Name).IsUnique();
                e.Property(x => x.Subject).HasMaxLength(150).IsRequired();
                e.Property(x => x.Body).HasMaxLength(4000).IsRequired();
            });

            builder.Entity<EmailSend>(e =>
            {
                e.HasKey(x => x.SendId);
                e.HasOne(x => x.Action).WithMany().HasForeignKey(x => x.ActionId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.ActionId).IsUnique();   // one email per action: a retry updates the row, never a second send
                e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.CustomerId, x.SentAt });   // the cooldown
                e.HasIndex(x => new { x.Status, x.SentAt });       // today's count for the daily cap
                e.Property(x => x.ToAddress).HasMaxLength(256).IsRequired();
                e.Property(x => x.IntendedAddress).HasMaxLength(256).IsRequired();
                e.Property(x => x.Subject).HasMaxLength(200).IsRequired();
                e.Property(x => x.Body).HasMaxLength(6000).IsRequired();
                e.Property(x => x.GmailMessageId).HasMaxLength(64);
                e.Property(x => x.Status).HasMaxLength(12).IsRequired();
                e.Property(x => x.Error).HasMaxLength(300);
                e.Property(x => x.SentByUserId).HasMaxLength(450).IsRequired();
                e.Property(x => x.SentByName).HasMaxLength(100).IsRequired();
                e.ToTable(t => t.HasCheckConstraint("CK_EmailSends_Status", "[Status] IN (N'Sending', N'Sent', N'Failed')"));
            });

            builder.Entity<GmailConnection>(e =>
            {
                e.HasKey(x => x.ConnectionId);
                e.Property(x => x.ConnectionId).ValueGeneratedNever();
                e.Property(x => x.RefreshTokenEnc).HasMaxLength(1024).IsRequired();
                e.Property(x => x.ConnectedByName).HasMaxLength(100).IsRequired();
                e.Property(x => x.Status).HasMaxLength(12).IsRequired();
                e.Property(x => x.LastError).HasMaxLength(300);
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_GmailConnections_SingleRow", "[ConnectionId] = 1");
                    t.HasCheckConstraint("CK_GmailConnections_Status", "[Status] IN (N'Connected', N'Expired')");
                    t.HasCheckConstraint("CK_GmailConnections_Encrypted", "[RefreshTokenEnc] LIKE N'v1:%'");
                });
            });

            builder.Entity<CustomerRisk>(e =>
            {
                e.HasNoKey();
                e.ToView("vw_CustomerRisk");
                e.Property(x => x.LifetimeValue).HasPrecision(18, 2);
                e.Property(x => x.ExpectedCycleDays).HasPrecision(9, 1);
                e.Property(x => x.RecentAvgRating).HasPrecision(4, 2);
            });

            // Revisions R1: IsSynced, SyncedAt and ClientRowId on every table staff write during daily work (ISyncTracked).
            // Settings and lookup tables change online only and don't get them.
            foreach (var type in builder.Model.GetEntityTypes().Where(t => typeof(ISyncTracked).IsAssignableFrom(t.ClrType)).ToList())
            {
                var e = builder.Entity(type.ClrType);
                // a cloud row is always 1; the default fills existing rows. Never generated: EF always sends the value it has.
                e.Property(nameof(ISyncTracked.IsSynced)).HasDefaultValue(true).ValueGeneratedNever();
                e.Property(nameof(ISyncTracked.SyncedAt)).HasColumnType("datetime2");
                e.HasIndex(nameof(ISyncTracked.ClientRowId)).IsUnique()
                    .HasFilter("[ClientRowId] IS NOT NULL").HasDatabaseName($"UX_{type.GetTableName()}_ClientRowId");
            }
        }
    }
}
