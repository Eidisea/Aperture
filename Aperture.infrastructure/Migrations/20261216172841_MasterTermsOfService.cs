using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MasterTermsOfService : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TermsVersions",
                columns: table => new
                {
                    TermsVersionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VersionCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SummaryBullets = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ContentMarkdown = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EffectiveAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                        .Annotation("Relational:DefaultConstraintName", "DF_TermsVersions_IsCurrent"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                        .Annotation("Relational:DefaultConstraintName", "DF_TermsVersions_CreatedAt")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TermsVersions", x => x.TermsVersionId);
                });

            migrationBuilder.CreateTable(
                name: "UserTermsAcceptances",
                columns: table => new
                {
                    AcceptanceId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TermsVersionId = table.Column<int>(type: "int", nullable: false),
                    AcceptedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                        .Annotation("Relational:DefaultConstraintName", "DF_UserTermsAcceptances_AcceptedAt"),
                    AppVersion = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserTermsAcceptances", x => x.AcceptanceId);
                    table.ForeignKey(
                        name: "FK_UserTermsAcceptances_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserTermsAcceptances_TermsVersions_TermsVersionId",
                        column: x => x.TermsVersionId,
                        principalTable: "TermsVersions",
                        principalColumn: "TermsVersionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UQ_TermsVersions_SingleCurrent",
                table: "TermsVersions",
                column: "IsCurrent",
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UQ_TermsVersions_VersionCode",
                table: "TermsVersions",
                column: "VersionCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserTermsAcceptances_TermsVersionId",
                table: "UserTermsAcceptances",
                column: "TermsVersionId");

            migrationBuilder.CreateIndex(
                name: "UQ_UserTermsAcceptances_User_Version",
                table: "UserTermsAcceptances",
                columns: new[] { "UserId", "TermsVersionId" },
                unique: true);

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM dbo.TermsVersions WHERE VersionCode = N'2026.1')
BEGIN
    INSERT dbo.TermsVersions (VersionCode, Title, SummaryBullets, ContentMarkdown, EffectiveAt, IsCurrent)
    VALUES (
        N'2026.1',
        N'Aperture CRM Terms of Service & RA 10173 Data Privacy Policy',
        N'• Customer records, phone numbers, emails, and receipts are confidential under Republic Act No. 10173 (Philippine Data Privacy Act of 2012).' + CHAR(10) +
        N'• Promotional emails may only be sent to customers with recorded opt-in consent and must honor instant opt-out / unsubscribe requests.' + CHAR(10) +
        N'• All logins, rule edits, retention actions, email sends, and voided transactions are immutably audited under your user account.' + CHAR(10) +
        N'• You may only access data belonging to your assigned store and branch; never export or share credentials or customer PII.',
        N'# Aperture CRM Terms of Service & RA 10173 Data Privacy Policy (Version 2026.1)' + CHAR(10) + CHAR(10) +
        N'## 1. Confidentiality & Republic Act No. 10173 (Data Privacy Act of 2012)' + CHAR(10) +
        N'All customer personal information (names, mobile numbers, email addresses, purchase histories, complaints, and ratings) stored in Aperture CRM is processed strictly for legitimate retail service, warranty/repair support, and consented retention outreach. Staff and managers must not export, photograph, or disclose customer PII outside authorized store operations.' + CHAR(10) + CHAR(10) +
        N'## 2. Acceptable Use of Promotional & Retention Communications' + CHAR(10) +
        N'Promotional offers sent through Aperture CRM require explicit customer opt-in recorded with source and timestamp. Store personnel must never bypass cooldown limits, daily caps, or opt-out/unsubscribe flags.' + CHAR(10) + CHAR(10) +
        N'## 3. Immutable Audit Accountability' + CHAR(10) +
        N'Every sign-in, retention rule edit, action creation, email send, voided receipt, and stock adjustment is recorded under your authenticated account and retained for operational and regulatory auditability.' + CHAR(10) + CHAR(10) +
        N'## 4. Account Security & Tenant Isolation' + CHAR(10) +
        N'Credentials are personal and non-transferable. You agree to protect your password and immediately report suspected unauthorized access to your Admin Client or Platform SuperAdmin.',
        '2026-12-16T00:00:00',
        1
    );
END

DECLARE @curId int = (SELECT TOP (1) TermsVersionId FROM dbo.TermsVersions WHERE VersionCode = N'2026.1');
IF @curId IS NOT NULL
BEGIN
    INSERT dbo.UserTermsAcceptances (UserId, TermsVersionId, AppVersion, UserAgent)
    SELECT u.Id, @curId, N'seed-2026.1', N'Pre-existing demo seed account'
    FROM dbo.AspNetUsers u
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.UserTermsAcceptances a WHERE a.UserId = u.Id AND a.TermsVersionId = @curId
    );
END

DECLARE @d TABLE (t sysname, v nvarchar(400));
INSERT @d VALUES
 (N'TermsVersions', N'Platform-wide Terms of Service and RA 10173 Data Privacy Policy versions (IsCurrent = 1 marks the active clickwrap version).'),
 (N'UserTermsAcceptances', N'Immutable audit record of each user clickwrap acceptance of a TermsVersions policy.');
DECLARE @t sysname, @v nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT t, v FROM @d;
OPEN c; FETCH NEXT FROM c INTO @t, @v;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.' + @t) AND minor_id = 0 AND name = N'MS_Description')
        EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
    ELSE
        EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
    FETCH NEXT FROM c INTO @t, @v;
END
CLOSE c; DEALLOCATE c;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserTermsAcceptances");

            migrationBuilder.DropTable(
                name: "TermsVersions");
        }
    }
}
