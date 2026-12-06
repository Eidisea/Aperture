using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class ProceduresUseAppTimeCorrection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ProceduresUseAppTime moved the procedures' past times forward 8 hours, taking the database server for UTC.
            // Its clock is UTC+1 (Philippine time minus 7 hours), so those same rows come back 1 hour: the receipts the
            // procedures wrote before they took @Now (S-2026-0001 to S-2026-0010) and the waitlist entries they closed.
            migrationBuilder.Sql(@"
UPDATE p SET p.CreatedAt = DATEADD(hour, -1, p.CreatedAt),
             p.VoidedAt = CASE WHEN p.VoidedAt IS NULL THEN NULL ELSE DATEADD(hour, -1, p.VoidedAt) END
FROM dbo.Purchases p
JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
WHERE p.ProductId IS NOT NULL AND c.Kind <> N'Service' AND p.CreatedAt >= '2026-11-21T16:00:00'
  AND p.ReceiptNo LIKE N'S-2026-%' AND p.ReceiptNo <= N'S-2026-0010';

UPDATE dbo.Inquiries SET WaitlistUpdatedAt = DATEADD(hour, -1, WaitlistUpdatedAt)
WHERE WaitlistStatus = N'Sold' AND CreatedAt >= '2026-11-21T08:00:00'
  AND WaitlistUpdatedAt >= DATEADD(hour, 6, CreatedAt) AND WaitlistUpdatedAt <= DATEADD(hour, 9, CreatedAt);");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
