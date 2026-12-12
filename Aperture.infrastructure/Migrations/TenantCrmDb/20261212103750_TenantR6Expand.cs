using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class TenantR6Expand : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "CountedAt",
                table: "StockCountLogs",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())",
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "RetentionActions",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "SYSDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "OutcomeByUserId",
                table: "RetentionActions",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Purchases",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "SYSDATETIME()");

            migrationBuilder.AddColumn<int>(
                name: "ReceiptId",
                table: "Purchases",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Products",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())",
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LastUpdatedAt",
                table: "Inventories",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())",
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Inquiries",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "SYSDATETIME()");

            migrationBuilder.AddColumn<int>(
                name: "ConvertedReceiptId",
                table: "Inquiries",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConnectedByUserId",
                table: "GmailConnections",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Feedback",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "SYSDATETIME()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Customers",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())",
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddColumn<string>(
                name: "EmailOptInByUserId",
                table: "Customers",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Complaints",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "SYSDATETIME()");

            migrationBuilder.AddColumn<int>(
                name: "ReceiptId",
                table: "Complaints",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CategoryKinds",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoryKinds", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "ComplaintPriorities",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComplaintPriorities", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "ComplaintStatuses",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComplaintStatuses", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "CustomFieldOptions",
                columns: table => new
                {
                    CustomFieldOptionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FieldId = table.Column<int>(type: "int", nullable: false),
                    OptionValue = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomFieldOptions", x => x.CustomFieldOptionId);
                    table.ForeignKey(
                        name: "FK_CustomFieldOptions_CustomFields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "CustomFields",
                        principalColumn: "FieldId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomFieldTypes",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomFieldTypes", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "EmailSendStatuses",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailSendStatuses", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "GmailConnectionStatuses",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GmailConnectionStatuses", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "InquiryChannels",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InquiryChannels", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "InquiryStatuses",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InquiryStatuses", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "InsightSources",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InsightSources", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "PaymentMethods",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentMethods", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "RetentionStatuses",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetentionStatuses", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Username = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_Users_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WaitlistStatuses",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WaitlistStatuses", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "ComplaintStatusChanges",
                columns: table => new
                {
                    ComplaintStatusChangeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ComplaintId = table.Column<int>(type: "int", nullable: false),
                    FromStatus = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    ToStatus = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())"),
                    ChangedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ClientRowId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComplaintStatusChanges", x => x.ComplaintStatusChangeId);
                    table.ForeignKey(
                        name: "FK_ComplaintStatusChanges_ComplaintStatuses_FromStatus",
                        column: x => x.FromStatus,
                        principalTable: "ComplaintStatuses",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComplaintStatusChanges_ComplaintStatuses_ToStatus",
                        column: x => x.ToStatus,
                        principalTable: "ComplaintStatuses",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComplaintStatusChanges_Complaints_ComplaintId",
                        column: x => x.ComplaintId,
                        principalTable: "Complaints",
                        principalColumn: "ComplaintId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComplaintStatusChanges_Users_ChangedBy",
                        column: x => x.ChangedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InquiryStatusChanges",
                columns: table => new
                {
                    InquiryStatusChangeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InquiryId = table.Column<int>(type: "int", nullable: false),
                    FromStatus = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: true),
                    ToStatus = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())"),
                    ChangedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ClientRowId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InquiryStatusChanges", x => x.InquiryStatusChangeId);
                    table.CheckConstraint("CK_InquiryStatusChanges_FromStatus", "[FromStatus] IS NULL OR [FromStatus] IN (N'Open', N'Waiting for Stock', N'Converted', N'Closed', N'Waiting', N'Contacted', N'Sold', N'Not interested')");
                    table.CheckConstraint("CK_InquiryStatusChanges_ToStatus", "[ToStatus] IN (N'Open', N'Waiting for Stock', N'Converted', N'Closed', N'Waiting', N'Contacted', N'Sold', N'Not interested')");
                    table.ForeignKey(
                        name: "FK_InquiryStatusChanges_Inquiries_InquiryId",
                        column: x => x.InquiryId,
                        principalTable: "Inquiries",
                        principalColumn: "InquiryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InquiryStatusChanges_Users_ChangedBy",
                        column: x => x.ChangedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Receipts",
                columns: table => new
                {
                    ReceiptId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BranchId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    ReceiptNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PurchaseDate = table.Column<DateTime>(type: "date", nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false, defaultValue: "Cash"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())"),
                    CreatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ClientRowId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Receipts", x => x.ReceiptId);
                    table.ForeignKey(
                        name: "FK_Receipts_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Receipts_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "CustomerId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Receipts_PaymentMethods_PaymentMethod",
                        column: x => x.PaymentMethod,
                        principalTable: "PaymentMethods",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Receipts_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "CategoryKinds",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Product", "Product", (short)1 },
                    { "Service", "Service", (short)2 }
                });

            migrationBuilder.InsertData(
                table: "ComplaintPriorities",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "High", "High", (short)3 },
                    { "Low", "Low", (short)1 },
                    { "Medium", "Medium", (short)2 }
                });

            migrationBuilder.InsertData(
                table: "ComplaintStatuses",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "In Progress", "In Progress", (short)2 },
                    { "Open", "Open", (short)1 },
                    { "Resolved", "Resolved", (short)3 }
                });

            migrationBuilder.InsertData(
                table: "CustomFieldTypes",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Choice", "Choice", (short)4 },
                    { "Date", "Date", (short)3 },
                    { "Number", "Number", (short)2 },
                    { "Text", "Text", (short)1 }
                });

            migrationBuilder.InsertData(
                table: "EmailSendStatuses",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Failed", "Failed", (short)3 },
                    { "Sending", "Sending", (short)1 },
                    { "Sent", "Sent", (short)2 }
                });

            migrationBuilder.InsertData(
                table: "GmailConnectionStatuses",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Connected", "Connected", (short)1 },
                    { "Expired", "Expired", (short)2 }
                });

            migrationBuilder.InsertData(
                table: "InquiryChannels",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Chat", "Chat", (short)3 },
                    { "Email", "Email", (short)4 },
                    { "Phone", "Phone", (short)2 },
                    { "Walk-in", "Walk-in", (short)1 }
                });

            migrationBuilder.InsertData(
                table: "InquiryStatuses",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Closed", "Closed", (short)4 },
                    { "Converted", "Converted", (short)3 },
                    { "Open", "Open", (short)1 },
                    { "Waiting for Stock", "Waiting for Stock", (short)2 }
                });

            migrationBuilder.InsertData(
                table: "InsightSources",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Active customers", "Active customers", (short)1 },
                    { "At-risk customers", "At-risk customers", (short)6 },
                    { "Average rating", "Average rating", (short)5 },
                    { "Complaint resolution", "Complaint resolution", (short)4 },
                    { "Graph 1", "Graph 1", (short)8 },
                    { "Graph 2", "Graph 2", (short)9 },
                    { "Graph 3", "Graph 3", (short)10 },
                    { "Graph 4", "Graph 4", (short)11 },
                    { "Graph 5", "Graph 5", (short)12 },
                    { "Graph 6", "Graph 6", (short)13 },
                    { "Inquiry conversion", "Inquiry conversion", (short)3 },
                    { "Repeat customer rate", "Repeat customer rate", (short)2 },
                    { "Retention success", "Retention success", (short)7 }
                });

            migrationBuilder.InsertData(
                table: "PaymentMethods",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Bank Transfer", "Bank Transfer", (short)4 },
                    { "Card", "Card", (short)2 },
                    { "Cash", "Cash", (short)1 },
                    { "E-Wallet", "E-Wallet", (short)3 }
                });

            migrationBuilder.InsertData(
                table: "RetentionStatuses",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Lost", "Lost", (short)4 },
                    { "No response", "No response", (short)3 },
                    { "Pending", "Pending", (short)1 },
                    { "Retained", "Retained", (short)2 }
                });

            migrationBuilder.InsertData(
                table: "WaitlistStatuses",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Contacted", "Contacted", (short)2 },
                    { "Not interested", "Not interested", (short)4 },
                    { "Sold", "Sold", (short)3 },
                    { "Waiting", "Waiting", (short)1 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockCountLogs_CountedBy",
                table: "StockCountLogs",
                column: "CountedBy");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_AssignedToUserId",
                table: "RetentionActions",
                column: "AssignedToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_CreatedByUserId",
                table: "RetentionActions",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_InsightSource",
                table: "RetentionActions",
                column: "InsightSource");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_OutcomeByUserId",
                table: "RetentionActions",
                column: "OutcomeByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_CreatedBy",
                table: "Purchases",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_PaymentMethod",
                table: "Purchases",
                column: "PaymentMethod");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_ReceiptId_IsVoided",
                table: "Purchases",
                columns: new[] { "ReceiptId", "IsVoided" })
                .Annotation("SqlServer:Include", new[] { "Amount" });

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_VoidedBy",
                table: "Purchases",
                column: "VoidedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ProductCategories_Kind",
                table: "ProductCategories",
                column: "Kind");

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_Channel",
                table: "Inquiries",
                column: "Channel");

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_ConvertedReceiptId",
                table: "Inquiries",
                column: "ConvertedReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_CreatedBy",
                table: "Inquiries",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_Status",
                table: "Inquiries",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_WaitlistStatus",
                table: "Inquiries",
                column: "WaitlistStatus");

            migrationBuilder.CreateIndex(
                name: "IX_GmailConnections_ConnectedByUserId",
                table: "GmailConnections",
                column: "ConnectedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_GmailConnections_Status",
                table: "GmailConnections",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Feedback_CreatedBy",
                table: "Feedback",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_EmailSends_SentByUserId",
                table: "EmailSends",
                column: "SentByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomFields_FieldType",
                table: "CustomFields",
                column: "FieldType");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_EmailOptInByUserId",
                table: "Customers",
                column: "EmailOptInByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Complaints_CreatedBy",
                table: "Complaints",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Complaints_Priority",
                table: "Complaints",
                column: "Priority");

            migrationBuilder.CreateIndex(
                name: "IX_Complaints_ReceiptId",
                table: "Complaints",
                column: "ReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_Complaints_ResolvedBy",
                table: "Complaints",
                column: "ResolvedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Complaints_Status",
                table: "Complaints",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UQ_Branches_BranchName",
                table: "Branches",
                column: "BranchName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComplaintStatusChanges_ChangedBy",
                table: "ComplaintStatusChanges",
                column: "ChangedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ComplaintStatusChanges_ComplaintId_ChangedAt",
                table: "ComplaintStatusChanges",
                columns: new[] { "ComplaintId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ComplaintStatusChanges_FromStatus",
                table: "ComplaintStatusChanges",
                column: "FromStatus");

            migrationBuilder.CreateIndex(
                name: "IX_ComplaintStatusChanges_ToStatus",
                table: "ComplaintStatusChanges",
                column: "ToStatus");

            migrationBuilder.CreateIndex(
                name: "UQ_ComplaintStatusChanges_ClientRowId",
                table: "ComplaintStatusChanges",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UQ_CustomFieldOptions_FieldId_OptionValue",
                table: "CustomFieldOptions",
                columns: new[] { "FieldId", "OptionValue" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InquiryStatusChanges_ChangedBy",
                table: "InquiryStatusChanges",
                column: "ChangedBy");

            migrationBuilder.CreateIndex(
                name: "IX_InquiryStatusChanges_InquiryId_ChangedAt",
                table: "InquiryStatusChanges",
                columns: new[] { "InquiryId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "UQ_InquiryStatusChanges_ClientRowId",
                table: "InquiryStatusChanges",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Receipts_BranchId_PurchaseDate",
                table: "Receipts",
                columns: new[] { "BranchId", "PurchaseDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Receipts_CreatedBy",
                table: "Receipts",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Receipts_CustomerId_PurchaseDate",
                table: "Receipts",
                columns: new[] { "CustomerId", "PurchaseDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Receipts_PaymentMethod",
                table: "Receipts",
                column: "PaymentMethod");

            migrationBuilder.CreateIndex(
                name: "UQ_Receipts_ClientRowId",
                table: "Receipts",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UQ_Receipts_ReceiptNo",
                table: "Receipts",
                column: "ReceiptNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_BranchId",
                table: "Users",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "UQ_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);

            // =========================================================================
            // R6 BACKFILL & RECONCILIATION (D2 Users, D1 Receipts, D5 FKs, D4, D6)
            // Runs BEFORE AddForeignKey so every FK is verified on live rows.
            // =========================================================================

            // D2: Backfill dbo.Users from real staff IDs (excluding 'demo-seed'), then remap legacy 'demo-seed'
            // rows to the matching real staff UserId via CreatedByName/ResolvedByName so 100% of rows keep exact names.
            // Authoritative Username/FullName/Role/BranchId/IsActive from MasterCrm.AspNetUsers are synced
            // right after migration by Sync-TenantUsersFromMaster.ps1 and at startup by IdentitySeeder.
            ExecSql(migrationBuilder, @"
WITH raw_users AS (
    SELECT CreatedBy AS UserId, CreatedByName AS FullName FROM dbo.Purchases WHERE CreatedBy IS NOT NULL AND CreatedBy <> N'' AND CreatedBy <> N'demo-seed'
    UNION ALL SELECT VoidedBy, NULL FROM dbo.Purchases WHERE VoidedBy IS NOT NULL AND VoidedBy <> N'' AND VoidedBy <> N'demo-seed'
    UNION ALL SELECT CreatedBy, CreatedByName FROM dbo.Inquiries WHERE CreatedBy IS NOT NULL AND CreatedBy <> N'' AND CreatedBy <> N'demo-seed'
    UNION ALL SELECT CreatedBy, CreatedByName FROM dbo.Complaints WHERE CreatedBy IS NOT NULL AND CreatedBy <> N'' AND CreatedBy <> N'demo-seed'
    UNION ALL SELECT ResolvedBy, ResolvedByName FROM dbo.Complaints WHERE ResolvedBy IS NOT NULL AND ResolvedBy <> N'' AND ResolvedBy <> N'demo-seed'
    UNION ALL SELECT CreatedBy, CreatedByName FROM dbo.Feedback WHERE CreatedBy IS NOT NULL AND CreatedBy <> N'' AND CreatedBy <> N'demo-seed'
    UNION ALL SELECT ChangedBy, ChangedByName FROM dbo.StatusChanges WHERE ChangedBy IS NOT NULL AND ChangedBy <> N'' AND ChangedBy <> N'demo-seed'
    UNION ALL SELECT CountedBy, CountedByName FROM dbo.StockCountLogs WHERE CountedBy IS NOT NULL AND CountedBy <> N'' AND CountedBy <> N'demo-seed'
    UNION ALL SELECT AssignedToUserId, AssignedToName FROM dbo.RetentionActions WHERE AssignedToUserId IS NOT NULL AND AssignedToUserId <> N'' AND AssignedToUserId <> N'demo-seed'
    UNION ALL SELECT CreatedByUserId, CreatedByName FROM dbo.RetentionActions WHERE CreatedByUserId IS NOT NULL AND CreatedByUserId <> N'' AND CreatedByUserId <> N'demo-seed'
    UNION ALL SELECT SentByUserId, SentByName FROM dbo.EmailSends WHERE SentByUserId IS NOT NULL AND SentByUserId <> N'' AND SentByUserId <> N'demo-seed'
),
grouped AS (
    SELECT UserId,
           COALESCE(
               NULLIF(MAX(CASE WHEN FullName IS NOT NULL AND LTRIM(RTRIM(FullName)) <> N'' THEN LTRIM(RTRIM(FullName)) END), N''),
               UserId
           ) AS FullName
    FROM raw_users
    GROUP BY UserId
)
INSERT INTO dbo.Users (UserId, Username, FullName, Role, BranchId, IsActive, CreatedAt)
SELECT g.UserId,
       g.UserId,
       LEFT(g.FullName, 100),
       N'Staff',
       1,
       CAST(1 AS bit),
       DATEADD(HOUR, 8, SYSUTCDATETIME())
FROM grouped g
WHERE NOT EXISTS (SELECT 1 FROM dbo.Users u WHERE u.UserId = g.UserId);

-- Remap legacy 'demo-seed' rows to their real staff UserId using the stored display name
UPDATE p SET p.CreatedBy = u.UserId
FROM dbo.Purchases p
JOIN dbo.Users u ON u.FullName = p.CreatedByName
WHERE p.CreatedBy = N'demo-seed';

UPDATE q SET q.CreatedBy = u.UserId
FROM dbo.Inquiries q
JOIN dbo.Users u ON u.FullName = q.CreatedByName
WHERE q.CreatedBy = N'demo-seed';

UPDATE c SET c.CreatedBy = u.UserId
FROM dbo.Complaints c
JOIN dbo.Users u ON u.FullName = c.CreatedByName
WHERE c.CreatedBy = N'demo-seed';

UPDATE c SET c.ResolvedBy = u.UserId
FROM dbo.Complaints c
JOIN dbo.Users u ON u.FullName = c.ResolvedByName
WHERE c.ResolvedBy = N'demo-seed';

UPDATE f SET f.CreatedBy = u.UserId
FROM dbo.Feedback f
JOIN dbo.Users u ON u.FullName = f.CreatedByName
WHERE f.CreatedBy = N'demo-seed';

-- Fallback only if any unmapped 'demo-seed' reference remains
IF EXISTS (
    SELECT 1 FROM dbo.Purchases WHERE CreatedBy = N'demo-seed' OR VoidedBy = N'demo-seed'
    UNION ALL SELECT 1 FROM dbo.Inquiries WHERE CreatedBy = N'demo-seed'
    UNION ALL SELECT 1 FROM dbo.Complaints WHERE CreatedBy = N'demo-seed' OR ResolvedBy = N'demo-seed'
    UNION ALL SELECT 1 FROM dbo.Feedback WHERE CreatedBy = N'demo-seed'
) AND NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = N'demo-seed')
BEGIN
    INSERT INTO dbo.Users (UserId, Username, FullName, Role, BranchId, IsActive, CreatedAt)
    VALUES (N'demo-seed', N'demo-seed', N'Demo Seed', N'Staff', 1, 0, DATEADD(HOUR, 8, SYSUTCDATETIME()));
END;

-- Backfill new nullable UserId FK columns by matching existing display names (or IDs)
UPDATE c
SET c.EmailOptInByUserId = u.UserId
FROM dbo.Customers c
CROSS APPLY (
    SELECT TOP (1) u.UserId FROM dbo.Users u
    WHERE u.UserId = c.EmailOptInBy OR u.FullName = c.EmailOptInBy
    ORDER BY u.IsActive DESC, u.UserId
) u
WHERE c.EmailOptInBy IS NOT NULL AND c.EmailOptInByUserId IS NULL;

UPDATE r
SET r.OutcomeByUserId = u.UserId
FROM dbo.RetentionActions r
CROSS APPLY (
    SELECT TOP (1) u.UserId FROM dbo.Users u
    WHERE u.UserId = r.OutcomeByName OR u.FullName = r.OutcomeByName
    ORDER BY u.IsActive DESC, u.UserId
) u
WHERE r.OutcomeByName IS NOT NULL AND r.OutcomeByUserId IS NULL;

UPDATE g
SET g.ConnectedByUserId = u.UserId
FROM dbo.GmailConnections g
CROSS APPLY (
    SELECT TOP (1) u.UserId FROM dbo.Users u
    WHERE u.UserId = g.ConnectedByName OR u.FullName = g.ConnectedByName
    ORDER BY u.IsActive DESC, u.UserId
) u
WHERE g.ConnectedByName IS NOT NULL AND g.ConnectedByUserId IS NULL;

-- D1: Guard against NULL ReceiptNo or header conflicts before backfilling dbo.Receipts
IF EXISTS (SELECT 1 FROM dbo.Purchases WHERE ReceiptNo IS NULL OR LTRIM(RTRIM(ReceiptNo)) = N'')
    THROW 51001, N'R6 backfill aborted: Purchases contains NULL or blank ReceiptNo.', 1;

IF EXISTS (
    SELECT ReceiptNo
    FROM dbo.Purchases
    GROUP BY ReceiptNo
    HAVING COUNT(DISTINCT CustomerId) > 1
        OR COUNT(DISTINCT BranchId) > 1
        OR COUNT(DISTINCT PurchaseDate) > 1
        OR COUNT(DISTINCT PaymentMethod) > 1
        OR COUNT(DISTINCT CreatedBy) > 1
)
    THROW 51002, N'R6 backfill aborted: Purchases contains receipt lines with conflicting header attributes.', 1;

INSERT INTO dbo.Receipts (BranchId, CustomerId, ReceiptNo, PurchaseDate, PaymentMethod, CreatedAt, CreatedBy, ClientRowId, SyncedAt)
SELECT MIN(p.BranchId),
       MIN(p.CustomerId),
       p.ReceiptNo,
       MIN(p.PurchaseDate),
       MIN(p.PaymentMethod),
       MIN(p.CreatedAt),
       MIN(p.CreatedBy),
       NULL,
       MIN(p.SyncedAt)
FROM dbo.Purchases p
WHERE NOT EXISTS (SELECT 1 FROM dbo.Receipts r WHERE r.ReceiptNo = p.ReceiptNo)
GROUP BY p.ReceiptNo;

UPDATE p
SET p.ReceiptId = r.ReceiptId
FROM dbo.Purchases p
JOIN dbo.Receipts r ON r.ReceiptNo = p.ReceiptNo
WHERE p.ReceiptId IS NULL;

IF EXISTS (SELECT 1 FROM dbo.Purchases WHERE ReceiptId IS NULL)
    THROW 51003, N'R6 backfill aborted: Purchases.ReceiptId still contains NULL rows.', 1;

DECLARE @sumBefore decimal(18,2) = ISNULL((SELECT SUM(Amount) FROM dbo.Purchases), 0);
DECLARE @sumAfter  decimal(18,2) = ISNULL((SELECT SUM(p.Amount) FROM dbo.Purchases p JOIN dbo.Receipts r ON r.ReceiptId = p.ReceiptId), 0);
IF @sumBefore <> @sumAfter
    THROW 51004, N'R6 backfill aborted: Receipt/Purchase total Amount reconciliation mismatch.', 1;

-- D5: Backfill Inquiries.ConvertedReceiptId and Complaints.ReceiptId
UPDATE q
SET q.ConvertedReceiptId = r.ReceiptId
FROM dbo.Inquiries q
JOIN dbo.Receipts r ON r.ReceiptNo = q.ConvertedReceiptNo
WHERE q.ConvertedReceiptNo IS NOT NULL AND q.ConvertedReceiptId IS NULL;

IF EXISTS (SELECT 1 FROM dbo.Inquiries WHERE ConvertedReceiptNo IS NOT NULL AND ConvertedReceiptId IS NULL)
    THROW 51005, N'R6 backfill aborted: Inquiries.ConvertedReceiptNo has an unmatched receipt.', 1;

UPDATE c
SET c.ReceiptId = r.ReceiptId
FROM dbo.Complaints c
JOIN dbo.Receipts r ON r.ReceiptNo = c.ReceiptNo
WHERE c.ReceiptNo IS NOT NULL AND c.ReceiptId IS NULL;

IF EXISTS (SELECT 1 FROM dbo.Complaints WHERE ReceiptNo IS NOT NULL AND ReceiptId IS NULL)
    THROW 51006, N'R6 backfill aborted: Complaints.ReceiptNo has an unmatched receipt.', 1;

-- D4: Backfill InquiryStatusChanges and ComplaintStatusChanges from StatusChanges
INSERT INTO dbo.InquiryStatusChanges (InquiryId, FromStatus, ToStatus, Notes, ChangedAt, ChangedBy, ClientRowId, SyncedAt)
SELECT s.RecordId, s.FromStatus, s.ToStatus, s.Notes, s.ChangedAt, s.ChangedBy, s.ClientRowId, s.SyncedAt
FROM dbo.StatusChanges s
JOIN dbo.Inquiries q ON q.InquiryId = s.RecordId
WHERE s.RecordKind = N'Inquiry';

INSERT INTO dbo.ComplaintStatusChanges (ComplaintId, FromStatus, ToStatus, Notes, ChangedAt, ChangedBy, ClientRowId, SyncedAt)
SELECT s.RecordId, s.FromStatus, s.ToStatus, s.Notes, s.ChangedAt, s.ChangedBy, s.ClientRowId, s.SyncedAt
FROM dbo.StatusChanges s
JOIN dbo.Complaints c ON c.ComplaintId = s.RecordId
WHERE s.RecordKind = N'Complaint';

-- D6: Backfill CustomFieldOptions from pipe-delimited CustomFields.Choices (version-safe recursive splitter)
WITH split_choices AS (
    SELECT f.FieldId,
           CAST(1 AS smallint) AS SortOrder,
           CASE WHEN CHARINDEX(N'|', f.Choices) > 0
                THEN LTRIM(RTRIM(LEFT(f.Choices, CHARINDEX(N'|', f.Choices) - 1)))
                ELSE LTRIM(RTRIM(f.Choices)) END AS OptionValue,
           CASE WHEN CHARINDEX(N'|', f.Choices) > 0
                THEN SUBSTRING(f.Choices, CHARINDEX(N'|', f.Choices) + 1, LEN(f.Choices))
                ELSE NULL END AS Rest
    FROM dbo.CustomFields f
    WHERE f.FieldType = N'Choice' AND f.Choices IS NOT NULL AND LTRIM(RTRIM(f.Choices)) <> N''
    UNION ALL
    SELECT s.FieldId,
           CAST(s.SortOrder + 1 AS smallint),
           CASE WHEN CHARINDEX(N'|', s.Rest) > 0
                THEN LTRIM(RTRIM(LEFT(s.Rest, CHARINDEX(N'|', s.Rest) - 1)))
                ELSE LTRIM(RTRIM(s.Rest)) END,
           CASE WHEN CHARINDEX(N'|', s.Rest) > 0
                THEN SUBSTRING(s.Rest, CHARINDEX(N'|', s.Rest) + 1, LEN(s.Rest))
                ELSE NULL END
    FROM split_choices s
    WHERE s.Rest IS NOT NULL AND LTRIM(RTRIM(s.Rest)) <> N''
)
INSERT INTO dbo.CustomFieldOptions (FieldId, OptionValue, SortOrder)
SELECT s.FieldId, LEFT(s.OptionValue, 80), s.SortOrder
FROM split_choices s
WHERE s.OptionValue <> N''
  AND NOT EXISTS (
      SELECT 1 FROM dbo.CustomFieldOptions o
      WHERE o.FieldId = s.FieldId AND o.OptionValue = LEFT(s.OptionValue, 80)
  )
OPTION (MAXRECURSION 100);");

            migrationBuilder.AddForeignKey(
                name: "FK_Complaints_ComplaintPriorities_Priority",
                table: "Complaints",
                column: "Priority",
                principalTable: "ComplaintPriorities",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Complaints_ComplaintStatuses_Status",
                table: "Complaints",
                column: "Status",
                principalTable: "ComplaintStatuses",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Complaints_Receipts_ReceiptId",
                table: "Complaints",
                column: "ReceiptId",
                principalTable: "Receipts",
                principalColumn: "ReceiptId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Complaints_Users_CreatedBy",
                table: "Complaints",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Complaints_Users_ResolvedBy",
                table: "Complaints",
                column: "ResolvedBy",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Customers_Users_EmailOptInByUserId",
                table: "Customers",
                column: "EmailOptInByUserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CustomFields_CustomFieldTypes_FieldType",
                table: "CustomFields",
                column: "FieldType",
                principalTable: "CustomFieldTypes",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EmailSends_EmailSendStatuses_Status",
                table: "EmailSends",
                column: "Status",
                principalTable: "EmailSendStatuses",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EmailSends_Users_SentByUserId",
                table: "EmailSends",
                column: "SentByUserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Feedback_Users_CreatedBy",
                table: "Feedback",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_GmailConnections_GmailConnectionStatuses_Status",
                table: "GmailConnections",
                column: "Status",
                principalTable: "GmailConnectionStatuses",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_GmailConnections_Users_ConnectedByUserId",
                table: "GmailConnections",
                column: "ConnectedByUserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inquiries_InquiryChannels_Channel",
                table: "Inquiries",
                column: "Channel",
                principalTable: "InquiryChannels",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inquiries_InquiryStatuses_Status",
                table: "Inquiries",
                column: "Status",
                principalTable: "InquiryStatuses",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inquiries_Receipts_ConvertedReceiptId",
                table: "Inquiries",
                column: "ConvertedReceiptId",
                principalTable: "Receipts",
                principalColumn: "ReceiptId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inquiries_Users_CreatedBy",
                table: "Inquiries",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inquiries_WaitlistStatuses_WaitlistStatus",
                table: "Inquiries",
                column: "WaitlistStatus",
                principalTable: "WaitlistStatuses",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductCategories_CategoryKinds_Kind",
                table: "ProductCategories",
                column: "Kind",
                principalTable: "CategoryKinds",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_PaymentMethods_PaymentMethod",
                table: "Purchases",
                column: "PaymentMethod",
                principalTable: "PaymentMethods",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Receipts_ReceiptId",
                table: "Purchases",
                column: "ReceiptId",
                principalTable: "Receipts",
                principalColumn: "ReceiptId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Users_CreatedBy",
                table: "Purchases",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Users_VoidedBy",
                table: "Purchases",
                column: "VoidedBy",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RetentionActions_InsightSources_InsightSource",
                table: "RetentionActions",
                column: "InsightSource",
                principalTable: "InsightSources",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RetentionActions_RetentionStatuses_Status",
                table: "RetentionActions",
                column: "Status",
                principalTable: "RetentionStatuses",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RetentionActions_Users_AssignedToUserId",
                table: "RetentionActions",
                column: "AssignedToUserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RetentionActions_Users_CreatedByUserId",
                table: "RetentionActions",
                column: "CreatedByUserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RetentionActions_Users_OutcomeByUserId",
                table: "RetentionActions",
                column: "OutcomeByUserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockCountLogs_Users_CountedBy",
                table: "StockCountLogs",
                column: "CountedBy",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            // D10a: rename all auto-generated DF__* default constraints to DF_<Table>_<Column>
            migrationBuilder.Sql(@"
DECLARE @renSql nvarchar(max) = N'';
SELECT @renSql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + c.name + N''', N''OBJECT'';' + CHAR(10)
FROM sys.default_constraints dc
JOIN sys.tables t ON t.object_id = dc.parent_object_id
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.name LIKE N'DF[_][_]%'
  AND t.name NOT LIKE N'[_][_]%';
IF LEN(@renSql) > 0 EXEC sp_executesql @renSql;");

            // D1 / D11: update stored procedures (R6 expand: dual-writes old Purchases columns so mvcdb-r5 stays compatible)
            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_AddToStock
    @ProductId int, @BranchId int, @Quantity int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @At datetime2 = DATEADD(HOUR, 8, SYSUTCDATETIME());
    UPDATE dbo.Inventories
    SET QuantityOnHand += @Quantity, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, ReorderLevel, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @Quantity, 0, @At);
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_RecordPurchase
    @BranchId int, @CustomerId int, @ReceiptNo nvarchar(30), @ProductId int,
    @Quantity smallint, @Amount decimal(12,2), @PaymentMethod nvarchar(15), @PurchaseDate date,
    @CreatedBy nvarchar(450), @CreatedByName nvarchar(100), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    BEGIN TRANSACTION;
    DECLARE @ItemName nvarchar(100), @CategoryId int;
    SELECT @ItemName = LEFT(ProductName, 100), @CategoryId = CategoryId FROM dbo.Products WHERE ProductId = @ProductId;
    IF @CategoryId IS NULL
    BEGIN
        ROLLBACK;
        THROW 50013, N'This item has no category.', 1;
    END;
    UPDATE dbo.Inventories
    SET QuantityOnHand -= @Quantity, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId AND QuantityOnHand >= @Quantity;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50010, N'Not enough stock for this item at this branch.', 1;
    END;
    DECLARE @ReceiptId int;
    SELECT @ReceiptId = ReceiptId FROM dbo.Receipts WHERE ReceiptNo = @ReceiptNo;
    IF @ReceiptId IS NULL
    BEGIN
        INSERT dbo.Receipts (BranchId, CustomerId, ReceiptNo, PurchaseDate, PaymentMethod, CreatedAt, CreatedBy)
        VALUES (@BranchId, @CustomerId, @ReceiptNo, @PurchaseDate, @PaymentMethod, @At, @CreatedBy);
        SET @ReceiptId = SCOPE_IDENTITY();
    END;
    INSERT dbo.Purchases (ReceiptId, BranchId, CustomerId, ReceiptNo, ProductId, ItemName, CategoryId, Quantity, Amount,
                          PaymentMethod, PurchaseDate, IsVoided, CreatedAt, CreatedBy, CreatedByName)
    VALUES (@ReceiptId, @BranchId, @CustomerId, @ReceiptNo, @ProductId, @ItemName, @CategoryId, @Quantity, @Amount,
            @PaymentMethod, @PurchaseDate, 0, @At, @CreatedBy, @CreatedByName);
    DECLARE @PurchaseId int = SCOPE_IDENTITY();
    UPDATE dbo.Inquiries
    SET WaitlistStatus = N'Sold', WaitlistUpdatedAt = @At, Status = N'Converted',
        ConvertedReceiptId = @ReceiptId, ConvertedReceiptNo = @ReceiptNo
    WHERE CustomerId = @CustomerId AND ProductId = @ProductId AND WaitlistStatus IN (N'Waiting', N'Contacted');
    DECLARE @WaitlistClosed int = @@ROWCOUNT;
    COMMIT;
    SELECT @PurchaseId AS PurchaseId, @WaitlistClosed AS WaitlistClosed;
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_VoidPurchase
    @PurchaseId int, @VoidReason nvarchar(200), @VoidedBy nvarchar(450), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    BEGIN TRANSACTION;
    DECLARE @ProductId int, @BranchId int, @Quantity smallint, @ReceiptId int;
    UPDATE dbo.Purchases
    SET IsVoided = 1, VoidReason = @VoidReason, VoidedAt = @At, VoidedBy = @VoidedBy,
        @ProductId = ProductId, @BranchId = BranchId, @Quantity = Quantity, @ReceiptId = ReceiptId
    WHERE PurchaseId = @PurchaseId AND IsVoided = 0;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50011, N'This purchase does not exist or is already voided.', 1;
    END;
    IF @ReceiptId IS NOT NULL
        SELECT @BranchId = BranchId FROM dbo.Receipts WHERE ReceiptId = @ReceiptId;
    IF @ProductId IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM dbo.Products p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
        WHERE p.ProductId = @ProductId AND c.Kind = N'Service')
        EXEC dbo.usp_AddToStock @ProductId, @BranchId, @Quantity;
    COMMIT;
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_SetStockCount
    @ProductId int, @BranchId int, @QtyOnHand int
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    IF @QtyOnHand < 0
        THROW 50012, N'A stock count cannot be negative.', 1;
    DECLARE @At datetime2 = DATEADD(HOUR, 8, SYSUTCDATETIME());
    BEGIN TRANSACTION;
    UPDATE dbo.Inventories
    SET QuantityOnHand = @QtyOnHand, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, ReorderLevel, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @QtyOnHand, 0, @At);
    COMMIT;
    SELECT q.InquiryId, q.CustomerId, c.CustomerName, c.ContactNumber, c.EmailAddress, q.Subject, q.CreatedAt, q.WaitlistStatus
    FROM dbo.Inquiries q
    JOIN dbo.Customers c ON c.CustomerId = q.CustomerId
    WHERE @QtyOnHand > 0 AND q.ProductId = @ProductId AND q.BranchId = @BranchId
      AND q.WaitlistStatus IN (N'Waiting', N'Contacted')
    ORDER BY q.CreatedAt;
END;");

            // D1 / D11: update vw_CustomerRisk to join dbo.Receipts and use store time (UTC+08:00)
            ExecSql(migrationBuilder, CustomerRiskViewR6);

            // D17: create dbo.vw_ItemAvailability matching LAB-REQUIREMENTS.md §3.1
            ExecSql(migrationBuilder, ItemAvailabilityViewSql);
        }

        private static void ExecSql(MigrationBuilder migrationBuilder, string sql) =>
            migrationBuilder.Sql($"EXEC(N'{sql.Replace("'", "''")}');");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_ItemAvailability;");
            ExecSql(migrationBuilder, Retention.CustomerRiskView);

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_AddToStock
    @ProductId int, @BranchId int, @Quantity int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Inventories
    SET QuantityOnHand += @Quantity, LastUpdatedAt = SYSUTCDATETIME()
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, ReorderLevel, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @Quantity, 0, SYSUTCDATETIME());
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_RecordPurchase
    @BranchId int, @CustomerId int, @ReceiptNo nvarchar(30), @ProductId int,
    @Quantity smallint, @Amount decimal(12,2), @PaymentMethod nvarchar(15), @PurchaseDate date,
    @CreatedBy nvarchar(450), @CreatedByName nvarchar(100), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, SYSDATETIME());
    BEGIN TRANSACTION;
    DECLARE @ItemName nvarchar(100), @CategoryId int;
    SELECT @ItemName = LEFT(ProductName, 100), @CategoryId = CategoryId FROM dbo.Products WHERE ProductId = @ProductId;
    IF @CategoryId IS NULL
    BEGIN
        ROLLBACK;
        THROW 50013, N'This item has no category.', 1;
    END;
    UPDATE dbo.Inventories
    SET QuantityOnHand -= @Quantity, LastUpdatedAt = SYSUTCDATETIME()
    WHERE ProductId = @ProductId AND BranchId = @BranchId AND QuantityOnHand >= @Quantity;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50010, N'Not enough stock for this item at this branch.', 1;
    END;
    INSERT dbo.Purchases (BranchId, CustomerId, ReceiptNo, ProductId, ItemName, CategoryId, Quantity, Amount,
                          PaymentMethod, PurchaseDate, IsVoided, CreatedAt, CreatedBy, CreatedByName)
    VALUES (@BranchId, @CustomerId, @ReceiptNo, @ProductId, @ItemName, @CategoryId, @Quantity, @Amount,
            @PaymentMethod, @PurchaseDate, 0, @At, @CreatedBy, @CreatedByName);
    DECLARE @PurchaseId int = SCOPE_IDENTITY();
    UPDATE dbo.Inquiries
    SET WaitlistStatus = N'Sold', WaitlistUpdatedAt = @At, Status = N'Converted'
    WHERE CustomerId = @CustomerId AND ProductId = @ProductId AND WaitlistStatus IN (N'Waiting', N'Contacted');
    DECLARE @WaitlistClosed int = @@ROWCOUNT;
    COMMIT;
    SELECT @PurchaseId AS PurchaseId, @WaitlistClosed AS WaitlistClosed;
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_VoidPurchase
    @PurchaseId int, @VoidReason nvarchar(200), @VoidedBy nvarchar(450), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, SYSDATETIME());
    BEGIN TRANSACTION;
    DECLARE @ProductId int, @BranchId int, @Quantity smallint;
    UPDATE dbo.Purchases
    SET IsVoided = 1, VoidReason = @VoidReason, VoidedAt = @At, VoidedBy = @VoidedBy,
        @ProductId = ProductId, @BranchId = BranchId, @Quantity = Quantity
    WHERE PurchaseId = @PurchaseId AND IsVoided = 0;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50011, N'This purchase does not exist or is already voided.', 1;
    END;
    IF @ProductId IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM dbo.Products p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
        WHERE p.ProductId = @ProductId AND c.Kind = N'Service')
        EXEC dbo.usp_AddToStock @ProductId, @BranchId, @Quantity;
    COMMIT;
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_SetStockCount
    @ProductId int, @BranchId int, @QtyOnHand int
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    IF @QtyOnHand < 0
        THROW 50012, N'A stock count cannot be negative.', 1;
    BEGIN TRANSACTION;
    UPDATE dbo.Inventories
    SET QuantityOnHand = @QtyOnHand, LastUpdatedAt = SYSUTCDATETIME()
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, ReorderLevel, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @QtyOnHand, 0, SYSUTCDATETIME());
    COMMIT;
    SELECT q.InquiryId, q.CustomerId, c.CustomerName, c.ContactNumber, c.EmailAddress, q.Subject, q.CreatedAt, q.WaitlistStatus
    FROM dbo.Inquiries q
    JOIN dbo.Customers c ON c.CustomerId = q.CustomerId
    WHERE @QtyOnHand > 0 AND q.ProductId = @ProductId AND q.BranchId = @BranchId
      AND q.WaitlistStatus IN (N'Waiting', N'Contacted')
    ORDER BY q.CreatedAt;
END;");

            migrationBuilder.DropForeignKey(
                name: "FK_Complaints_ComplaintPriorities_Priority",
                table: "Complaints");

            migrationBuilder.DropForeignKey(
                name: "FK_Complaints_ComplaintStatuses_Status",
                table: "Complaints");

            migrationBuilder.DropForeignKey(
                name: "FK_Complaints_Receipts_ReceiptId",
                table: "Complaints");

            migrationBuilder.DropForeignKey(
                name: "FK_Complaints_Users_CreatedBy",
                table: "Complaints");

            migrationBuilder.DropForeignKey(
                name: "FK_Complaints_Users_ResolvedBy",
                table: "Complaints");

            migrationBuilder.DropForeignKey(
                name: "FK_Customers_Users_EmailOptInByUserId",
                table: "Customers");

            migrationBuilder.DropForeignKey(
                name: "FK_CustomFields_CustomFieldTypes_FieldType",
                table: "CustomFields");

            migrationBuilder.DropForeignKey(
                name: "FK_EmailSends_EmailSendStatuses_Status",
                table: "EmailSends");

            migrationBuilder.DropForeignKey(
                name: "FK_EmailSends_Users_SentByUserId",
                table: "EmailSends");

            migrationBuilder.DropForeignKey(
                name: "FK_Feedback_Users_CreatedBy",
                table: "Feedback");

            migrationBuilder.DropForeignKey(
                name: "FK_GmailConnections_GmailConnectionStatuses_Status",
                table: "GmailConnections");

            migrationBuilder.DropForeignKey(
                name: "FK_GmailConnections_Users_ConnectedByUserId",
                table: "GmailConnections");

            migrationBuilder.DropForeignKey(
                name: "FK_Inquiries_InquiryChannels_Channel",
                table: "Inquiries");

            migrationBuilder.DropForeignKey(
                name: "FK_Inquiries_InquiryStatuses_Status",
                table: "Inquiries");

            migrationBuilder.DropForeignKey(
                name: "FK_Inquiries_Receipts_ConvertedReceiptId",
                table: "Inquiries");

            migrationBuilder.DropForeignKey(
                name: "FK_Inquiries_Users_CreatedBy",
                table: "Inquiries");

            migrationBuilder.DropForeignKey(
                name: "FK_Inquiries_WaitlistStatuses_WaitlistStatus",
                table: "Inquiries");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductCategories_CategoryKinds_Kind",
                table: "ProductCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_PaymentMethods_PaymentMethod",
                table: "Purchases");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Receipts_ReceiptId",
                table: "Purchases");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Users_CreatedBy",
                table: "Purchases");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Users_VoidedBy",
                table: "Purchases");

            migrationBuilder.DropForeignKey(
                name: "FK_RetentionActions_InsightSources_InsightSource",
                table: "RetentionActions");

            migrationBuilder.DropForeignKey(
                name: "FK_RetentionActions_RetentionStatuses_Status",
                table: "RetentionActions");

            migrationBuilder.DropForeignKey(
                name: "FK_RetentionActions_Users_AssignedToUserId",
                table: "RetentionActions");

            migrationBuilder.DropForeignKey(
                name: "FK_RetentionActions_Users_CreatedByUserId",
                table: "RetentionActions");

            migrationBuilder.DropForeignKey(
                name: "FK_RetentionActions_Users_OutcomeByUserId",
                table: "RetentionActions");

            migrationBuilder.DropForeignKey(
                name: "FK_StockCountLogs_Users_CountedBy",
                table: "StockCountLogs");

            migrationBuilder.DropTable(
                name: "CategoryKinds");

            migrationBuilder.DropTable(
                name: "ComplaintPriorities");

            migrationBuilder.DropTable(
                name: "ComplaintStatusChanges");

            migrationBuilder.DropTable(
                name: "CustomFieldOptions");

            migrationBuilder.DropTable(
                name: "CustomFieldTypes");

            migrationBuilder.DropTable(
                name: "EmailSendStatuses");

            migrationBuilder.DropTable(
                name: "GmailConnectionStatuses");

            migrationBuilder.DropTable(
                name: "InquiryChannels");

            migrationBuilder.DropTable(
                name: "InquiryStatusChanges");

            migrationBuilder.DropTable(
                name: "InsightSources");

            migrationBuilder.DropTable(
                name: "Receipts");

            migrationBuilder.DropTable(
                name: "RetentionStatuses");

            migrationBuilder.DropTable(
                name: "WaitlistStatuses");

            migrationBuilder.DropTable(
                name: "ComplaintStatuses");

            migrationBuilder.DropTable(
                name: "InquiryStatuses");

            migrationBuilder.DropTable(
                name: "PaymentMethods");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropIndex(
                name: "IX_StockCountLogs_CountedBy",
                table: "StockCountLogs");

            migrationBuilder.DropIndex(
                name: "IX_RetentionActions_AssignedToUserId",
                table: "RetentionActions");

            migrationBuilder.DropIndex(
                name: "IX_RetentionActions_CreatedByUserId",
                table: "RetentionActions");

            migrationBuilder.DropIndex(
                name: "IX_RetentionActions_InsightSource",
                table: "RetentionActions");

            migrationBuilder.DropIndex(
                name: "IX_RetentionActions_OutcomeByUserId",
                table: "RetentionActions");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_CreatedBy",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_PaymentMethod",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_ReceiptId_IsVoided",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_VoidedBy",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_ProductCategories_Kind",
                table: "ProductCategories");

            migrationBuilder.DropIndex(
                name: "IX_Inquiries_Channel",
                table: "Inquiries");

            migrationBuilder.DropIndex(
                name: "IX_Inquiries_ConvertedReceiptId",
                table: "Inquiries");

            migrationBuilder.DropIndex(
                name: "IX_Inquiries_CreatedBy",
                table: "Inquiries");

            migrationBuilder.DropIndex(
                name: "IX_Inquiries_Status",
                table: "Inquiries");

            migrationBuilder.DropIndex(
                name: "IX_Inquiries_WaitlistStatus",
                table: "Inquiries");

            migrationBuilder.DropIndex(
                name: "IX_GmailConnections_ConnectedByUserId",
                table: "GmailConnections");

            migrationBuilder.DropIndex(
                name: "IX_GmailConnections_Status",
                table: "GmailConnections");

            migrationBuilder.DropIndex(
                name: "IX_Feedback_CreatedBy",
                table: "Feedback");

            migrationBuilder.DropIndex(
                name: "IX_EmailSends_SentByUserId",
                table: "EmailSends");

            migrationBuilder.DropIndex(
                name: "IX_CustomFields_FieldType",
                table: "CustomFields");

            migrationBuilder.DropIndex(
                name: "IX_Customers_EmailOptInByUserId",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "IX_Complaints_CreatedBy",
                table: "Complaints");

            migrationBuilder.DropIndex(
                name: "IX_Complaints_Priority",
                table: "Complaints");

            migrationBuilder.DropIndex(
                name: "IX_Complaints_ReceiptId",
                table: "Complaints");

            migrationBuilder.DropIndex(
                name: "IX_Complaints_ResolvedBy",
                table: "Complaints");

            migrationBuilder.DropIndex(
                name: "IX_Complaints_Status",
                table: "Complaints");

            migrationBuilder.DropIndex(
                name: "UQ_Branches_BranchName",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "OutcomeByUserId",
                table: "RetentionActions");

            migrationBuilder.DropColumn(
                name: "ReceiptId",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "ConvertedReceiptId",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "ConnectedByUserId",
                table: "GmailConnections");

            migrationBuilder.DropColumn(
                name: "EmailOptInByUserId",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "ReceiptId",
                table: "Complaints");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CountedAt",
                table: "StockCountLogs",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "RetentionActions",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Purchases",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Products",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LastUpdatedAt",
                table: "Inventories",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Inquiries",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Feedback",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Customers",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Complaints",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())");
        }

        internal const string CustomerRiskViewR6 = @"
CREATE OR ALTER VIEW dbo.vw_CustomerRisk
AS
/*
  R6 (D1 + D11): reads normalized Receipts + Purchases lines and uses store time (UTC+08:00).
*/
WITH cfg AS (
    SELECT TOP (1) * FROM dbo.TenantSettings WHERE SettingsId = 1
),
today AS (
    SELECT CAST(DATEADD(HOUR, 8, SYSUTCDATETIME()) AS date) AS T
),
receipts AS (
    SELECT r.CustomerId, r.ReceiptNo AS Receipt,
           r.PurchaseDate AS SaleDate, SUM(p.Amount) AS Amount
    FROM dbo.Receipts r
    JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
    WHERE p.IsVoided = 0
    GROUP BY r.CustomerId, r.ReceiptNo, r.PurchaseDate
),
receiptGaps AS (
    SELECT r.CustomerId, r.SaleDate, r.Amount,
           DATEDIFF(day, LAG(r.SaleDate) OVER (PARTITION BY r.CustomerId ORDER BY r.SaleDate, r.Receipt), r.SaleDate) AS Gap
    FROM receipts r
),
buyers AS (
    SELECT g.CustomerId, MIN(g.SaleDate) AS FirstSaleAt, MAX(g.SaleDate) AS LastSaleAt, COUNT(*) AS Receipts,
           SUM(g.Amount) AS LifetimeValue, AVG(CAST(g.Gap AS decimal(9, 1))) AS PersonalGap
    FROM receiptGaps g
    JOIN dbo.Customers c ON c.CustomerId = g.CustomerId AND c.IsActive = 1
    GROUP BY g.CustomerId
),
categoryDays AS (
    SELECT DISTINCT r.CustomerId, p.CategoryId, r.PurchaseDate
    FROM dbo.Receipts r
    JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
    WHERE p.IsVoided = 0
),
categoryGaps AS (
    SELECT d.CategoryId,
           DATEDIFF(day, LAG(d.PurchaseDate) OVER (PARTITION BY d.CustomerId, d.CategoryId ORDER BY d.PurchaseDate), d.PurchaseDate) AS Gap
    FROM categoryDays d
),
categoryCycle AS (
    SELECT g.CategoryId, AVG(CAST(g.Gap AS decimal(9, 1))) AS Gap
    FROM categoryGaps g
    WHERE g.Gap IS NOT NULL
    GROUP BY g.CategoryId
),
lastCategory AS (
    SELECT x.CustomerId, x.CategoryId
    FROM (SELECT r.CustomerId, p.CategoryId,
                 ROW_NUMBER() OVER (PARTITION BY r.CustomerId ORDER BY r.PurchaseDate DESC, p.PurchaseId DESC) AS n
          FROM dbo.Receipts r
          JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
          WHERE p.IsVoided = 0) x
    WHERE x.n = 1
),
ratings AS (
    SELECT f.CustomerId, CAST(f.Rating AS decimal(4, 2)) AS Rating,
           ROW_NUMBER() OVER (PARTITION BY f.CustomerId ORDER BY f.CreatedAt DESC, f.FeedbackId DESC) AS n
    FROM dbo.Feedback f
),
recentRating AS (
    SELECT r.CustomerId, AVG(r.Rating) AS AvgRating, COUNT(*) AS Ratings
    FROM ratings r CROSS JOIN cfg
    WHERE r.n <= cfg.RatingWindow
    GROUP BY r.CustomerId
),
engagement AS (
    SELECT x.CustomerId, MAX(x.At) AS LastAt
    FROM (SELECT CustomerId, CreatedAt AS At FROM dbo.Inquiries
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Complaints
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Feedback
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.RetentionActions) x
    GROUP BY x.CustomerId
),
openComplaints AS (
    SELECT c.CustomerId, MAX(DATEDIFF(day, c.CreatedAt, t.T)) AS OpenDays
    FROM dbo.Complaints c CROSS JOIN today t
    WHERE c.Status <> N'Resolved'
    GROUP BY c.CustomerId
),
measured AS (
    SELECT b.CustomerId, b.FirstSaleAt, b.LastSaleAt, b.Receipts, b.LifetimeValue,
           CAST(CASE
                    WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN
                        CASE WHEN b.PersonalGap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE b.PersonalGap END
                    WHEN cc.Gap IS NOT NULL THEN
                        CASE WHEN cc.Gap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cc.Gap END
                    ELSE CASE WHEN cfg.DefaultCycleDays < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cfg.DefaultCycleDays END
                END AS decimal(9, 1)) AS ExpectedCycleDays,
           CASE WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN N'Personal'
                WHEN cc.Gap IS NOT NULL THEN N'Category'
                ELSE N'Default' END AS CycleSource,
           DATEDIFF(day, b.LastSaleAt, t.T) AS DaysSinceLast,
           CASE WHEN e.LastAt >= DATEADD(day, -cfg.EngagementWindowDays, CAST(t.T AS datetime2)) THEN 1 ELSE 0 END AS Engaged,
           oc.OpenDays,
           rr.AvgRating AS RecentAvgRating, rr.Ratings,
           cfg.RecencyMultiplier, cfg.LostMultiplier, cfg.ComplaintTimeLimitDays, cfg.LowRatingThreshold, cfg.NewCustomerDays,
           t.T
    FROM buyers b
    CROSS JOIN cfg
    CROSS JOIN today t
    LEFT JOIN lastCategory lc ON lc.CustomerId = b.CustomerId
    LEFT JOIN categoryCycle cc ON cc.CategoryId = lc.CategoryId
    LEFT JOIN engagement e ON e.CustomerId = b.CustomerId
    LEFT JOIN openComplaints oc ON oc.CustomerId = b.CustomerId
    LEFT JOIN recentRating rr ON rr.CustomerId = b.CustomerId
),
flagged AS (
    SELECT m.*,
           CAST(CASE WHEN m.DaysSinceLast > m.LostMultiplier * m.ExpectedCycleDays THEN 1 ELSE 0 END AS bit) AS IsLost,
           CAST(CASE WHEN m.DaysSinceLast > m.RecencyMultiplier * m.ExpectedCycleDays AND m.Engaged = 0 THEN 1 ELSE 0 END AS bit) AS Overdue,
           CAST(CASE WHEN m.OpenDays > m.ComplaintTimeLimitDays THEN 1 ELSE 0 END AS bit) AS OpenComplaintPastLimit,
           CAST(CASE WHEN m.RecentAvgRating < m.LowRatingThreshold THEN 1 ELSE 0 END AS bit) AS LowRating
    FROM measured m
)
SELECT f.CustomerId,
       CAST(f.FirstSaleAt AS datetime2) AS FirstSaleAt,
       CAST(f.LastSaleAt AS datetime2) AS LastSaleAt,
       f.Receipts,
       CAST(f.LifetimeValue AS decimal(18, 2)) AS LifetimeValue,
       f.ExpectedCycleDays,
       f.CycleSource,
       f.DaysSinceLast,
       f.Overdue,
       f.OpenComplaintPastLimit,
       f.RecentAvgRating,
       CASE WHEN f.IsLost = 1 THEN N'Lost'
            WHEN f.Overdue = 1 OR f.OpenComplaintPastLimit = 1 OR f.LowRating = 1 THEN N'At risk'
            WHEN f.FirstSaleAt >= DATEADD(day, -f.NewCustomerDays, f.T) THEN N'New'
            ELSE N'Active' END AS Segment,
       NULLIF(CONCAT_WS(N' · ',
           CASE WHEN f.IsLost = 1 OR f.Overdue = 1 THEN
               CONCAT(N'No purchase in ', f.DaysSinceLast, N' days (usually every ', CAST(ROUND(f.ExpectedCycleDays, 0) AS int), N')') END,
           CASE WHEN f.OpenComplaintPastLimit = 1 THEN
               CONCAT(N'Complaint open ', f.OpenDays, N' days (limit ', f.ComplaintTimeLimitDays, N')') END,
           CASE WHEN f.LowRating = 1 THEN
               CASE WHEN f.Ratings = 1 THEN CONCAT(N'Last rating ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US'))
                    ELSE CONCAT(N'Last ', f.Ratings, N' ratings average ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US')) END END), N'') AS Reasons
FROM flagged f;
";

        internal const string ItemAvailabilityViewSql = @"
CREATE OR ALTER VIEW dbo.vw_ItemAvailability
AS
/*
  D17 (LAB-REQUIREMENTS.md §3.1): live stock status and waitlist count per active product and branch.
*/
WITH cfg AS (
    SELECT TOP (1) LowStockThreshold FROM dbo.TenantSettings WHERE SettingsId = 1
),
waitlists AS (
    SELECT ProductId, BranchId, COUNT(*) AS WaitingCount
    FROM dbo.Inquiries
    WHERE ProductId IS NOT NULL AND WaitlistStatus IN (N'Waiting', N'Contacted')
    GROUP BY ProductId, BranchId
)
SELECT p.ProductId,
       p.ProductCode,
       p.ProductName,
       p.CategoryId,
       c.Name AS CategoryName,
       c.Kind AS CategoryKind,
       b.BranchId,
       b.BranchName,
       ISNULL(i.QuantityOnHand, CAST(0 AS decimal(18,2))) AS QuantityOnHand,
       CASE WHEN c.Kind = N'Service' THEN N'Service'
            WHEN ISNULL(i.QuantityOnHand, 0) <= 0 THEN N'Out of stock'
            WHEN ISNULL(i.QuantityOnHand, 0) <= ISNULL(cfg.LowStockThreshold, 2) THEN N'Low stock'
            ELSE N'In stock' END AS StockStatus,
       ISNULL(w.WaitingCount, 0) AS WaitingCount,
       i.LastUpdatedAt
FROM dbo.Products p
CROSS JOIN dbo.Branches b
LEFT JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
LEFT JOIN dbo.Inventories i ON i.ProductId = p.ProductId AND i.BranchId = b.BranchId
LEFT JOIN waitlists w ON w.ProductId = p.ProductId AND w.BranchId = b.BranchId
LEFT JOIN cfg ON 1 = 1
WHERE p.IsActive = 1 AND b.IsActive = 1;
";
    }
}
