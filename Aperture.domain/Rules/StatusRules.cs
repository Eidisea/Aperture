using Aperture.Domain.Entities;

namespace Aperture.Domain.Rules
{
    /// <summary>Pure status-transition and role-gate rules for inquiries and complaints (no I/O).</summary>
    public static class StatusRules
    {
        public static bool IsTerminalInquiryStatus(string status) =>
            status == InquiryStatus.Converted || status == InquiryStatus.Closed;

        public static string? CheckInquiryTransition(string currentStatus, string nextStatus, int? productId, out int statusCode, out string? field)
        {
            field = null;
            if (!InquiryStatus.All.Contains(nextStatus))
            {
                statusCode = 400;
                return "Unknown inquiry status.";
            }
            if (IsTerminalInquiryStatus(currentStatus))
            {
                statusCode = 409;
                return $"This inquiry is already {currentStatus}.";
            }
            if (nextStatus == currentStatus)
            {
                statusCode = 409;
                return $"This inquiry is already {currentStatus}.";
            }
            if (nextStatus == InquiryStatus.WaitingForStock && productId == null)
            {
                statusCode = 400;
                field = "status";
                return "Only an inquiry about a listed product can wait for stock.";
            }
            statusCode = 200;
            return null;
        }

        public static string? CheckComplaintTransition(string currentStatus, string nextStatus, string priority, string role, string? resolutionNotes, out int statusCode)
        {
            if (!ComplaintStatus.All.Contains(nextStatus))
            {
                statusCode = 400;
                return "Status must be Open, In Progress or Resolved.";
            }
            if (currentStatus == ComplaintStatus.Resolved)
            {
                statusCode = 409;
                return "This complaint is already resolved.";
            }
            if (nextStatus == currentStatus)
            {
                statusCode = 409;
                return $"This complaint is already {currentStatus}.";
            }
            if (nextStatus == ComplaintStatus.Resolved)
            {
                if (priority == ComplaintPriority.High && role != AppRoles.Manager)
                {
                    statusCode = 403;
                    return "A High priority complaint must be resolved by a Manager. Set it to In Progress to escalate it.";
                }
                if (role != AppRoles.Manager && role != AppRoles.Staff)
                {
                    statusCode = 403;
                    return "Only Staff and Managers resolve complaints.";
                }
                if (string.IsNullOrWhiteSpace(resolutionNotes))
                {
                    statusCode = 400;
                    return "Enter resolution notes before resolving.";
                }
            }
            statusCode = 200;
            return null;
        }
    }
}
