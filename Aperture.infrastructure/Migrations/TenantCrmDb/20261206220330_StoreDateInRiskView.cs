using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <summary>
    /// Appendix E2: vw_CustomerRisk counts days from the store's date (UTC+08:00, the same as StoreClock), not from the database
    /// server's clock, which runs on UTC+01:00 and is still on yesterday until 07:00 in the store. Only the view's today changes.
    /// </summary>
    public partial class StoreDateInRiskView : Migration
    {
        private const string ServerToday = "SELECT CAST(GETDATE() AS date) AS T";
        private const string StoreToday = "SELECT CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'Singapore Standard Time' AS date) AS T";

        /// <summary>dbo.vw_CustomerRisk as of this migration: the Retention migration's view with the store's today.</summary>
        internal static readonly string CustomerRiskView = Replaced(Retention.CustomerRiskView, ServerToday, StoreToday);

        private static string Replaced(string view, string from, string to)
        {
            var at = view.IndexOf(from, StringComparison.Ordinal);
            if (at < 0 || view.IndexOf(from, at + from.Length, StringComparison.Ordinal) >= 0)
                throw new InvalidOperationException("vw_CustomerRisk does not have exactly one '" + from + "'.");
            return view.Replace(from, to);
        }

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(CustomerRiskView);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(Retention.CustomerRiskView);
        }
    }
}
