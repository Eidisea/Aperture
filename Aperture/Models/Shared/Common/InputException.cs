using System;

namespace Aperture_CRM.Models
{
    /// <summary>
    /// A client rule refused what was typed. Field names the request field it is about ("contactNumber"), the message
    /// says what to fix. The use-case clients throw it; ApiException is the server's refusal. A panel shows either with ShowError.
    /// </summary>
    public class InputException : Exception
    {
        public InputException(string field, string message) : base(message) => Field = field;

        /// <summary>The request field the rule is about, or null for the whole form.</summary>
        public string Field { get; }
    }
}
