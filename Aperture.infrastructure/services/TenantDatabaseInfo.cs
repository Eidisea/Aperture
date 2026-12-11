namespace Aperture.infrastructure.services
{
    public class TenantDatabaseInfo
    {
        public string ServerName { get; set; } = string.Empty;

        public string DatabaseName { get; set; } = string.Empty;

        public string CredentialKey { get; set; } = string.Empty;

        public string? SqlUserId { get; set; }

        public string? SqlPasswordEnc { get; set; }
    }
}
