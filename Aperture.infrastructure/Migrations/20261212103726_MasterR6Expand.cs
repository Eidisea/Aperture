using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Aperture.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MasterR6Expand : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CompanyDatabases_CompanyId",
                table: "CompanyDatabases");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Companies",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.CreateTable(
                name: "CompanyStatuses",
                columns: table => new
                {
                    StatusCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyStatuses", x => x.StatusCode);
                });

            migrationBuilder.InsertData(
                table: "CompanyStatuses",
                columns: new[] { "StatusCode", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Active", "Active", (short)1 },
                    { "Suspended", "Suspended", (short)2 }
                });

            // D16 (user-approved): remove stray duplicate active row 3 (CompanyId=1 -> db79622, empty CredentialKey)
            // after table backup, before enforcing UQ_CompanyDatabases_ActiveCompany.
            migrationBuilder.Sql(@"
DELETE FROM dbo.CompanyDatabases
WHERE CompanyDatabaseId = 3 AND CompanyId = 1 AND DatabaseName = N'db79622' AND CredentialKey = N'';");

            migrationBuilder.CreateIndex(
                name: "UQ_CompanyDatabases_ActiveCompany",
                table: "CompanyDatabases",
                column: "CompanyId",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CompanyDatabases_Encrypted",
                table: "CompanyDatabases",
                sql: "[SqlPasswordEnc] IS NULL OR [SqlPasswordEnc] LIKE N'v1:%'");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_Status",
                table: "Companies",
                column: "Status");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Companies_SubscriptionDates",
                table: "Companies",
                sql: "[SubscriptionEnd] >= [SubscriptionStart]");

            migrationBuilder.AddForeignKey(
                name: "FK_Companies_CompanyStatuses_Status",
                table: "Companies",
                column: "Status",
                principalTable: "CompanyStatuses",
                principalColumn: "StatusCode",
                onDelete: ReferentialAction.Restrict);

            // D11: drop EF sentinel '0001-01-01' defaults on Companies.SubscriptionStart/SubscriptionEnd.
            // D10a: rename auto-generated DF__* defaults to DF_<Table>_<Column>.
            migrationBuilder.Sql(@"
DECLARE @dropSql nvarchar(max) = N'';
SELECT @dropSql += N'ALTER TABLE dbo.Companies DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';' + CHAR(10)
FROM sys.default_constraints dc
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Companies')
  AND c.name IN (N'SubscriptionStart', N'SubscriptionEnd');
IF LEN(@dropSql) > 0 EXEC sp_executesql @dropSql;

DECLARE @renSql nvarchar(max) = N'';
SELECT @renSql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + c.name + N''', N''OBJECT'';' + CHAR(10)
FROM sys.default_constraints dc
JOIN sys.tables t ON t.object_id = dc.parent_object_id
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.name LIKE N'DF[_][_]%'
  AND t.name NOT LIKE N'[_][_]%';
IF LEN(@renSql) > 0 EXEC sp_executesql @renSql;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Companies_CompanyStatuses_Status",
                table: "Companies");

            migrationBuilder.DropTable(
                name: "CompanyStatuses");

            migrationBuilder.DropIndex(
                name: "UQ_CompanyDatabases_ActiveCompany",
                table: "CompanyDatabases");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CompanyDatabases_Encrypted",
                table: "CompanyDatabases");

            migrationBuilder.DropIndex(
                name: "IX_Companies_Status",
                table: "Companies");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Companies_SubscriptionDates",
                table: "Companies");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Companies",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyDatabases_CompanyId",
                table: "CompanyDatabases",
                column: "CompanyId");
        }
    }
}
