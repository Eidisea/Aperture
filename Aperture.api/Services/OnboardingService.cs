using Aperture.Api.Auth;
using Aperture.Infrastructure.Security;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>
    /// UC-09 Mode B Onboarding (LF-R4, LF-R7): validates input, encrypts the SQL password with SecretProtector,
    /// and delegates connectivity check, tenant schema migration + default seeds, and Master/Identity creation to IOnboardingRepository.
    /// </summary>
    public sealed class OnboardingService
    {
        private readonly IOnboardingRepository _repo;
        private readonly IConfiguration _config;

        public OnboardingService(IOnboardingRepository repo, IConfiguration config)
        {
            _repo = repo;
            _config = config;
        }

        public async Task<IResult> OnboardModeBAsync(TenantOnboardRequest body, CancellationToken ct = default)
        {
            var code = Clean(body.CompanyCode)?.ToUpperInvariant();
            var name = Clean(body.CompanyName);
            var planCode = (Clean(body.PlanCode) ?? "").ToUpperInvariant();
            var adminFull = Clean(body.AdminFullName);
            var adminRaw = Clean(body.AdminUsername);
            var server = Clean(body.ServerName);
            var database = Clean(body.DatabaseName);
            var sqlUser = Clean(body.SqlUserId);
            var sqlPass = body.SqlPassword;

            var errors = new Dictionary<string, string[]>();
            if (code == null || code.Length > 20 || !code.All(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_'))
                errors["companyCode"] = new[] { "Enter a company code using letters, numbers, dashes or underscores (20 chars max)." };
            if (name == null || name.Length > 150)
                errors["companyName"] = new[] { "Enter a company name (150 characters or fewer)." };
            if (string.IsNullOrEmpty(planCode))
                errors["planCode"] = new[] { "Pick a subscription plan." };
            if (body.SubscriptionStart == null)
                errors["subscriptionStart"] = new[] { "Enter a subscription start date." };
            if (body.SubscriptionEnd == null)
                errors["subscriptionEnd"] = new[] { "Enter a subscription end date." };
            else if (body.SubscriptionStart != null && body.SubscriptionEnd.Value.Date < body.SubscriptionStart.Value.Date)
                errors["subscriptionEnd"] = new[] { "Subscription end date must be on or after the start date." };
            if (adminFull == null || adminFull.Length > 100)
                errors["adminFullName"] = new[] { "Enter the first Admin Client's full name (100 characters or fewer)." };
            if (adminRaw == null || adminRaw.Length > 40 || !adminRaw.All(ch => char.IsLetterOrDigit(ch) || ch is '.' or '-' or '_'))
                errors["adminUsername"] = new[] { "Use letters, numbers, dots, dashes or underscores, 40 at most." };
            if (server == null || server.Length > 200)
                errors["serverName"] = new[] { "Enter the SQL server name." };
            if (database == null || database.Length > 128)
                errors["databaseName"] = new[] { "Enter the SQL database name." };
            if (sqlUser == null || sqlUser.Length > 128)
                errors["sqlUserId"] = new[] { "Enter the tenant SQL login user ID." };
            if (string.IsNullOrWhiteSpace(sqlPass))
                errors["sqlPassword"] = new[] { "Enter the tenant SQL login password." };

            if (errors.Count > 0) return ValidationErrors(errors);

            var protector = SecretProtector.FromBase64(_config[SecretProtector.ConfigKey]);
            if (protector == null)
                return Results.Problem($"Server encryption key ({SecretProtector.ConfigKey}) is not configured.", statusCode: 503);

            var encryptedPassword = protector.Protect(sqlPass!);
            var tempPassword = PasswordGenerator.TemporaryPassword();

            var res = await _repo.OnboardModeBAsync(
                code!,
                name!,
                planCode,
                body.SubscriptionStart!.Value.Date,
                body.SubscriptionEnd!.Value.Date,
                adminFull!,
                adminRaw!,
                server!,
                database!,
                sqlUser!,
                sqlPass!,
                encryptedPassword,
                tempPassword,
                ct);

            return res.IsError
                ? ToErrorResult(res.Error!)
                : Results.Created($"/master/tenants/{res.Value!.Tenant.Tenant.CompanyId}", res.Value);
        }
    }
}
