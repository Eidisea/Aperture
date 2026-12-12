using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class RetentionEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PromoCooldownDays",
                table: "TenantSettings",
                type: "int",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<int>(
                name: "PromoDailyCap",
                table: "TenantSettings",
                type: "int",
                nullable: false,
                defaultValue: 100);

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "RetentionActionTypes",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EmailSends",
                columns: table => new
                {
                    SendId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActionId = table.Column<int>(type: "int", nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    ToAddress = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    IntendedAddress = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", maxLength: 6000, nullable: false),
                    GmailMessageId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Error = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TestMode = table.Column<bool>(type: "bit", nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SentByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SentByName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Attempts = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailSends", x => x.SendId);
                    table.CheckConstraint("CK_EmailSends_Status", "[Status] IN (N'Sending', N'Sent', N'Failed')");
                    table.ForeignKey(
                        name: "FK_EmailSends_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "CustomerId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmailSends_RetentionActions_ActionId",
                        column: x => x.ActionId,
                        principalTable: "RetentionActions",
                        principalColumn: "ActionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmailTemplates",
                columns: table => new
                {
                    TemplateId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailTemplates", x => x.TemplateId);
                });

            migrationBuilder.CreateTable(
                name: "GmailConnections",
                columns: table => new
                {
                    ConnectionId = table.Column<int>(type: "int", nullable: false),
                    RefreshTokenEnc = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    ConnectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConnectedByName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    LastError = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    LastErrorAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GmailConnections", x => x.ConnectionId);
                    table.CheckConstraint("CK_GmailConnections_Encrypted", "[RefreshTokenEnc] LIKE N'v1:%'");
                    table.CheckConstraint("CK_GmailConnections_SingleRow", "[ConnectionId] = 1");
                    table.CheckConstraint("CK_GmailConnections_Status", "[Status] IN (N'Connected', N'Expired')");
                });

            migrationBuilder.UpdateData(
                table: "RetentionActionTypes",
                keyColumn: "ActionTypeId",
                keyValue: 1,
                column: "Code",
                value: null);

            migrationBuilder.UpdateData(
                table: "RetentionActionTypes",
                keyColumn: "ActionTypeId",
                keyValue: 2,
                column: "Code",
                value: null);

            migrationBuilder.UpdateData(
                table: "RetentionActionTypes",
                keyColumn: "ActionTypeId",
                keyValue: 3,
                column: "Code",
                value: null);

            migrationBuilder.UpdateData(
                table: "RetentionActionTypes",
                keyColumn: "ActionTypeId",
                keyValue: 4,
                column: "Code",
                value: null);

            migrationBuilder.UpdateData(
                table: "RetentionActionTypes",
                keyColumn: "ActionTypeId",
                keyValue: 5,
                column: "Code",
                value: null);

            migrationBuilder.UpdateData(
                table: "RetentionActionTypes",
                keyColumn: "ActionTypeId",
                keyValue: 6,
                column: "Code",
                value: null);

            migrationBuilder.UpdateData(
                table: "TenantSettings",
                keyColumn: "SettingsId",
                keyValue: 1,
                columns: new[] { "PromoCooldownDays", "PromoDailyCap" },
                values: new object[] { 30, 100 });

            migrationBuilder.AddCheckConstraint(
                name: "CK_TenantSettings_Promo",
                table: "TenantSettings",
                sql: "[PromoCooldownDays] BETWEEN 7 AND 365 AND [PromoDailyCap] BETWEEN 1 AND 400");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActionTypes_Code",
                table: "RetentionActionTypes",
                column: "Code",
                unique: true,
                filter: "[Code] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EmailSends_ActionId",
                table: "EmailSends",
                column: "ActionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmailSends_CustomerId_SentAt",
                table: "EmailSends",
                columns: new[] { "CustomerId", "SentAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EmailSends_Status_SentAt",
                table: "EmailSends",
                columns: new[] { "Status", "SentAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EmailTemplates_Name",
                table: "EmailTemplates",
                column: "Name",
                unique: true);
            // The "Email offer" type, found by its code (D7). A store that already made a type with that name keeps it and gets the code.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM dbo.RetentionActionTypes WHERE Name = N'Email offer')
    UPDATE dbo.RetentionActionTypes SET Code = N'EMAIL_OFFER', IsActive = 1 WHERE Name = N'Email offer';
ELSE
    INSERT dbo.RetentionActionTypes (Name, SortOrder, IsActive, Code)
    SELECT N'Email offer', ISNULL(MAX(SortOrder), 0) + 1, 1, N'EMAIL_OFFER' FROM dbo.RetentionActionTypes;");

            // One starter template the Admin Client can edit or replace in Store settings.
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM dbo.EmailTemplates)
    INSERT dbo.EmailTemplates (Name, Subject, Body, SortOrder, IsActive) VALUES (N'We miss you',
        N'{FirstName}, a little something from {StoreName}',
        N'Hi {FirstName},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        N'It has been a while since your last visit. As thanks for choosing us for your {LastCategory}, here is an offer for your next one: show voucher {VoucherCode} at the counter until {ValidUntil}.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        N'See you soon,' + CHAR(13) + CHAR(10) + N'{StoreName}', 1, 1);");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DELETE FROM dbo.RetentionActionTypes WHERE Code = N'EMAIL_OFFER'
    AND NOT EXISTS (SELECT 1 FROM dbo.RetentionActions a WHERE a.ActionTypeId = dbo.RetentionActionTypes.ActionTypeId);");

            migrationBuilder.DropTable(
                name: "EmailSends");

            migrationBuilder.DropTable(
                name: "EmailTemplates");

            migrationBuilder.DropTable(
                name: "GmailConnections");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TenantSettings_Promo",
                table: "TenantSettings");

            migrationBuilder.DropIndex(
                name: "IX_RetentionActionTypes_Code",
                table: "RetentionActionTypes");

            migrationBuilder.DropColumn(
                name: "PromoCooldownDays",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "PromoDailyCap",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "RetentionActionTypes");
        }
    }
}
