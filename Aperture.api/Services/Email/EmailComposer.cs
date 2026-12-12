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
