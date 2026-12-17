namespace Aperture.Domain.Models.Auth
{
    /// <summary>Username and password. CompanyCode is ignored (kept so older clients still sign in).</summary>
    public sealed record LoginRequest(string Username, string Password, string? CompanyCode = null);

    public sealed record LoginResponse(
        string Token, DateTime ExpiresAt, string UserId, string Username, string FullName, string Role,
        int? CompanyId, string? CompanyCode, string? CompanyName, string? PlanCode, int BranchId,
        DateTime? SubscriptionStart = null, DateTime? SubscriptionEnd = null, bool MustChangePassword = false,
        bool MustAcceptTerms = false, string? CurrentTermsVersion = null);

    /// <summary>The signed-in user's own password change (the user card's Change password).</summary>
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    /// <summary>Verified user + company snapshot returned by IAuthRepository for JWT creation.</summary>
    public sealed record AuthenticatedUser(
        string UserId, string ShortName, string FullName, string Role, int BranchId,
        bool MustChangePassword, int? CompanyId, string? CompanyCode, string? CompanyName,
        string? PlanCode, DateTime? SubscriptionStart, DateTime? SubscriptionEnd,
        bool MustAcceptTerms = false, string? CurrentTermsVersion = null);

    /// <summary>GET /auth/terms/current: active platform Terms of Service and RA 10173 Data Privacy Policy.</summary>
    public sealed record TermsVersionDto(
        string VersionCode, string Title, string SummaryBullets, string ContentMarkdown,
        DateTime EffectiveAt, bool AlreadyAccepted);

    /// <summary>POST /auth/terms/accept: user clickwrap acceptance payload.</summary>
    public sealed record AcceptTermsRequest(string? VersionCode, string? AppVersion = null);

    public sealed record AcceptTermsResult(string VersionCode, DateTime AcceptedAt);
}
