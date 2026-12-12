using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class TenantB1Messaging : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConversationKinds",
                columns: table => new
                {
                    KindId = table.Column<byte>(type: "tinyint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationKinds", x => x.KindId);
                });

            migrationBuilder.CreateTable(
                name: "NotificationKinds",
                columns: table => new
                {
                    KindId = table.Column<byte>(type: "tinyint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationKinds", x => x.KindId);
                });

            migrationBuilder.CreateTable(
                name: "Conversations",
                columns: table => new
                {
                    ConversationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KindId = table.Column<byte>(type: "tinyint", nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Conversations", x => x.ConversationId);
                    table.CheckConstraint("CK_Conversations_KindBranch", "([KindId]=(1) AND [BranchId] IS NOT NULL OR [KindId]=(2) AND [BranchId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_Conversations_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Conversations_ConversationKinds_KindId",
                        column: x => x.KindId,
                        principalTable: "ConversationKinds",
                        principalColumn: "KindId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ConversationMembers",
                columns: table => new
                {
                    ConversationId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    LastReadMessageId = table.Column<int>(type: "int", nullable: true),
                    JoinedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationMembers", x => new { x.ConversationId, x.UserId });
                    table.ForeignKey(
                        name: "FK_ConversationMembers_Conversations_ConversationId",
                        column: x => x.ConversationId,
                        principalTable: "Conversations",
                        principalColumn: "ConversationId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ConversationMembers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffMessages",
                columns: table => new
                {
                    MessageId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConversationId = table.Column<int>(type: "int", nullable: false),
                    SenderUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: true),
                    ComplaintId = table.Column<int>(type: "int", nullable: true),
                    InquiryId = table.Column<int>(type: "int", nullable: true),
                    ItemId = table.Column<int>(type: "int", nullable: true),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffMessages", x => x.MessageId);
                    table.CheckConstraint("CK_StaffMessages_AtMostOneLink", "(CASE WHEN [CustomerId] IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN [ComplaintId] IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN [InquiryId] IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN [ItemId] IS NOT NULL THEN 1 ELSE 0 END) <= 1");
                    table.CheckConstraint("CK_StaffMessages_BodyNotBlank", "LEN(LTRIM(RTRIM([Body]))) > 0");
                    table.ForeignKey(
                        name: "FK_StaffMessages_Complaints_ComplaintId",
                        column: x => x.ComplaintId,
                        principalTable: "Complaints",
                        principalColumn: "ComplaintId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffMessages_Conversations_ConversationId",
                        column: x => x.ConversationId,
                        principalTable: "Conversations",
                        principalColumn: "ConversationId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffMessages_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "CustomerId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffMessages_Inquiries_InquiryId",
                        column: x => x.InquiryId,
                        principalTable: "Inquiries",
                        principalColumn: "InquiryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffMessages_Products_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Products",
                        principalColumn: "ProductId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffMessages_Users_SenderUserId",
                        column: x => x.SenderUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MessageMentions",
                columns: table => new
                {
                    MessageId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MessageMentions", x => new { x.MessageId, x.UserId });
                    table.ForeignKey(
                        name: "FK_MessageMentions_StaffMessages_MessageId",
                        column: x => x.MessageId,
                        principalTable: "StaffMessages",
                        principalColumn: "MessageId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MessageMentions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    NotificationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    KindId = table.Column<byte>(type: "tinyint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MessageId = table.Column<int>(type: "int", nullable: true),
                    CustomerId = table.Column<int>(type: "int", nullable: true),
                    ComplaintId = table.Column<int>(type: "int", nullable: true),
                    InquiryId = table.Column<int>(type: "int", nullable: true),
                    ItemId = table.Column<int>(type: "int", nullable: true),
                    ActionId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())"),
                    ReadAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NoticeDay = table.Column<DateTime>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.NotificationId);
                    table.CheckConstraint("CK_Notifications_TitleNotBlank", "LEN(LTRIM(RTRIM([Title]))) > 0");
                    table.ForeignKey(
                        name: "FK_Notifications_Complaints_ComplaintId",
                        column: x => x.ComplaintId,
                        principalTable: "Complaints",
                        principalColumn: "ComplaintId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "CustomerId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_Inquiries_InquiryId",
                        column: x => x.InquiryId,
                        principalTable: "Inquiries",
                        principalColumn: "InquiryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_NotificationKinds_KindId",
                        column: x => x.KindId,
                        principalTable: "NotificationKinds",
                        principalColumn: "KindId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_Products_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Products",
                        principalColumn: "ProductId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_RetentionActions_ActionId",
                        column: x => x.ActionId,
                        principalTable: "RetentionActions",
                        principalColumn: "ActionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_StaffMessages_MessageId",
                        column: x => x.MessageId,
                        principalTable: "StaffMessages",
                        principalColumn: "MessageId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ConversationKinds",
                columns: new[] { "KindId", "Name" },
                values: new object[,]
                {
                    { (byte)1, "Branch team" },
                    { (byte)2, "Direct" }
                });

            migrationBuilder.InsertData(
                table: "NotificationKinds",
                columns: new[] { "KindId", "Name" },
                values: new object[,]
                {
                    { (byte)1, "Mention" },
                    { (byte)2, "Direct message" },
                    { (byte)3, "Back in stock" },
                    { (byte)4, "Complaint near limit" },
                    { (byte)5, "Complaint past limit" },
                    { (byte)6, "Retention action due" },
                    { (byte)7, "Assigned to you" }
                });

            migrationBuilder.CreateIndex(
                name: "UQ_ConversationKinds_Name",
                table: "ConversationKinds",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConversationMembers_UserId",
                table: "ConversationMembers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_KindId",
                table: "Conversations",
                column: "KindId");

            migrationBuilder.CreateIndex(
                name: "UX_Conversations_BranchTeam",
                table: "Conversations",
                column: "BranchId",
                unique: true,
                filter: "[KindId] = 1 AND [BranchId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MessageMentions_UserId",
                table: "MessageMentions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UQ_NotificationKinds_Name",
                table: "NotificationKinds",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ActionId",
                table: "Notifications",
                column: "ActionId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ComplaintId",
                table: "Notifications",
                column: "ComplaintId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_CustomerId",
                table: "Notifications",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_InquiryId",
                table: "Notifications",
                column: "InquiryId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ItemId",
                table: "Notifications",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_KindId",
                table: "Notifications",
                column: "KindId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_MessageId",
                table: "Notifications",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_NotificationId",
                table: "Notifications",
                columns: new[] { "UserId", "NotificationId" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_Unread",
                table: "Notifications",
                column: "UserId",
                filter: "[ReadAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Notifications_Daily_Action",
                table: "Notifications",
                columns: new[] { "UserId", "KindId", "ActionId", "NoticeDay" },
                unique: true,
                filter: "[ActionId] IS NOT NULL AND [NoticeDay] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Notifications_Daily_Complaint",
                table: "Notifications",
                columns: new[] { "UserId", "KindId", "ComplaintId", "NoticeDay" },
                unique: true,
                filter: "[ComplaintId] IS NOT NULL AND [NoticeDay] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Notifications_Daily_Item",
                table: "Notifications",
                columns: new[] { "UserId", "KindId", "ItemId", "NoticeDay" },
                unique: true,
                filter: "[ItemId] IS NOT NULL AND [NoticeDay] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StaffMessages_ComplaintId",
                table: "StaffMessages",
                column: "ComplaintId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffMessages_ConversationId_MessageId",
                table: "StaffMessages",
                columns: new[] { "ConversationId", "MessageId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffMessages_CustomerId",
                table: "StaffMessages",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffMessages_InquiryId",
                table: "StaffMessages",
                column: "InquiryId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffMessages_ItemId",
                table: "StaffMessages",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffMessages_SenderUserId",
                table: "StaffMessages",
                column: "SenderUserId");

            // B1: Ensure one Branch team conversation per active branch and add active store users as members.
            migrationBuilder.Sql(@"
INSERT INTO dbo.Conversations (KindId, BranchId, CreatedAt)
SELECT 1, b.BranchId, DATEADD(HOUR, 8, SYSUTCDATETIME())
FROM dbo.Branches b
WHERE b.IsActive = 1
  AND NOT EXISTS (SELECT 1 FROM dbo.Conversations c WHERE c.KindId = 1 AND c.BranchId = b.BranchId);

INSERT INTO dbo.ConversationMembers (ConversationId, UserId, JoinedAt)
SELECT c.ConversationId, u.UserId, DATEADD(HOUR, 8, SYSUTCDATETIME())
FROM dbo.Users u
JOIN dbo.Conversations c ON c.KindId = 1 AND c.BranchId = u.BranchId
WHERE u.IsActive = 1 AND u.Role IN (N'Staff', N'Manager', N'AdminClient')
  AND NOT EXISTS (SELECT 1 FROM dbo.ConversationMembers cm WHERE cm.ConversationId = c.ConversationId AND cm.UserId = u.UserId);

-- D10a: Rename any system-generated DF__* default constraints to deterministic DF_<Table>_<Column>.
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
                name: "ConversationMembers");

            migrationBuilder.DropTable(
                name: "MessageMentions");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "NotificationKinds");

            migrationBuilder.DropTable(
                name: "StaffMessages");

            migrationBuilder.DropTable(
                name: "Conversations");

            migrationBuilder.DropTable(
                name: "ConversationKinds");
        }
    }
}
