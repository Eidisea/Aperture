using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class IsSyncedColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ClientRowId",
                table: "StockCountLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "StockCountLogs",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SyncedAt",
                table: "StockCountLogs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClientRowId",
                table: "StatusChanges",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "StatusChanges",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SyncedAt",
                table: "StatusChanges",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClientRowId",
                table: "RetentionActions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "RetentionActions",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SyncedAt",
                table: "RetentionActions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClientRowId",
                table: "Purchases",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "Purchases",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SyncedAt",
                table: "Purchases",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClientRowId",
                table: "Inquiries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "Inquiries",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SyncedAt",
                table: "Inquiries",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClientRowId",
                table: "Feedback",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "Feedback",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SyncedAt",
                table: "Feedback",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClientRowId",
                table: "Customers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "Customers",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SyncedAt",
                table: "Customers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClientRowId",
                table: "CustomerFieldValues",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "CustomerFieldValues",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SyncedAt",
                table: "CustomerFieldValues",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClientRowId",
                table: "Complaints",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "Complaints",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SyncedAt",
                table: "Complaints",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_StockCountLogs_ClientRowId",
                table: "StockCountLogs",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_StatusChanges_ClientRowId",
                table: "StatusChanges",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_RetentionActions_ClientRowId",
                table: "RetentionActions",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Purchases_ClientRowId",
                table: "Purchases",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Inquiries_ClientRowId",
                table: "Inquiries",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Feedback_ClientRowId",
                table: "Feedback",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Customers_ClientRowId",
                table: "Customers",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_CustomerFieldValues_ClientRowId",
                table: "CustomerFieldValues",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Complaints_ClientRowId",
                table: "Complaints",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_StockCountLogs_ClientRowId",
                table: "StockCountLogs");

            migrationBuilder.DropIndex(
                name: "UX_StatusChanges_ClientRowId",
                table: "StatusChanges");

            migrationBuilder.DropIndex(
                name: "UX_RetentionActions_ClientRowId",
                table: "RetentionActions");

            migrationBuilder.DropIndex(
                name: "UX_Purchases_ClientRowId",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "UX_Inquiries_ClientRowId",
                table: "Inquiries");

            migrationBuilder.DropIndex(
                name: "UX_Feedback_ClientRowId",
                table: "Feedback");

            migrationBuilder.DropIndex(
                name: "UX_Customers_ClientRowId",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "UX_CustomerFieldValues_ClientRowId",
                table: "CustomerFieldValues");

            migrationBuilder.DropIndex(
                name: "UX_Complaints_ClientRowId",
                table: "Complaints");

            migrationBuilder.DropColumn(
                name: "ClientRowId",
                table: "StockCountLogs");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "StockCountLogs");

            migrationBuilder.DropColumn(
                name: "SyncedAt",
                table: "StockCountLogs");

            migrationBuilder.DropColumn(
                name: "ClientRowId",
                table: "StatusChanges");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "StatusChanges");

            migrationBuilder.DropColumn(
                name: "SyncedAt",
                table: "StatusChanges");

            migrationBuilder.DropColumn(
                name: "ClientRowId",
                table: "RetentionActions");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "RetentionActions");

            migrationBuilder.DropColumn(
                name: "SyncedAt",
                table: "RetentionActions");

            migrationBuilder.DropColumn(
                name: "ClientRowId",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "SyncedAt",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "ClientRowId",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "SyncedAt",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "ClientRowId",
                table: "Feedback");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "Feedback");

            migrationBuilder.DropColumn(
                name: "SyncedAt",
                table: "Feedback");

            migrationBuilder.DropColumn(
                name: "ClientRowId",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "SyncedAt",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "ClientRowId",
                table: "CustomerFieldValues");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "CustomerFieldValues");

            migrationBuilder.DropColumn(
                name: "SyncedAt",
                table: "CustomerFieldValues");

            migrationBuilder.DropColumn(
                name: "ClientRowId",
                table: "Complaints");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "Complaints");

            migrationBuilder.DropColumn(
                name: "SyncedAt",
                table: "Complaints");
        }
    }
}
