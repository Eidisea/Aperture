using Aperture.Domain.Entities;

namespace Aperture.Domain.Entities.Shared.ReportsAndAnalytics
{
    /// <summary>Many-to-many junction linking an email template to the product categories it promotes (Note 1 & Note 6).</summary>
    public sealed class EmailTemplateCategory
    {
        public int TemplateId { get; set; }
        public int CategoryId { get; set; }

        public EmailTemplate? Template { get; set; }
        public ProductCategory? Category { get; set; }
    }
}
