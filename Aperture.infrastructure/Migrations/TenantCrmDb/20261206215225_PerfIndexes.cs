using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class PerfIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Purchases_CustomerId_IsVoided",
                table: "Purchases");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_OutcomeAt",
                table: "RetentionActions",
                column: "OutcomeAt");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_CustomerId_IsVoided",
                table: "Purchases",
                columns: new[] { "CustomerId", "IsVoided" })
                .Annotation("SqlServer:Include", new[] { "Amount", "PurchaseDate", "ReceiptNo" });

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_CreatedAt",
                table: "Inquiries",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Feedback_CreatedAt",
                table: "Feedback",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_CreatedAt",
                table: "Customers",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Complaints_CreatedAt",
                table: "Complaints",
                column: "CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RetentionActions_OutcomeAt",
                table: "RetentionActions");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_CustomerId_IsVoided",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Inquiries_CreatedAt",
                table: "Inquiries");

            migrationBuilder.DropIndex(
                name: "IX_Feedback_CreatedAt",
                table: "Feedback");

            migrationBuilder.DropIndex(
                name: "IX_Customers_CreatedAt",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "IX_Complaints_CreatedAt",
                table: "Complaints");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_CustomerId_IsVoided",
                table: "Purchases",
                columns: new[] { "CustomerId", "IsVoided" });
        }
    }
}
