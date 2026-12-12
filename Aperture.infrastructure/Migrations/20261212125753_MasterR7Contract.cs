using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MasterR7Contract : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // R7 Precondition guard (D16): never silently truncate CredentialKey
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM dbo.CompanyDatabases WHERE LEN(CredentialKey) > 60)
    THROW 51101, N'R7 contract aborted: CompanyDatabases.CredentialKey has a value longer than 60 characters.', 1;");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Companies_Status",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Companies");

            migrationBuilder.AlterColumn<string>(
                name: "CredentialKey",
                table: "CompanyDatabases",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            // D10a: keep 0 auto-named DF__* defaults after AlterColumn
            migrationBuilder.Sql(@"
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
            migrationBuilder.AlterColumn<string>(
                name: "CredentialKey",
                table: "CompanyDatabases",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(60)",
                oldMaxLength: 60,
                oldDefaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Companies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("EXEC(N'UPDATE dbo.Companies SET IsActive = CASE WHEN Status = N''Active'' THEN 1 ELSE 0 END;');");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Companies_Status",
                table: "Companies",
                sql: "[Status] IN ('Active', 'Suspended')");
        }
    }
}
