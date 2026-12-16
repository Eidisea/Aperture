using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class FinalP7Evidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PromoConversionWindowDays",
                table: "TenantSettings",
                type: "int",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<short>(
                name: "ConversionWindowDays",
                table: "EmailSends",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ConvertedAt",
                table: "EmailSends",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConvertedReceiptId",
                table: "EmailSends",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EmailSendEvidence",
                columns: table => new
                {
                    SendId = table.Column<int>(type: "int", nullable: false),
                    CheckedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_EmailSendEvidence_CheckedAt"),
                    ConsentOptIn = table.Column<bool>(type: "bit", nullable: false),
                    ConsentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConsentSource = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Unsubscribed = table.Column<bool>(type: "bit", nullable: false),
                    AddressValid = table.Column<bool>(type: "bit", nullable: false),
                    CooldownDays = table.Column<int>(type: "int", nullable: false),
                    LastPromoAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CooldownPassed = table.Column<bool>(type: "bit", nullable: false),
                    SentTodayBefore = table.Column<int>(type: "int", nullable: false),
                    DailyCap = table.Column<int>(type: "int", nullable: false),
                    Segment = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    RuleId = table.Column<int>(type: "int", nullable: true),
                    TemplateReason = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LastCategory = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    CategoryMatch = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    ValueBand = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    LifetimeValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailSendEvidence", x => x.SendId);
                    table.CheckConstraint("CK_EmailSendEvidence_DailyCap", "[SentTodayBefore] >= 0 AND [DailyCap] >= 0");
                    table.CheckConstraint("CK_EmailSendEvidence_TemplateReason", "[TemplateReason] IN (N'RuleDefault', N'CategoryMatch', N'StaffChoice')");
                    table.ForeignKey(
                        name: "FK_EmailSendEvidence_EmailSends_SendId",
                        column: x => x.SendId,
                        principalTable: "EmailSends",
                        principalColumn: "SendId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmailSendEvidence_EmailTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "EmailTemplates",
                        principalColumn: "TemplateId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmailSendEvidence_RetentionRules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "RetentionRules",
                        principalColumn: "RuleId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "RetentionActionEvidence",
                columns: table => new
                {
                    EvidenceId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActionId = table.Column<int>(type: "int", nullable: false),
                    EvidenceType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Metric = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Operator = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    ObservedValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Threshold = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    ThresholdSetting = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    RuleId = table.Column<int>(type: "int", nullable: true),
                    SourceTable = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    SourceId = table.Column<int>(type: "int", nullable: true),
                    Summary = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_RetentionActionEvidence_RecordedAt")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetentionActionEvidence", x => x.EvidenceId);
                    table.CheckConstraint("CK_RetentionActionEvidence_EvidenceType", "[EvidenceType] IN (N'RuleCondition', N'Context')");
                    table.ForeignKey(
                        name: "FK_RetentionActionEvidence_RetentionActions_ActionId",
                        column: x => x.ActionId,
                        principalTable: "RetentionActions",
                        principalColumn: "ActionId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RetentionActionEvidence_RetentionRules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "RetentionRules",
                        principalColumn: "RuleId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.UpdateData(
                table: "TenantSettings",
                keyColumn: "SettingsId",
                keyValue: 1,
                column: "PromoConversionWindowDays",
                value: 30);

            migrationBuilder.AddCheckConstraint(
                name: "CK_TenantSettings_PromoConversionWindowDays",
                table: "TenantSettings",
                sql: "[PromoConversionWindowDays] BETWEEN 1 AND 180");

            migrationBuilder.CreateIndex(
                name: "IX_EmailSends_ConvertedReceiptId",
                table: "EmailSends",
                column: "ConvertedReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_EmailSendEvidence_RuleId",
                table: "EmailSendEvidence",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_EmailSendEvidence_TemplateId",
                table: "EmailSendEvidence",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActionEvidence_ActionId",
                table: "RetentionActionEvidence",
                column: "ActionId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActionEvidence_RuleId",
                table: "RetentionActionEvidence",
                column: "RuleId");

            migrationBuilder.AddForeignKey(
                name: "FK_EmailSends_Receipts_ConvertedReceiptId",
                table: "EmailSends",
                column: "ConvertedReceiptId",
                principalTable: "Receipts",
                principalColumn: "ReceiptId",
                onDelete: ReferentialAction.Restrict);

            // Same as P5 (P3-01): give every system-named default constraint a deterministic DF_<Table>_<Column> name.
            // This also covers the P6 rule tables (IsActive, IsSystemDefault, LogicalGroup) and PromoConversionWindowDays.
            migrationBuilder.Sql(@"
DECLARE @tbl nvarchar(128), @col nvarchar(128), @old nvarchar(128), @new nvarchar(256), @fullOld nvarchar(300);
DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
    SELECT OBJECT_NAME(dc.parent_object_id), c.name, dc.name
    FROM sys.default_constraints dc
    JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.is_system_named = 1 AND dc.is_ms_shipped = 0;
OPEN cur;
FETCH NEXT FROM cur INTO @tbl, @col, @old;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @new = N'DF_' + @tbl + N'_' + @col;
    SET @fullOld = N'dbo.' + QUOTENAME(@old);
    IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = @new)
        EXEC sp_rename @fullOld, @new, N'OBJECT';
    FETCH NEXT FROM cur INTO @tbl, @col, @old;
END;
CLOSE cur; DEALLOCATE cur;
");

            // Backfill (expand, then backfill): mark past promotional emails converted when the customer bought within 30 days
            // and no later email came before that purchase (last touch, the same rule SalesRepository applies to new sales).
            migrationBuilder.Sql(@"
UPDATE s
SET s.ConvertedReceiptId = x.ReceiptId, s.ConvertedAt = x.CreatedAt, s.ConversionWindowDays = 30
FROM dbo.EmailSends s
CROSS APPLY (
    SELECT TOP (1) r.ReceiptId, r.CreatedAt
    FROM dbo.Receipts r
    WHERE r.CustomerId = s.CustomerId
      AND r.PurchaseDate >= CAST(s.SentAt AS date)
      AND r.PurchaseDate <= DATEADD(day, 30, CAST(s.SentAt AS date))
      AND EXISTS (SELECT 1 FROM dbo.Purchases p WHERE p.ReceiptId = r.ReceiptId AND p.IsVoided = 0)
      AND NOT EXISTS (SELECT 1 FROM dbo.EmailSends s2
                      WHERE s2.CustomerId = s.CustomerId AND s2.TestMode = 0 AND s2.Status = N'Sent'
                        AND s2.SentAt > s.SentAt AND CAST(s2.SentAt AS date) <= r.PurchaseDate)
    ORDER BY r.PurchaseDate, r.ReceiptId
) x
WHERE s.TestMode = 0 AND s.Status = N'Sent' AND s.ConvertedReceiptId IS NULL;");

            migrationBuilder.Sql(@"
DECLARE @d TABLE (t sysname, v nvarchar(400));
INSERT @d VALUES
 (N'RetentionActionEvidence', N'Final round note 6/7: one frozen fact behind a retention action (rule condition with value seen and threshold, or context), written when the action is created and never updated.'),
 (N'EmailSendEvidence', N'Final round note 6/7: why one promotional email was sent (consent, opt-out, cooldown, daily cap, address, offer reason), frozen at send time. One row per EmailSends row.');
DECLARE @t sysname, @v nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT t, v FROM @d;
OPEN c; FETCH NEXT FROM c INTO @t, @v;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.' + @t) AND minor_id = 0 AND name = N'MS_Description')
        EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
    ELSE
        EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
    FETCH NEXT FROM c INTO @t, @v;
END
CLOSE c; DEALLOCATE c;");

            // Evidence is frozen: rows are written with the action or the send and never edited afterwards.
            // Only the FK actions (RuleId set to NULL if a rule is ever removed) may change a row.
            migrationBuilder.Sql(@"
CREATE OR ALTER TRIGGER dbo.TR_RetentionActionEvidence_Frozen ON dbo.RetentionActionEvidence AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(ActionId) OR UPDATE(EvidenceType) OR UPDATE(Metric) OR UPDATE(Operator) OR UPDATE(ObservedValue) OR UPDATE(Threshold)
       OR UPDATE(ThresholdSetting) OR UPDATE(SourceTable) OR UPDATE(SourceId) OR UPDATE(Summary) OR UPDATE(RecordedAt)
        THROW 51007, N'Retention action evidence is a record of why the action was created and cannot be edited.', 1;
END;");
            migrationBuilder.Sql(@"
CREATE OR ALTER TRIGGER dbo.TR_EmailSendEvidence_Frozen ON dbo.EmailSendEvidence AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(SendId) OR UPDATE(CheckedAt) OR UPDATE(ConsentOptIn) OR UPDATE(ConsentAt) OR UPDATE(ConsentSource) OR UPDATE(Unsubscribed)
       OR UPDATE(AddressValid) OR UPDATE(CooldownDays) OR UPDATE(LastPromoAt) OR UPDATE(CooldownPassed) OR UPDATE(SentTodayBefore)
       OR UPDATE(DailyCap) OR UPDATE(Segment) OR UPDATE(TemplateId) OR UPDATE(TemplateReason) OR UPDATE(LastCategory)
       OR UPDATE(CategoryMatch) OR UPDATE(ValueBand) OR UPDATE(LifetimeValue)
        THROW 51008, N'Email send evidence is a record of why the email was sent and cannot be edited.', 1;
END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS dbo.TR_RetentionActionEvidence_Frozen; DROP TRIGGER IF EXISTS dbo.TR_EmailSendEvidence_Frozen;");

            migrationBuilder.DropForeignKey(
                name: "FK_EmailSends_Receipts_ConvertedReceiptId",
                table: "EmailSends");

            migrationBuilder.DropTable(
                name: "EmailSendEvidence");

            migrationBuilder.DropTable(
                name: "RetentionActionEvidence");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TenantSettings_PromoConversionWindowDays",
                table: "TenantSettings");

            migrationBuilder.DropIndex(
                name: "IX_EmailSends_ConvertedReceiptId",
                table: "EmailSends");

            migrationBuilder.DropColumn(
                name: "PromoConversionWindowDays",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "ConversionWindowDays",
                table: "EmailSends");

            migrationBuilder.DropColumn(
                name: "ConvertedAt",
                table: "EmailSends");

            migrationBuilder.DropColumn(
                name: "ConvertedReceiptId",
                table: "EmailSends");
        }
    }
}
