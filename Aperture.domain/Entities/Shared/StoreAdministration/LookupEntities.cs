namespace Aperture.Domain.Entities
{
    /// <summary>MasterCrm lookup table for Companies.Status (D3).</summary>
    public class CompanyStatusLookup
    {
        public string StatusCode { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public short SortOrder { get; set; }
    }

    public abstract class TenantLookupBase
    {
        public string Code { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public short SortOrder { get; set; }
    }

    public class PaymentMethodLookup : TenantLookupBase { }
    public class InquiryChannelLookup : TenantLookupBase { }
    public class InquiryStatusLookup : TenantLookupBase { }
    public class WaitlistStatusLookup : TenantLookupBase { }
    public class ComplaintPriorityLookup : TenantLookupBase { }
    public class ComplaintStatusLookup : TenantLookupBase { }
    public class RetentionStatusLookup : TenantLookupBase { }
    public class InsightSourceLookup : TenantLookupBase { }
    public class EmailSendStatusLookup : TenantLookupBase { }
    public class CustomFieldTypeLookup : TenantLookupBase { }
    public class CategoryKindLookup : TenantLookupBase { }
    public class GmailConnectionStatusLookup : TenantLookupBase { }
    public class RestockStatusLookup : TenantLookupBase { }
}
