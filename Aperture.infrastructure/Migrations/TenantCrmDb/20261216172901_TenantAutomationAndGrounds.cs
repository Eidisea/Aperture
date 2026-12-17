using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class TenantAutomationAndGrounds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AutoRetentionEnabled",
                table: "TenantSettings",
                type: "bit",
                nullable: false,
                defaultValue: false)
                .Annotation("Relational:DefaultConstraintName", "DF_TenantSettings_AutoRetentionEnabled");

            migrationBuilder.AddColumn<byte>(
                name: "AutoRetentionRunHour",
                table: "TenantSettings",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)8)
                .Annotation("Relational:DefaultConstraintName", "DF_TenantSettings_AutoRetentionRunHour");

            migrationBuilder.AddColumn<int>(
                name: "AutoSendTemplateId",
                table: "RetentionRules",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "BlockIfOpenComplaint",
                table: "RetentionRules",
                type: "bit",
                nullable: false,
                defaultValue: true)
                .Annotation("Relational:DefaultConstraintName", "DF_RetentionRules_BlockIfOpenComplaint");

            migrationBuilder.AddColumn<string>(
                name: "ExecutionMode",
                table: "RetentionRules",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Manual")
                .Annotation("Relational:DefaultConstraintName", "DF_RetentionRules_ExecutionMode");

            migrationBuilder.AddColumn<decimal>(
                name: "MinLifetimeValue",
                table: "RetentionRules",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RetentionAutomationRuns",
                columns: table => new
                {
                    RunId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_RetentionAutomationRuns_StartedAt"),
                    FinishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TriggerKind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RulesEvaluated = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                        .Annotation("Relational:DefaultConstraintName", "DF_RetentionAutomationRuns_RulesEvaluated"),
                    ActionsQueued = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                        .Annotation("Relational:DefaultConstraintName", "DF_RetentionAutomationRuns_ActionsQueued"),
                    EmailsAutoSent = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                        .Annotation("Relational:DefaultConstraintName", "DF_RetentionAutomationRuns_EmailsAutoSent"),
                    HoldoutsAssigned = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                        .Annotation("Relational:DefaultConstraintName", "DF_RetentionAutomationRuns_HoldoutsAssigned"),
                    SkippedCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                        .Annotation("Relational:DefaultConstraintName", "DF_RetentionAutomationRuns_SkippedCount"),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetentionAutomationRuns", x => x.RunId);
                    table.CheckConstraint("CK_RetentionAutomationRuns_Status", "[Status] IN (N'Running', N'Completed', N'Halted', N'Failed')");
                    table.CheckConstraint("CK_RetentionAutomationRuns_TriggerKind", "[TriggerKind] IN (N'Scheduled', N'ManualRun')");
                });

            migrationBuilder.UpdateData(
                table: "TenantSettings",
                keyColumn: "SettingsId",
                keyValue: 1,
                column: "AutoRetentionRunHour",
                value: (byte)8);

            migrationBuilder.AddCheckConstraint(
                name: "CK_TenantSettings_AutoRetentionRunHour",
                table: "TenantSettings",
                sql: "[AutoRetentionRunHour] BETWEEN 0 AND 23");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionRules_AutoSendTemplateId",
                table: "RetentionRules",
                column: "AutoSendTemplateId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RetentionRules_ExecutionMode",
                table: "RetentionRules",
                sql: "[ExecutionMode] IN (N'Manual', N'AutoQueue', N'Autonomous')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RetentionRules_MinLifetimeValue",
                table: "RetentionRules",
                sql: "[MinLifetimeValue] IS NULL OR [MinLifetimeValue] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionAutomationRuns_StartedAt",
                table: "RetentionAutomationRuns",
                column: "StartedAt");

            migrationBuilder.AddForeignKey(
                name: "FK_RetentionRules_EmailTemplates_AutoSendTemplateId",
                table: "RetentionRules",
                column: "AutoSendTemplateId",
                principalTable: "EmailTemplates",
                principalColumn: "TemplateId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(@"
DECLARE @v nvarchar(400) = N'Audit log of scheduled and on-demand autonomous/auto-queue retention engine runs (counts queued, auto-sent, held out, skipped, and halt reason).';
IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.RetentionAutomationRuns') AND minor_id = 0 AND name = N'MS_Description')
    EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=N'RetentionAutomationRuns';
ELSE
    EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=N'RetentionAutomationRuns';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RetentionRules_EmailTemplates_AutoSendTemplateId",
                table: "RetentionRules");

            migrationBuilder.DropTable(
                name: "RetentionAutomationRuns");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TenantSettings_AutoRetentionRunHour",
                table: "TenantSettings");

            migrationBuilder.DropIndex(
                name: "IX_RetentionRules_AutoSendTemplateId",
                table: "RetentionRules");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RetentionRules_ExecutionMode",
                table: "RetentionRules");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RetentionRules_MinLifetimeValue",
                table: "RetentionRules");

            migrationBuilder.DropColumn(
                name: "AutoRetentionEnabled",
                table: "TenantSettings")
                .Annotation("Relational:DefaultConstraintName", "DF_TenantSettings_AutoRetentionEnabled");

            migrationBuilder.DropColumn(
                name: "AutoRetentionRunHour",
                table: "TenantSettings")
                .Annotation("Relational:DefaultConstraintName", "DF_TenantSettings_AutoRetentionRunHour");

            migrationBuilder.DropColumn(
                name: "AutoSendTemplateId",
                table: "RetentionRules");

            migrationBuilder.DropColumn(
                name: "BlockIfOpenComplaint",
                table: "RetentionRules")
                .Annotation("Relational:DefaultConstraintName", "DF_RetentionRules_BlockIfOpenComplaint");

            migrationBuilder.DropColumn(
                name: "ExecutionMode",
                table: "RetentionRules")
                .Annotation("Relational:DefaultConstraintName", "DF_RetentionRules_ExecutionMode");

            migrationBuilder.DropColumn(
                name: "MinLifetimeValue",
                table: "RetentionRules");
        }
    }
}
