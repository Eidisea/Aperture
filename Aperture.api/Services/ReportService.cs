using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Api.Reports;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-05: locked operational &amp; BI PDF reports and preview counts; data reads live in IReportRepository.</summary>
    public sealed class ReportService
    {
        private readonly IReportRepository _repo;
        private readonly BiService _bi;
        private readonly IConfiguration _config;

        public ReportService(IReportRepository repo, BiService bi, IConfiguration config)
        {
            _repo = repo;
            _bi = bi;
            _config = config;
        }

        public async Task<IResult> OperationalPdfAsync(DateTime? from, DateTime? to, int? branchId, ClaimsPrincipal u, CancellationToken ct)
        {
            var (start, end, error) = DateRange(from, to, 30);
            if (error != null) return error;

            var data = await _repo.LoadOperationalDataAsync(u.RequireCompanyId(), u.Actor(), start, end, branchId, ct);
            if (data.IsError) return ToErrorResult(data.Error!);
            var pdf = OperationalReport.Build(data.Value!, u.GetCompanyName(), start, end, u.GetFullName(), _config["Reports:OwnerPassword"]);
            var file = $"Operational report {start:yyyy-MM-dd} to {end:yyyy-MM-dd}.pdf";
            return Results.File(pdf, "application/pdf", file);
        }

        public async Task<IResult> OperationalPreviewAsync(DateTime? from, DateTime? to, int? branchId, ClaimsPrincipal u, CancellationToken ct)
        {
            var (start, end, error) = DateRange(from, to, 30);
            if (error != null) return error;
            var res = await _repo.GetOperationalPreviewAsync(u.RequireCompanyId(), u.Actor(), start, end, branchId, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> BiPdfAsync(DateTime? from, DateTime? to, int? branchId, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!u.IsStandardOrUp()) return Forbidden("The BI report comes with the Standard and Premium plans.");
            var (start, end, error) = DateRangeMonths(from, to, 12);
            if (error != null) return error;

            var data = await _repo.LoadBiReportDataAsync(u.RequireCompanyId(), u.Actor(), start, end, branchId, ct);
            if (data.IsError) return ToErrorResult(data.Error!);
            var summary = await _bi.BuildAsync(u, start, end, data.Value!.ScopeBranch, ct);
            var pdf = BiReport.Build(data.Value!, summary, u.GetCompanyName(), u.GetFullName(), _config["Reports:OwnerPassword"]);
            return Results.File(pdf, "application/pdf", $"BI report {start:yyyy-MM-dd} to {end:yyyy-MM-dd}.pdf");
        }

        public async Task<IResult> BiPreviewAsync(DateTime? from, DateTime? to, int? branchId, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!u.IsStandardOrUp()) return Forbidden("The BI report comes with the Standard and Premium plans.");
            var (start, end, error) = DateRangeMonths(from, to, 12);
            if (error != null) return error;
            var res = await _repo.GetBiPreviewAsync(u.RequireCompanyId(), u.Actor(), start, end, branchId, BiService.GraphTitles.Length, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }
    }
}
