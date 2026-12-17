using System;
using System.Collections.Generic;
using System.Text;

namespace Aperture.Domain.Entities
{
    public class CompanyDatabase
    {
        public int CompanyDatabaseId { get; set; }

        public int CompanyId { get; set; }

        public string ServerName { get; set; } = string.Empty;

        public string DatabaseName { get; set; } = string.Empty;    

        public bool IsActive { get; set; } = true;

        public string CredentialKey { get; set; } = string.Empty;

        /// <summary>Per-tenant SQL login stored in MasterCrm (LF-R7 / SEC-06; falls back to config when null).</summary>
        public string? SqlUserId { get; set; }

        /// <summary>AES-256-GCM encrypted SQL password (SecretProtector v1:...; never plain text).</summary>
        public string? SqlPasswordEnc { get; set; }

        public Company? Company { get; set; }


    }
}
