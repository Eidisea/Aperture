using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TenantCredentialsInMaster : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SqlPasswordEnc",
                table: "CompanyDatabases",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SqlUserId",
                table: "CompanyDatabases",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SqlPasswordEnc",
                table: "CompanyDatabases");

            migrationBuilder.DropColumn(
                name: "SqlUserId",
                table: "CompanyDatabases");
        }
    }
}
