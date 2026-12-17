using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
{
    /// <summary>
    /// U8 (redesign spec, Email builder): a template as a column of blocks with images. The routes come with backend step
    /// B2 (prompts\05). Until the API answers them, <see cref="ProbeAsync"/> returns false and Store settings â€º Email keeps
    /// the plain-text editor only. Images are shrunk here to 1200 px wide before upload; the API checks type and size again.
    /// </summary>
    public sealed class EmailBuilderClient
    {
        public static readonly string[] BlockTypes = { "Header image", "Heading", "Text", "Image", "Button", "Divider" };
        public static readonly string[] Placeholders = { "FirstName", "StoreName", "LastCategory", "VoucherCode", "ValidUntil" };

        /// <summary>Customers for the "Preview as" picker.</summary>
        public Task<IList<PickItem>> CustomerPicksAsync(string q, CancellationToken ct) => Lookups.CustomerPicksAsync(q, ct);
        public const int MaxImageWidth = 1200, MaxImageBytes = 409600, MaxPreviewText = 150, MaxText = 2000;

        private readonly Dictionary<int, string> _imageData = new Dictionary<int, string>();   // imageId -> data: URI, for the preview

        /// <summary>Does this API have blocks (B2)? A 404 on the blocks route means no.</summary>
        public static async Task<bool> ProbeAsync(int templateId)
        {
            try { await ApiClient.GetAsync<EmailBlockSet>($"tenant/email/templates/{templateId}/blocks"); return true; }
            catch (ApiException ex) when (ex.StatusCode == 404 || ex.StatusCode == 405 || ex.StatusCode == 0) { return false; }
        }

        public Task<EmailBlockSet> BlocksAsync(int templateId) => ApiClient.GetAsync<EmailBlockSet>($"tenant/email/templates/{templateId}/blocks");

        /// <summary>Saves after the client checks; the API replaces all blocks in one transaction and rewrites the plain text.</summary>
        public Task SaveAsync(int templateId, string subject, EmailBlockSet set)
        {
            var problem = Check(subject, set);
            if (problem != null) throw new InputException(problem.Item1, problem.Item2);
            short order = 1;
            var body = new EmailBlockSet
            {
                PreviewText = string.IsNullOrWhiteSpace(set.PreviewText) ? null : set.PreviewText.Trim(),
                Blocks = set.Blocks.Select(b => new EmailBlock
                {
                    Type = b.Type, SortOrder = order++, Text = Blank(b.Text), ImageId = b.ImageId, AltText = Blank(b.AltText), LinkUrl = Blank(b.LinkUrl)
                }).ToList()
            };
            return ApiClient.PutAsync($"tenant/email/templates/{templateId}/blocks", body);
        }

        private static string Blank(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        /// <summary>The first problem with the template as the API would see it: (field, message), or null.</summary>
        public static Tuple<string, string> Check(string subject, EmailBlockSet set)
        {
            var unknown = UnknownPlaceholders(new[] { subject, set.PreviewText }.Concat(set.Blocks.SelectMany(b => new[] { b.Text, b.AltText }))).ToList();
            if (unknown.Count > 0) return Tuple.Create("text", $"Unknown placeholder {string.Join(", ", unknown.Select(u => "{" + u + "}"))}. Use {string.Join(" ", Placeholders.Select(p => "{" + p + "}"))}.");
            if ((set.PreviewText ?? "").Trim().Length > MaxPreviewText) return Tuple.Create("previewText", $"Keep the preview text under {MaxPreviewText} characters.");
            if (set.Blocks.Count == 0) return Tuple.Create("blocks", "Add at least one block.");
            for (var i = 0; i < set.Blocks.Count; i++)
            {
                var b = set.Blocks[i];
                var at = $"Block {i + 1} ({b.Type})";
                switch (b.Type)
                {
                    case "Header image":
                    case "Image":
                        if (b.ImageId == null) return Tuple.Create("image:" + i, $"{at}: choose an image.");
                        if (string.IsNullOrWhiteSpace(b.AltText)) return Tuple.Create("alt:" + i, $"{at}: describe the image for mail apps that hide images.");
                        break;
                    case "Heading":
                    case "Text":
                        if (string.IsNullOrWhiteSpace(b.Text)) return Tuple.Create("text:" + i, $"{at}: write the text or remove the block.");
                        break;
                    case "Button":
                        if (string.IsNullOrWhiteSpace(b.Text)) return Tuple.Create("text:" + i, $"{at}: write the button's label.");
                        if (!(b.LinkUrl ?? "").Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase) || !Uri.IsWellFormedUriString(b.LinkUrl.Trim(), UriKind.Absolute))
                            return Tuple.Create("link:" + i, $"{at}: the link must be a full address starting with https://");
                        break;
                }
                if ((b.Text ?? "").Length > MaxText) return Tuple.Create("text:" + i, $"{at}: keep it under {MaxText:N0} characters.");
            }
            return null;
        }

        public static IEnumerable<string> UnknownPlaceholders(IEnumerable<string> texts) =>
            texts.Where(t => t != null).SelectMany(t => Regex.Matches(t, @"\{(\w+)\}").Cast<Match>().Select(m => m.Groups[1].Value))
                 .Where(p => !Placeholders.Contains(p)).Distinct();

        // ---------------- images ----------------

        /// <summary>
        /// Reads a JPEG or PNG, shrinks it to 1200 px wide, keeps it under 400 KB (JPEG quality steps down; a large PNG
        /// becomes a JPEG on white), and uploads it. Returns the image and its data: URI for the preview.
        /// </summary>
        public async Task<EmailImageInfo> UploadAsync(string path)
        {
            var (bytes, type) = Prepare(path);
            var info = await ApiClient.PostFileAsync<EmailImageInfo>("tenant/email/images", bytes, Path.GetFileNameWithoutExtension(path) + (type == "image/png" ? ".png" : ".jpg"), type);
            if (info != null) _imageData[info.ImageId] = $"data:{type};base64,{Convert.ToBase64String(bytes)}";
            return info;
        }

        public static (byte[] Bytes, string ContentType) Prepare(string path)
        {
            byte[] raw;
            try { raw = File.ReadAllBytes(path); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { throw new InputException("image", "That file can't be opened. Choose another image."); }
            var isPng = raw.Length > 8 && raw[0] == 0x89 && raw[1] == 0x50 && raw[2] == 0x4E && raw[3] == 0x47;
            var isJpeg = raw.Length > 3 && raw[0] == 0xFF && raw[1] == 0xD8 && raw[2] == 0xFF;
            if (!isPng && !isJpeg) throw new InputException("image", "Choose a JPEG or PNG image.");
            using (var source = Image.FromStream(new MemoryStream(raw)))
            {
                if (source.Width <= MaxImageWidth && raw.Length <= MaxImageBytes) return (raw, isPng ? "image/png" : "image/jpeg");
                var width = Math.Min(MaxImageWidth, source.Width);
                var height = Math.Max(1, (int)Math.Round(source.Height * (double)width / source.Width));
                using (var scaled = new Bitmap(width, height))
                {
                    using (var g = Graphics.FromImage(scaled))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        if (!isPng) g.Clear(Color.White);
                        g.DrawImage(source, 0, 0, width, height);
                    }
                    if (isPng)
                    {
                        var png = Encode(scaled, ImageFormat.Png, null);
                        if (png.Length <= MaxImageBytes) return (png, "image/png");
                        using (var flat = new Bitmap(width, height))
                        {
                            using (var g = Graphics.FromImage(flat)) { g.Clear(Color.White); g.DrawImage(scaled, 0, 0); }
                            return (Jpeg(flat), "image/jpeg");
                        }
                    }
                    return (Jpeg(scaled), "image/jpeg");
                }
            }
        }

        private static byte[] Jpeg(Bitmap bitmap)
        {
            foreach (var quality in new long[] { 85, 75, 65, 55 })
            {
                var bytes = Encode(bitmap, ImageFormat.Jpeg, quality);
                if (bytes.Length <= MaxImageBytes) return bytes;
            }
            throw new InputException("image", "That image is still over 400 KB after shrinking. Choose a simpler or smaller image.");
        }

        private static byte[] Encode(Bitmap bitmap, ImageFormat format, long? quality)
        {
            using (var ms = new MemoryStream())
            {
                if (quality == null) bitmap.Save(ms, format);
                else
                {
                    var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                    using (var p = new EncoderParameters(1)) { p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality.Value); bitmap.Save(ms, codec, p); }
                }
                return ms.ToArray();
            }
        }

        /// <summary>The image as a data: URI for the preview (fetched once, then kept).</summary>
        public async Task<string> ImageDataAsync(int imageId)
        {
            if (_imageData.TryGetValue(imageId, out var uri)) return uri;
            var bytes = await ApiClient.GetBytesAsync($"tenant/email/images/{imageId}");
            var type = bytes.Length > 3 && bytes[0] == 0x89 ? "image/png" : "image/jpeg";
            return _imageData[imageId] = $"data:{type};base64,{Convert.ToBase64String(bytes)}";
        }

        /// <summary>The API's preview HTML with its image URLs replaced by data: URIs, so the preview needs no sign-in of its own.</summary>
        public async Task<string> InlineImagesAsync(string html)
        {
            if (string.IsNullOrEmpty(html)) return html;
            var ids = Regex.Matches(html, @"tenant/email/images/(\d+)").Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)).Distinct().ToList();
            foreach (var id in ids)
            {
                try { html = Regex.Replace(html, @"[^""'\s]*tenant/email/images/" + id + @"\b", await ImageDataAsync(id)); }
                catch (ApiException) { }
            }
            return html;
        }

        // ---------------- the draft preview ----------------

        /// <summary>Sample values for the draft preview (the real preview fills them per customer).</summary>
        public static readonly Dictionary<string, string> Sample = new Dictionary<string, string>
        {
            ["FirstName"] = "Maria", ["StoreName"] = Session.CompanyName, ["LastCategory"] = "Mirrorless cameras",
            ["VoucherCode"] = "COMEBACK10", ["ValidUntil"] = DateTime.Today.AddDays(14).ToString("MMMM d, yyyy"),
        };

        public static string Fill(string text) =>
            Regex.Replace(text ?? "", @"\{(\w+)\}", m => Sample.TryGetValue(m.Groups[1].Value, out var v) ? v ?? "" : m.Value);

        /// <summary>
        /// A draft of the email the way B2 builds it (600 px single column, tables, inline styles, the store's footer), from
        /// the blocks being edited, so the preview follows typing before anything is saved. Each block carries its index;
        /// clicking it posts that index back so the editor selects the block.
        /// </summary>
        public async Task<string> DraftHtmlAsync(string subject, EmailBlockSet set, bool phone, int selected)
        {
            string esc(string s) => WebUtility.HtmlEncode(Fill(s)).Replace("\n", "<br>");
            var rows = new StringBuilder();
            for (var i = 0; i < set.Blocks.Count; i++)
            {
                var b = set.Blocks[i];
                var outline = i == selected ? "outline:2px solid #E0A526;outline-offset:-2px;" : "";
                string cell;
                switch (b.Type)
                {
                    case "Header image":
                    case "Image":
                        var src = b.ImageId == null ? null : await SafeImageAsync(b.ImageId.Value);
                        cell = src == null
                            ? $"<div style=\"background:#ECEEF0;color:#6B7178;font:13px Arial;text-align:center;padding:48px 16px\">{(b.Type == "Header image" ? "Header image" : "Image")}: choose a file</div>"
                            : $"<img src=\"{src}\" alt=\"{WebUtility.HtmlEncode(b.AltText ?? "")}\" width=\"{(b.Type == "Header image" ? 600 : 552)}\" style=\"display:block;width:100%;height:auto;border:0\">";
                        if (b.Type == "Image") cell = $"<div style=\"padding:8px 24px\">{cell}</div>";
                        break;
                    case "Heading":
                        cell = $"<h1 style=\"margin:0;padding:20px 24px 4px;font:600 22px/1.3 Arial,sans-serif;color:#1F2328\">{esc(b.Text)}</h1>";
                        break;
                    case "Button":
                        cell = $"<div style=\"padding:12px 24px 20px\"><a href=\"#\" style=\"display:inline-block;background:#2B2F33;color:#FFFFFF;font:600 14px Arial,sans-serif;text-decoration:none;padding:12px 22px;border-radius:8px\">{esc(b.Text)}</a></div>";
                        break;
                    case "Divider":
                        cell = "<div style=\"padding:12px 24px\"><div style=\"border-top:1px solid #E1E4E8\"></div></div>";
                        break;
                    default:
                        cell = $"<p style=\"margin:0;padding:8px 24px;font:14px/1.55 Arial,sans-serif;color:#3A3F45\">{esc(b.Text)}</p>";
                        break;
                }
                rows.Append($"<tr><td data-b=\"{i}\" style=\"cursor:pointer;{outline}\">{cell}</td></tr>");
            }
            var store = WebUtility.HtmlEncode(Session.CompanyName ?? "");
            var width = phone ? 375 : 600;
            var inbox = $"<div style=\"max-width:{width}px;margin:0 auto 12px;background:#fff;border:1px solid #E1E4E8;border-radius:10px;padding:10px 14px;font:13px Arial,sans-serif\">" +
                        $"<div style=\"font-weight:600;color:#1F2328\">{store}</div><div style=\"color:#1F2328\">{esc(subject)}</div>" +
                        $"<div style=\"color:#6B7178;white-space:nowrap;overflow:hidden;text-overflow:ellipsis\">{esc(set.PreviewText)}</div></div>";
            return "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"></head>" +
                   "<body style=\"margin:0;padding:20px 12px;background:#F2F3F5\">" + inbox +
                   $"<table role=\"presentation\" width=\"{width}\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:0 auto;width:{width}px;max-width:100%;background:#FFFFFF;border-radius:10px;overflow:hidden\">" +
                   rows +
                   $"<tr><td style=\"padding:20px 24px;font:12px/1.5 Arial,sans-serif;color:#6B7178;border-top:1px solid #E1E4E8\">{store}<br><a href=\"#\" style=\"color:#6B7178\">Unsubscribe</a> from these offers</td></tr>" +
                   "</table><script>document.addEventListener('click',function(e){var t=e.target.closest('[data-b]');e.preventDefault();if(t&&window.chrome&&chrome.webview)chrome.webview.postMessage(t.getAttribute('data-b'));});</script></body></html>";
        }

        private async Task<string> SafeImageAsync(int id)
        {
            try { return await ImageDataAsync(id); } catch (ApiException) { return null; }
        }

        /// <summary>The real email for one customer: POST /tenant/email/preview, with its images inlined.</summary>
        public async Task<EmailPreview> PreviewForAsync(int templateId, int customerId)
        {
            var list = await ApiClient.PostAsync<List<EmailPreview>>("tenant/email/preview", new EmailOfferRequest
            {
                TemplateId = templateId, CustomerIds = new List<int> { customerId },
                VoucherCode = Sample["VoucherCode"], ValidUntil = DateTime.Today.AddDays(14),
            });
            var p = list?.FirstOrDefault();
            if (p != null) p.Html = await InlineImagesAsync(p.Html);
            return p;
        }
    }
}
