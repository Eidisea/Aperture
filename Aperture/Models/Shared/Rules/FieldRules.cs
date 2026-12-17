using System.Linq;
using System.Text.RegularExpressions;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.Rules
{
    /// <summary>
    /// The field rules every form shares (STR-05): each exists once, so Add contact and the quick New contact box
    /// accept and refuse the same mobile numbers. A rule returns the message to show, or null when the value is fine.
    /// </summary>
    public static class FieldRules
    {
        /// <summary>Only the digits: "0917 555 0142" gives "09175550142".</summary>
        public static string Digits(string input) => new string((input ?? "").Where(char.IsDigit).ToArray());

        /// <summary>A Philippine mobile number: 11 digits starting with 09, spaces allowed.</summary>
        public static string MobileError(string input)
        {
            var digits = Digits(input);
            if (digits.Length == 0) return "Enter the mobile number.";
            return digits.Length != 11 || !digits.StartsWith("09") ? "Enter the 11-digit mobile number, like 0917 555 0142." : null;
        }

        /// <summary>The mobile number as 09XXXXXXXXX, or null when it breaks the rule.</summary>
        public static string NormalizeMobile(string input) => MobileError(input) == null ? Digits(input) : null;

        /// <summary>Email is optional; when given it needs a name, an @ and a domain.</summary>
        public static string EmailError(string input)
        {
            var email = (input ?? "").Trim();
            return email.Length > 0 && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$") ? "Check the email address, like name@example.com." : null;
        }

        /// <summary>"Bea Ramos" gives "Bea".</summary>
        public static string FirstName(string fullName) => (fullName ?? "").Split(' ').FirstOrDefault(p => p.Length > 0) ?? fullName;

        /// <summary>"OR 1042" for a printed number, the code itself for "S-2026-0001" or "OR-2026-0188".</summary>
        public static string ReceiptTitle(string receiptNo) =>
            !string.IsNullOrEmpty(receiptNo) && char.IsDigit(receiptNo[0]) ? "OR " + receiptNo : receiptNo;
    }
}
