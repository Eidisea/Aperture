using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Aperture.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPlansAndSubscriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PlanCode",
                table: "Companies",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "BASIC");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Companies",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Active");

            migrationBuilder.AddColumn<DateTime>(
                name: "SubscriptionEnd",
                table: "Companies",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "SubscriptionStart",
                table: "Companies",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateTable(
                name: "Plans",
                columns: table => new
                {
                    PlanCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PlanName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MonthlyFee = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Plans", x => x.PlanCode);
                });

            migrationBuilder.InsertData(
                table: "Plans",
                columns: new[] { "PlanCode", "MonthlyFee", "PlanName" },
                values: new object[,]
                {
                    { "BASIC", 1499m, "Basic" },
                    { "PREMIUM", 5999m, "Premium" },
                    { "STANDARD", 2999m, "Standard" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Companies_PlanCode",
                table: "Companies",
                column: "PlanCode");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Companies_Status",
                table: "Companies",
                sql: "[Status] IN ('Active', 'Suspended')");

            migrationBuilder.AddForeignKey(
                name: "FK_Companies_Plans_PlanCode",
                table: "Companies",
                column: "PlanCode",
                principalTable: "Plans",
                principalColumn: "PlanCode",
                onDelete: ReferentialAction.Restrict);

            // Existing companies: give each its plan and a one-year subscription from today.
            migrationBuilder.Sql(@"
UPDATE dbo.Companies SET SubscriptionStart = CAST(GETDATE() AS date),
                         SubscriptionEnd   = DATEADD(YEAR, 1, CAST(GETDATE() AS date));
UPDATE dbo.Companies SET PlanCode = 'BASIC'    WHERE CompanyCode = 'COMP001';
UPDATE dbo.Companies SET PlanCode = 'STANDARD' WHERE CompanyCode = 'COMP002';
UPDATE dbo.Companies SET PlanCode = 'PREMIUM'  WHERE CompanyCode = 'COMP003';
UPDATE dbo.Companies SET CompanyName = N'Shutter Corner'          WHERE CompanyCode = 'COMP001';
UPDATE dbo.Companies SET CompanyName = N'Lens & Light'            WHERE CompanyCode = 'COMP002';
UPDATE dbo.Companies SET CompanyName = N'Aperture Digital Cameras' WHERE CompanyCode = 'COMP003';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Companies_Plans_PlanCode",
                table: "Companies");

            migrationBuilder.DropTable(
                name: "Plans");

            migrationBuilder.DropIndex(
                name: "IX_Companies_PlanCode",
                table: "Companies");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Companies_Status",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "PlanCode",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "SubscriptionEnd",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "SubscriptionStart",
                table: "Companies");
        }
    }
}
