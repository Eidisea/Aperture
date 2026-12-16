using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-07: Gmail OAuth connection, promo settings/templates, eligibility, preview, send, retry, and send history.</summary>
    [Route("tenant/email")]
    public sealed class EmailController : TenantControllerBase
    {
        private readonly EmailService _email;

        public EmailController(EmailService email) => _email = email;

        [HttpGet("status")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> Status() =>
            _email.GetStatusAsync(User);

        [HttpPost("connect/start")]
        [Authorize(Policy = Policies.AdminClient)]
        public IResult ConnectStart([FromBody] ConnectStart body) =>
            _email.ConnectStart(body, User);

        [HttpPost("connect/finish")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> ConnectFinish([FromBody] ConnectFinish body, CancellationToken ct) =>
            _email.ConnectFinishAsync(body, User, ct);

        [HttpDelete("connect")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> Disconnect(CancellationToken ct) =>
            _email.DisconnectAsync(User, ct);

        [HttpPut("settings")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> UpdateSettings([FromBody] PromoSettingsSave body) =>
            _email.UpdateSettingsAsync(body, User);

        [HttpGet("templates")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> ListTemplates([FromQuery] bool? includeInactive, [FromQuery] int? page, [FromQuery] int? size) =>
            _email.ListTemplatesAsync(includeInactive, page, size, User);

        [HttpPost("templates")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> CreateTemplate([FromBody] TemplateSave body) =>
            _email.CreateTemplateAsync(body, User);

        [HttpPut("templates/{id:int}")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> UpdateTemplate(int id, [FromBody] TemplateSave body) =>
            _email.UpdateTemplateAsync(id, body, User);

        [HttpGet("templates/{id:int}/blocks")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> GetTemplateBlocks(int id, CancellationToken ct) =>
            _email.GetTemplateBlocksAsync(id, User, ct);

        [HttpPut("templates/{id:int}/blocks")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> SaveTemplateBlocks(int id, [FromBody] EmailBlockSet body, CancellationToken ct) =>
            _email.SaveTemplateBlocksAsync(id, body, User, ct);

        [HttpGet("templates/{id:int}/categories")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> GetTemplateCategories(int id, CancellationToken ct) =>
            _email.GetTemplateCategoriesAsync(id, User, ct);

        [HttpPut("templates/{id:int}/categories")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> SaveTemplateCategories(int id, [FromBody] TemplateCategoriesSave body, CancellationToken ct) =>
            _email.SaveTemplateCategoriesAsync(id, body, User, ct);

        [HttpPost("images")]
        [Authorize(Policy = Policies.AdminClient)]
        [RequestSizeLimit(1024 * 1024)]
        public Task<IResult> UploadImage(IFormFile? file, CancellationToken ct) =>
            _email.UploadImageAsync(file, User, ct);

        [HttpGet("images/{id:int}")]
        public Task<IResult> GetImage(int id, CancellationToken ct) =>
            _email.GetImageAsync(id, User, ct);

        [HttpGet("recipients")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> Recipients([FromQuery] string? customerIds) =>
            _email.RecipientsAsync(customerIds, User);

        [HttpPost("preview")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> Preview([FromBody] OfferRequest body) =>
            _email.PreviewAsync(body, HttpContext, User);

        [HttpPost("send")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> Send([FromBody] OfferRequest body, CancellationToken ct) =>
            _email.SendAsync(body, HttpContext, User, ct);

        [HttpPost("sends/{id:int}/retry")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> RetrySend(int id, CancellationToken ct) =>
            _email.RetrySendAsync(id, HttpContext, User, ct);

        /// <summary>Final round P7 (notes 6 and 7): why this email was sent, frozen at send time, and whether it converted.</summary>
        [HttpGet("sends/{id:int}/evidence")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> SendEvidence(int id, CancellationToken ct) =>
            _email.GetSendEvidenceAsync(id, User, ct);

        [HttpGet("sends")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> ListSends([FromQuery] int? actionId, [FromQuery] int? customerId) =>
            _email.ListSendsAsync(actionId, customerId, User);

        /// <summary>Final round P7 (D3=A): optional holdout control group and incremental promotion lift summary.</summary>
        [HttpGet("holdouts")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> Holdouts([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct) =>
            _email.GetHoldoutSummaryAsync(from, to, User, ct);
    }
}
