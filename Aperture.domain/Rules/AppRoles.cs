namespace Aperture.Domain.Rules
{
    public static class AppRoles
    {
        public const string Staff = "Staff";
        public const string Manager = "Manager";
        public const string AdminClient = "AdminClient";
        public const string SuperAdmin = "SuperAdmin";

        public static readonly string[] All = { Staff, Manager, AdminClient, SuperAdmin };
        public static readonly string[] TenantRoles = { Staff, Manager, AdminClient };
    }
}
