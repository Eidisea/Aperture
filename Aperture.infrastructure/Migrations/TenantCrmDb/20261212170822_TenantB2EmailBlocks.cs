using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class TenantB2EmailBlocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PreviewText",
                table: "EmailTemplates",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EmailBlockTypes",
                columns: table => new
                {
                    BlockTypeId = table.Column<byte>(type: "tinyint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailBlockTypes", x => x.BlockTypeId);
                });

            migrationBuilder.CreateTable(
                name: "EmailImages",
                columns: table => new
                {
                    ImageId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FileName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Width = table.Column<int>(type: "int", nullable: false),
                    Height = table.Column<int>(type: "int", nullable: false),
                    SizeBytes = table.Column<int>(type: "int", nullable: false),
                    Bytes = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())"),
                    UploadedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailImages", x => x.ImageId);
                    table.CheckConstraint("CK_EmailImages_ContentType", "[ContentType] IN (N'image/jpeg', N'image/png')");
                    table.CheckConstraint("CK_EmailImages_Dimensions", "[Width] > 0 AND [Height] > 0");
                    table.CheckConstraint("CK_EmailImages_SizeBytes", "[SizeBytes] > 0 AND [SizeBytes] <= 409600");
                    table.ForeignKey(
                        name: "FK_EmailImages_Users_UploadedByUserId",
                        column: x => x.UploadedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmailTemplateBlocks",
                columns: table => new
                {
                    BlockId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    BlockTypeId = table.Column<byte>(type: "tinyint", nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ImageId = table.Column<int>(type: "int", nullable: true),
                    AltText = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    LinkUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailTemplateBlocks", x => x.BlockId);
                    table.CheckConstraint("CK_EmailTemplateBlocks_ButtonFields", "[BlockTypeId] <> 5 OR ([Text] IS NOT NULL AND LEN(LTRIM(RTRIM([Text]))) > 0 AND [LinkUrl] LIKE N'https://%')");
                    table.CheckConstraint("CK_EmailTemplateBlocks_ImageFields", "[BlockTypeId] NOT IN (1, 4) OR ([ImageId] IS NOT NULL AND [AltText] IS NOT NULL AND LEN(LTRIM(RTRIM([AltText]))) > 0)");
                    table.ForeignKey(
                        name: "FK_EmailTemplateBlocks_EmailBlockTypes_BlockTypeId",
                        column: x => x.BlockTypeId,
                        principalTable: "EmailBlockTypes",
                        principalColumn: "BlockTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmailTemplateBlocks_EmailImages_ImageId",
                        column: x => x.ImageId,
                        principalTable: "EmailImages",
                        principalColumn: "ImageId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmailTemplateBlocks_EmailTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "EmailTemplates",
                        principalColumn: "TemplateId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "EmailBlockTypes",
                columns: new[] { "BlockTypeId", "Name" },
                values: new object[,]
                {
                    { (byte)1, "Header image" },
                    { (byte)2, "Heading" },
                    { (byte)3, "Text" },
                    { (byte)4, "Image" },
                    { (byte)5, "Button" },
                    { (byte)6, "Divider" }
                });

            migrationBuilder.CreateIndex(
                name: "UQ_EmailBlockTypes_Name",
                table: "EmailBlockTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmailImages_UploadedByUserId",
                table: "EmailImages",
                column: "UploadedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_EmailTemplateBlocks_BlockTypeId",
                table: "EmailTemplateBlocks",
                column: "BlockTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_EmailTemplateBlocks_ImageId",
                table: "EmailTemplateBlocks",
                column: "ImageId");

            migrationBuilder.CreateIndex(
                name: "UX_EmailTemplateBlocks_TemplateId_SortOrder",
                table: "EmailTemplateBlocks",
                columns: new[] { "TemplateId", "SortOrder" },
                unique: true);

            // D10a: Rename any system-generated DF__* default constraints to deterministic DF_<Table>_<Column>.
            migrationBuilder.Sql(@"
DECLARE @sql nvarchar(max) = N'';
SELECT @sql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + col.name + N''', N''OBJECT'';' + CHAR(10)
FROM sys.default_constraints dc
JOIN sys.tables t ON t.object_id = dc.parent_object_id
JOIN sys.columns col ON col.object_id = dc.parent_object_id AND col.column_id = dc.parent_column_id
WHERE dc.name LIKE N'DF[_][_]%' AND t.name NOT LIKE N'[_][_]%';
IF LEN(@sql) > 0 EXEC sp_executesql @sql;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmailTemplateBlocks");

            migrationBuilder.DropTable(
                name: "EmailBlockTypes");

            migrationBuilder.DropTable(
                name: "EmailImages");

            migrationBuilder.DropColumn(
                name: "PreviewText",
                table: "EmailTemplates");
        }
    }
}
