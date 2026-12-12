using System.Text;
using System.Text.RegularExpressions;

namespace Aperture.Api.Services.Email
{
    /// <summary>
    /// RET-03 (review focus 4): where an email may go. Test mode is on unless the API's configuration turns it off. In test mode the
    /// allow-list is the signed-in user's own address plus Email:TestRecipients; an allow-listed address is used as is, any other
    /// goes to the signed-in user (or the first test recipient) with the real recipient named in the subject. Every send path
    /// (send and retry) calls Route; nothing else decides an address.
    /// </summary>
    public sealed class EmailRouter
    {
        private readonly bool _testMode;
        private readonly string? _userEmail;
        private readonly string[] _allow;

        public EmailRouter(EmailOptions options, string? signedInUserEmail)
        {
            _testMode = options.TestMode;
            _userEmail = string.IsNullOrWhiteSpace(signedInUserEmail) ? null : signedInUserEmail.Trim();
            _allow = options.TestRecipients.Concat(_userEmail == null ? Array.Empty<string>() : new[] { _userEmail })
                .Select(a => a.Trim()).Where(a => a.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        public bool TestMode => _testMode;

        /// <summary>In test mode with nobody to send to, nothing can be sent.</summary>
        public bool CanSend => !_testMode || _allow.Length > 0;

        public const string NoRecipientMessage = "Add a test recipient (see docs\\GMAIL-SETUP.md) before sending in test mode.";

        /// <summary>The address to use for this customer's email; subjectPrefix is "" or "[TEST for name@example.com] ".</summary>
        public string Route(string customerEmail, out string subjectPrefix)
        {
            subjectPrefix = "";
            if (!_testMode) return customerEmail;
            if (_allow.Length == 0) throw new InvalidOperationException(NoRecipientMessage);
            if (_allow.Contains(customerEmail.Trim(), StringComparer.OrdinalIgnoreCase)) return customerEmail.Trim();
            subjectPrefix = $"[TEST for {customerEmail.Trim()}] ";
            return _userEmail ?? _allow[0];
        }
    }

    /// <summary>The values a template's placeholders take for one customer.</summary>
    internal sealed record OfferValues(string FirstName, string StoreName, string LastCategory, string VoucherCode, string ValidUntil);

    /// <summary>Fills a template for one customer and writes the message Gmail sends (plain text, UTF-8, with unsubscribe headers).</summary>
    public static class EmailComposer
    {
        private static readonly Regex Placeholder = new(@"\{([A-Za-z]+)\}");

        /// <summary>Placeholders in the text that aren't one of the five the store can use ("{Frstname}"), for the template's checks.</summary>
        public static string[] UnknownPlaceholders(string text) =>
            Placeholder.Matches(text).Select(m => m.Value).Distinct()
                .Where(p => !Aperture.Domain.Entities.EmailTemplate.Placeholders.Contains(p)).ToArray();

        internal static string Fill(string text, OfferValues v) => Placeholder.Replace(text, m => m.Groups[1].Value switch
        {
            "FirstName" => v.FirstName, "StoreName" => v.StoreName, "LastCategory" => v.LastCategory,
            "VoucherCode" => v.VoucherCode, "ValidUntil" => v.ValidUntil, _ => m.Value
        });

        public static string FirstName(string fullName) => fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? fullName;

        /// <summary>The footer the template can't remove (RA 10173, Gmail's sender guidelines).</summary>
        public static string Footer(string storeName, string unsubscribeUrl) =>
            $"\r\n\r\n--\r\nYou received this because you agreed to offers from {storeName}. To stop them, open: {unsubscribeUrl}";

        /// <summary>Normalizes line breaks to CRLF and drops characters that could start a new header line.</summary>
        private static string OneLine(string s) => Regex.Replace(s, @"[\r\n]+", " ").Trim();

        public static string Mime(string to, string subject, string body, string unsubscribeUrl)
        {
            var text = Regex.Replace(body, @"\r\n|\r|\n", "\r\n");
            var b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(text), Base64FormattingOptions.InsertLineBreaks);
            return string.Join("\r\n",
                "To: " + OneLine(to),
                "Subject: =?UTF-8?B?" + Convert.ToBase64String(Encoding.UTF8.GetBytes(OneLine(subject))) + "?=",
                "MIME-Version: 1.0",
                "Content-Type: text/plain; charset=UTF-8",
                "Content-Transfer-Encoding: base64",
                "List-Unsubscribe: <" + OneLine(unsubscribeUrl) + ">",
                "List-Unsubscribe-Post: List-Unsubscribe=One-Click",
                "",
                b64);
        }

        /// <summary>B2: plain-text body generated from a template's blocks (stored in EmailTemplates.Body).</summary>
        public static string RenderPlainText(IReadOnlyList<Aperture.Domain.Models.Email.EmailBlockDto> blocks)
        {
            var parts = new List<string>();
            foreach (var b in blocks.OrderBy(x => x.SortOrder))
            {
                switch (b.Type)
                {
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.Heading:
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.Text:
                        if (!string.IsNullOrWhiteSpace(b.Text)) parts.Add(b.Text.Trim());
                        break;
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.HeaderImage:
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.Image:
                        if (!string.IsNullOrWhiteSpace(b.AltText)) parts.Add($"[{b.AltText.Trim()}]");
                        break;
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.Button:
                        if (!string.IsNullOrWhiteSpace(b.Text) && !string.IsNullOrWhiteSpace(b.LinkUrl))
                            parts.Add($"{b.Text.Trim()}: {b.LinkUrl.Trim()}");
                        break;
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.Divider:
                        parts.Add("---");
                        break;
                }
            }
            var plain = string.Join("\r\n\r\n", parts).Trim();
            return string.IsNullOrWhiteSpace(plain) ? " " : plain;
        }

        public static string ContentIdFor(int imageId) => $"img-{imageId}@aperture.local";

        /// <summary>B2: 600 px single-column table-based HTML email with inline styles, alt text, HTML button, and unsubscribe footer.</summary>
        internal static string RenderHtml(
            Aperture.Domain.Models.Email.EmailBlockSet set,
            OfferValues values,
            string storeName,
            string unsubscribeUrl,
            Func<int, string> imageSrc)
        {
            static string H(string? s) => System.Net.WebUtility.HtmlEncode(s ?? "");
            var sb = new StringBuilder(2048);
            sb.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"></head>");
            sb.Append("<body style=\"margin:0;padding:0;background-color:#F5F4F1;font-family:Segoe UI,Arial,Helvetica,sans-serif;color:#1C1917;\">");
            if (!string.IsNullOrWhiteSpace(set.PreviewText))
            {
                var pre = H(Fill(set.PreviewText.Trim(), values));
                sb.Append($"<div style=\"display:none;max-height:0;overflow:hidden;opacity:0;color:transparent;\">{pre}</div>");
            }
            sb.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"background-color:#F5F4F1;padding:24px 12px;\"><tr><td align=\"center\">");
            sb.Append("<table role=\"presentation\" width=\"600\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"width:600px;max-width:600px;background-color:#FFFFFF;border-radius:8px;overflow:hidden;border:1px solid #E7E5E4;\">");

            foreach (var b in set.Blocks.OrderBy(x => x.SortOrder))
            {
                switch (b.Type)
                {
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.HeaderImage:
                        if (b.ImageId is int hid)
                        {
                            var alt = H(Fill(b.AltText ?? "", values));
                            sb.Append($"<tr><td style=\"padding:0;line-height:0;\"><img src=\"{H(imageSrc(hid))}\" alt=\"{alt}\" width=\"600\" style=\"display:block;width:100%;max-width:600px;height:auto;border:0;\"></td></tr>");
                        }
                        break;
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.Heading:
                        sb.Append($"<tr><td style=\"padding:24px 32px 8px 32px;\"><h1 style=\"margin:0;font-size:22px;line-height:1.3;font-weight:600;color:#1C1917;\">{H(Fill(b.Text ?? "", values))}</h1></td></tr>");
                        break;
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.Text:
                    {
                        var bodyHtml = H(Fill(b.Text ?? "", values)).Replace("\r\n", "<br>").Replace("\n", "<br>");
                        sb.Append($"<tr><td style=\"padding:8px 32px 16px 32px;font-size:15px;line-height:1.6;color:#292524;\">{bodyHtml}</td></tr>");
                        break;
                    }
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.Image:
                        if (b.ImageId is int iid)
                        {
                            var alt = H(Fill(b.AltText ?? "", values));
                            sb.Append($"<tr><td style=\"padding:12px 32px;line-height:0;\"><img src=\"{H(imageSrc(iid))}\" alt=\"{alt}\" width=\"536\" style=\"display:block;width:100%;max-width:536px;height:auto;border:0;border-radius:6px;\"></td></tr>");
                        }
                        break;
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.Button:
                    {
                        var label = H(Fill(b.Text ?? "", values));
                        var url = H(b.LinkUrl ?? "");
                        sb.Append("<tr><td style=\"padding:16px 32px 24px 32px;\" align=\"left\">");
                        sb.Append($"<a href=\"{url}\" target=\"_blank\" style=\"display:inline-block;padding:12px 24px;background-color:#B45309;color:#FFFFFF;text-decoration:none;font-size:15px;font-weight:600;border-radius:6px;\">{label}</a>");
                        sb.Append("</td></tr>");
                        break;
                    }
                    case Aperture.Domain.Entities.EmailBlockTypeCodes.Divider:
                        sb.Append("<tr><td style=\"padding:12px 32px;\"><hr style=\"border:0;border-top:1px solid #E7E5E4;margin:0;\"></td></tr>");
                        break;
                }
            }

            sb.Append("<tr><td style=\"padding:20px 32px 28px 32px;border-top:1px solid #E7E5E4;background-color:#FAFAF9;font-size:12px;line-height:1.5;color:#78716C;\">");
            sb.Append($"You received this offer because you opted in to emails from <strong>{H(storeName)}</strong>. ");
            sb.Append($"<a href=\"{H(unsubscribeUrl)}\" style=\"color:#57534E;text-decoration:underline;\">Unsubscribe</a>");
            sb.Append("</td></tr></table></td></tr></table></body></html>");
            return sb.ToString();
        }

        /// <summary>B2: RFC 2045 multipart/alternative (plus multipart/related inline CID images when present) with unsubscribe headers.</summary>
        public static string MimeMultipart(
            string to,
            string subject,
            string plainBody,
            string htmlBody,
            IReadOnlyList<Aperture.Domain.Models.Email.EmailImageBinary> inlineImages,
            string unsubscribeUrl)
        {
            var altBoundary = "alt_" + Guid.NewGuid().ToString("N");
            var plainText = Regex.Replace(plainBody, @"\r\n|\r|\n", "\r\n");
            var plainB64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(plainText), Base64FormattingOptions.InsertLineBreaks);
            var htmlB64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(htmlBody), Base64FormattingOptions.InsertLineBreaks);

            var altSection = string.Join("\r\n",
                "--" + altBoundary,
                "Content-Type: text/plain; charset=UTF-8",
                "Content-Transfer-Encoding: base64",
                "",
                plainB64,
                "--" + altBoundary,
                "Content-Type: text/html; charset=UTF-8",
                "Content-Transfer-Encoding: base64",
                "",
                htmlB64,
                "--" + altBoundary + "--");

            var headers = new List<string>
            {
                "To: " + OneLine(to),
                "Subject: =?UTF-8?B?" + Convert.ToBase64String(Encoding.UTF8.GetBytes(OneLine(subject))) + "?=",
                "MIME-Version: 1.0",
                "List-Unsubscribe: <" + OneLine(unsubscribeUrl) + ">",
                "List-Unsubscribe-Post: List-Unsubscribe=One-Click"
            };

            if (inlineImages == null || inlineImages.Count == 0)
            {
                headers.Add($"Content-Type: multipart/alternative; boundary=\"{altBoundary}\"");
                headers.Add("");
                headers.Add(altSection);
                return string.Join("\r\n", headers);
            }

            var relBoundary = "rel_" + Guid.NewGuid().ToString("N");
            headers.Add($"Content-Type: multipart/related; boundary=\"{relBoundary}\"");
            headers.Add("");
            headers.Add("--" + relBoundary);
            headers.Add($"Content-Type: multipart/alternative; boundary=\"{altBoundary}\"");
            headers.Add("");
            headers.Add(altSection);

            foreach (var img in inlineImages)
            {
                var safeName = OneLine(img.FileName).Replace("\"", "");
                headers.Add("--" + relBoundary);
                headers.Add($"Content-Type: {OneLine(img.ContentType)}; name=\"{safeName}\"");
                headers.Add("Content-Transfer-Encoding: base64");
                headers.Add($"Content-ID: <{ContentIdFor(img.ImageId)}>");
                headers.Add($"Content-Disposition: inline; filename=\"{safeName}\"");
                headers.Add("");
                headers.Add(Convert.ToBase64String(img.Bytes, Base64FormattingOptions.InsertLineBreaks));
            }
            headers.Add("--" + relBoundary + "--");
            return string.Join("\r\n", headers);
        }

        public static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public static byte[] FromBase64Url(string s)
        {
            var b = s.Replace('-', '+').Replace('_', '/');
            return Convert.FromBase64String(b + new string('=', (4 - b.Length % 4) % 4));
        }

        /// <summary>The unsubscribe link's t: Base64url of "{companyId}:{token}". The token (a GUID) is the secret; the id finds the store.</summary>
        public static string UnsubscribeKey(int companyId, Guid token) => Base64Url(Encoding.UTF8.GetBytes($"{companyId}:{token:N}"));

        public static bool TryReadUnsubscribeKey(string? t, out int companyId, out Guid token)
        {
            companyId = 0; token = Guid.Empty;
            if (string.IsNullOrWhiteSpace(t) || t.Length > 100) return false;
            try
            {
                var parts = Encoding.UTF8.GetString(FromBase64Url(t)).Split(':');
                return parts.Length == 2 && int.TryParse(parts[0], out companyId) && Guid.TryParseExact(parts[1], "N", out token);
            }
            catch (FormatException) { return false; }
        }
    }
}
