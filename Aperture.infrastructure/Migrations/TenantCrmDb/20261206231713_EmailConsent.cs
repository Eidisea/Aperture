using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class EmailConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EmailOptIn",
                table: "Customers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailOptInAt",
                table: "Customers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailOptInBy",
                table: "Customers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailOptInSource",
                table: "Customers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailOptOutAt",
                table: "Customers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UnsubscribeToken",
                table: "Customers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_UnsubscribeToken",
                table: "Customers",
                column: "UnsubscribeToken",
                unique: true,
                filter: "[UnsubscribeToken] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Customers_UnsubscribeToken",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "EmailOptIn",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "EmailOptInAt",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "EmailOptInBy",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "EmailOptInSource",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "EmailOptOutAt",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "UnsubscribeToken",
                table: "Customers");
        }
    }
}
