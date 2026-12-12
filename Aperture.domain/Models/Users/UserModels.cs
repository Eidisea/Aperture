namespace Aperture.Domain.Models.Users
{
    /// <summary>Add user (plan 5.11, LF-R1): full name, username (suggested), role, optional branchId (defaults to 1).</summary>
    public sealed record UserCreate(string? Username, string? FullName, string? Role, int? BranchId = null);

    /// <summary>Edit user (LF-R1): full name, role, and branch assignment.</summary>
    public sealed record UserUpdate(string? FullName, string? Role, int? BranchId = null);

    /// <summary>The new user and their temporary password: returned once, never stored in plain text.</summary>
    public sealed record UserCreated(UserView User, string TemporaryPassword);

    public sealed record UserView(string UserId, string Username, string FullName, string Role, bool IsActive, int BranchId,
        DateTime? LastSignInAt = null, string? BranchName = null);
}
