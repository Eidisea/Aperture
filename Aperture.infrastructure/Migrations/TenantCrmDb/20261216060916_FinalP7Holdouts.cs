using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class FinalP7Holdouts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "PromoHoldoutPercent",
                table: "TenantSettings",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0)
                .Annotation("Relational:DefaultConstraintName", "DF_TenantSettings_PromoHoldoutPercent");

            migrationBuilder.CreateTable(
                name: "PromotionHoldouts",
                columns: table => new
                {
                    HoldoutId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    RuleId = table.Column<int>(type: "int", nullable: true),
                    HeldOutAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_PromotionHoldouts_HeldOutAt"),
                    HeldOutByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Segment = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LifetimeValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ConversionWindowDays = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)30)
                        .Annotation("Relational:DefaultConstraintName", "DF_PromotionHoldouts_ConversionWindowDays"),
                    ConvertedReceiptId = table.Column<int>(type: "int", nullable: true),
                    ConvertedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PromotionHoldouts", x => x.HoldoutId);
                    table.CheckConstraint("CK_PromotionHoldouts_Window", "[ConversionWindowDays] BETWEEN 1 AND 180");
                    table.ForeignKey(
                        name: "FK_PromotionHoldouts_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "CustomerId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PromotionHoldouts_EmailTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "EmailTemplates",
                        principalColumn: "TemplateId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PromotionHoldouts_Receipts_ConvertedReceiptId",
                        column: x => x.ConvertedReceiptId,
                        principalTable: "Receipts",
                        principalColumn: "ReceiptId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_PromotionHoldouts_RetentionRules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "RetentionRules",
                        principalColumn: "RuleId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_PromotionHoldouts_Users_HeldOutByUserId",
                        column: x => x.HeldOutByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_TenantSettings_PromoHoldout",
                table: "TenantSettings",
                sql: "[PromoHoldoutPercent] BETWEEN 0 AND 50");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionHoldouts_ConvertedReceiptId",
                table: "PromotionHoldouts",
                column: "ConvertedReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionHoldouts_CustomerId",
                table: "PromotionHoldouts",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionHoldouts_HeldOutByUserId",
                table: "PromotionHoldouts",
                column: "HeldOutByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionHoldouts_RuleId",
                table: "PromotionHoldouts",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionHoldouts_TemplateId",
                table: "PromotionHoldouts",
                column: "TemplateId");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.PromotionHoldouts') AND minor_id = 0 AND name = N'MS_Description')
    EXEC sys.sp_addextendedproperty @name=N'MS_Description',
        @value=N'Optional control-group holdouts for eligible promotion recipients to measure incremental lift (Note 6, Decision D3=A).',
        @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=N'PromotionHoldouts';
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PromotionHoldouts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TenantSettings_PromoHoldout",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "PromoHoldoutPercent",
                table: "TenantSettings")
                .Annotation("Relational:DefaultConstraintName", "DF_TenantSettings_PromoHoldoutPercent");
        }
    }
}
