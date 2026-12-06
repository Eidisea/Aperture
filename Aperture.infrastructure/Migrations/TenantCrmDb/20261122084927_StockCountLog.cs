using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class StockCountLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StockCountLogs",
                columns: table => new
                {
                    StockCountLogId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CountedQty = table.Column<int>(type: "int", nullable: false),
                    PreviousQty = table.Column<int>(type: "int", nullable: false),
                    IsStartingCount = table.Column<bool>(type: "bit", nullable: false),
                    CountedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CountedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CountedByName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockCountLogs", x => x.StockCountLogId);
                    table.CheckConstraint("CK_StockCountLogs_Counted", "[CountedQty] >= 0");
                    table.ForeignKey(
                        name: "FK_StockCountLogs_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockCountLogs_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "ProductId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockCountLogs_BranchId",
                table: "StockCountLogs",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_StockCountLogs_ProductId_BranchId_CountedAt",
                table: "StockCountLogs",
                columns: new[] { "ProductId", "BranchId", "CountedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StockCountLogs");
        }
    }
}
