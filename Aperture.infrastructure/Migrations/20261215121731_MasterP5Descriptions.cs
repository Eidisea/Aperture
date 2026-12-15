using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MasterP5Descriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DECLARE @desc TABLE (Tbl nvarchar(128) NOT NULL, Txt nvarchar(400) NOT NULL);
INSERT INTO @desc (Tbl, Txt) VALUES
(N'Plans', N'Subscription tier catalog (BASIC, STANDARD, PREMIUM) with monthly fee (UC-09).'),
(N'CompanyStatuses', N'Lookup of tenant lifecycle statuses (Active, Suspended) (UC-09).'),
(N'Companies', N'Registered CRM tenant stores, subscription plans, dates, and status (UC-09/UC-10).'),
(N'CompanyDatabases', N'Per-tenant SQL Server routing and AES-256-GCM encrypted SQL logins (LF-R7).'),
(N'AspNetUsers', N'Platform-wide Identity accounts (SuperAdmin, AdminClient, Manager, Staff) with CompanyId and BranchId.'),
(N'AspNetRoles', N'ASP.NET Core Identity role catalog.'),
(N'AspNetUserRoles', N'Many-to-many junction assigning Identity roles to users.'),
(N'AspNetUserClaims', N'ASP.NET Core Identity user claims.'),
(N'AspNetUserLogins', N'ASP.NET Core Identity external login mappings.'),
(N'AspNetUserTokens', N'ASP.NET Core Identity authentication tokens.'),
(N'AspNetRoleClaims', N'ASP.NET Core Identity role claims.');

DECLARE @t nvarchar(128), @v nvarchar(400);
DECLARE dcur CURSOR LOCAL FAST_FORWARD FOR SELECT Tbl, Txt FROM @desc;
OPEN dcur;
FETCH NEXT FROM dcur INTO @t, @v;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.' + @t) AND minor_id = 0 AND name = N'MS_Description')
        EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
    ELSE
        EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
    FETCH NEXT FROM dcur INTO @t, @v;
END;
CLOSE dcur; DEALLOCATE dcur;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
