using Aperture.Domain.Models.Bi;

namespace Aperture.Domain.Rules
{
    /// <summary>
    /// Final round P7 (notes 4 and 7): the metric catalog (a small semantic layer). One definition per KPI and graph, served
    /// with the number on GET tenant/bi/summary, printed in both PDF reports and repeated in docs\STRATEGY.md.
    /// It is code, not a table: the formulas live in code (BiRepository, vw_CustomerRisk), so the definition is versioned and
    /// reviewed with them. A store that could edit the text without changing the formula would make the evidence lie.
    /// </summary>
    public static class BiMetricCatalog
    {
        public const string KpiKind = "KPI", GraphKind = "Graph";

        public const string ActiveCustomers = "active-customers", RepeatCustomerRate = "repeat-customer-rate",
            InquiryConversion = "inquiry-conversion", ComplaintResolution = "complaint-resolution", AverageRating = "average-rating",
            AtRiskCustomers = "at-risk-customers", RetentionSuccess = "retention-success";

        private const string NoVoided = "Voided sale lines are left out (Purchases.IsVoided = 1).";
        private const string ActiveOnly = "Inactive customers are left out (Customers.IsActive = 0).";
        private const string BranchFilter = "Branch: the selected branch, or all branches for the Admin Client; managers see their own branch.";
        private const string RiskSource = "dbo.vw_CustomerRisk (Receipts, Purchases, Complaints, Feedback, Inquiries, RetentionActions, TenantSettings, RetentionRules)";

        private static readonly string Rfm =
            "Recency-based churn (the R of RFM): Hughes, A. M. (1994) Strategic Database Marketing; Fader, Hardie and Lee (2005) "
            + "\"RFM and CLV: Using Iso-Value Curves for Customer Base Analysis\", Journal of Marketing Research 42(4).";

        public static readonly IReadOnlyList<MetricDefinition> All = new List<MetricDefinition>
        {
            new(ActiveCustomers, "Active customers", KpiKind,
                "How many customers are still buying on their usual rhythm today?",
                "A camera store lives on repeat buyers (lenses, accessories, upgrades). Counting customers inside their own buying cycle shows the size of the healthy base the store must protect.",
                "Sets how much effort goes to keeping the base versus finding new buyers.",
                "Rising: the base is growing or holding. Falling while new sales hold: customers are slipping into At risk or Lost; check the at-risk list.",
                "Customers whose segment is New or Active today (not At risk, not Lost).",
                new[] { RiskSource, "Customers.IsActive", "Customers.BranchId" },
                new[] { "As of today, not the period.", ActiveOnly, "Customers with no recorded purchase are left out (they have no buying rhythm yet).", BranchFilter },
                "Per customer, today", 0, Rfm),

            new(RepeatCustomerRate, "Repeat customer rate", KpiKind,
                "Of the people who bought in this period, how many have bought from us more than once?",
                "Repeat purchase is the simplest sign of loyalty, and loyal customers cost less to serve and spend more over time.",
                "Decides whether to invest in after-sales follow-up (care calls, accessory offers) or in first-visit experience.",
                "Higher is better. A drop means first-time buyers are not coming back; look at graph 1 and the follow-up queue.",
                "Buyers in the period with 2 or more receipts up to the period's end ÷ buyers in the period.",
                new[] { "Receipts.CustomerId", "Receipts.PurchaseDate", "Purchases.IsVoided" },
                new[] { "Period: the dashboard's date range; the previous period of the same length is shown for comparison.", NoVoided, BranchFilter },
                "Per customer, in the period", 30,
                "Repeat purchase rate and retention economics: Reichheld, F. F. and Sasser, W. E. (1990) \"Zero Defections: Quality Comes to Services\", Harvard Business Review 68(5)."),

            new(InquiryConversion, "Inquiry conversion", KpiKind,
                "How many questions about a product turned into a sale?",
                "Inquiries are demand the store already has; converting them is cheaper than winning a stranger.",
                "Shows whether to train staff on follow-up and whether stock (Waiting for Stock) is losing sales.",
                "Higher is better. Low conversion with many Waiting for Stock inquiries points to stock, not service.",
                "Inquiries created in the period whose status is Converted ÷ inquiries created in the period.",
                new[] { "Inquiries.CreatedAt", "Inquiries.Status", "Inquiries.ConvertedReceiptId" },
                new[] { "Period: inquiries created in the date range, whatever their status now (open ones count as not converted yet).", BranchFilter },
                "Per inquiry", 30,
                "Lead-to-customer conversion rate in the sales funnel: Kotler, P. and Keller, K. L. (2016) Marketing Management, 15th ed., Pearson."),

            new(ComplaintResolution, "Complaint resolution", KpiKind,
                "Of the complaints raised in this period, how many have we resolved?",
                "A resolved complaint can make a customer more loyal than before; an unresolved one is the most direct reason to leave.",
                "Shows whether complaint handling needs people or a process fix; feeds the Complaint open too long retention rule.",
                "Higher is better. Read it with graph 5: a high rate with slow resolution still loses customers.",
                "Complaints created in the period whose status is Resolved ÷ complaints created in the period.",
                new[] { "Complaints.CreatedAt", "Complaints.Status", "Complaints.ResolvedAt" },
                new[] { "Period: complaints created in the date range, whatever their status now.", BranchFilter },
                "Per complaint", 30,
                "Complaint handling and recovery: Tax, Brown and Chandrashekaran (1998) \"Customer Evaluations of Service Complaint Experiences\", Journal of Marketing 62(2); ISO 10002:2018."),

            new(AverageRating, "Average rating", KpiKind,
                "How satisfied were customers with their visits in this period?",
                "Satisfaction leads loyalty; a falling rating warns before sales fall.",
                "Points staff coaching and the Low recent rating retention rule at the right customers.",
                "On a 1 to 5 scale, higher is better. Below the store's low-rating threshold, follow up the rated visits.",
                "Sum of the feedback ratings in the period ÷ number of ratings.",
                new[] { "Feedback.Rating", "Feedback.CreatedAt" },
                new[] { "Period: ratings given in the date range.", BranchFilter },
                "Per rating", 10,
                "Customer satisfaction (CSAT) as a leading indicator of loyalty: Fornell, C. et al. (1996) \"The American Customer Satisfaction Index\", Journal of Marketing 60(4)."),

            new(AtRiskCustomers, "At-risk customers", KpiKind,
                "How many customers are drifting away right now and can still be saved?",
                "Acting before a customer is lost costs far less than winning them back; the store's retention rules decide who is at risk and why.",
                "Fills the At risk list and tells the store how many retention actions to plan this week.",
                "Lower is better. Open the list to see each customer's reasons and the rule that flagged them.",
                "Customers whose segment is At risk today, as decided by the store's active retention rules.",
                new[] { RiskSource, "RetentionRules", "RetentionRuleConditions" },
                new[] { "As of today, not the period.", ActiveOnly, "Customers with no recorded purchase are left out.", "Lost customers are counted separately (graph 6).", BranchFilter },
                "Per customer, today", 0, Rfm),

            new(RetentionSuccess, "Retention success", KpiKind,
                "When we acted to keep a customer, how often did it work?",
                "It measures the store's own retention work, not the customers; without it the store cannot tell useful actions from busywork.",
                "Decides which action types to keep using (graph 4 breaks it down by type).",
                "Higher is better. Low success with many No response outcomes suggests the wrong channel or timing.",
                "Retention actions whose outcome Retained was recorded in the period ÷ actions given any outcome in the period.",
                new[] { "RetentionActions.Status", "RetentionActions.OutcomeAt" },
                new[] { "Period: outcomes recorded in the date range.", "Pending actions (no outcome yet) are left out.", BranchFilter },
                "Per retention action", 30,
                "Retention campaign response measurement: Blattberg, R. C., Kim, B.-D. and Neslin, S. A. (2008) Database Marketing: Analyzing and Managing Customers, Springer."),

            new("graph-1", "Are we keeping the customers we win?", GraphKind,
                "Each month, how many receipts came from new customers and how many from returning ones?",
                "Growth that depends only on new customers is expensive; a healthy store sees the returning share hold or grow.",
                "Balances spending on attracting new buyers against looking after existing ones.",
                "A growing returning bar is good. If only the new bar grows, customers are not coming back.",
                "Receipts per month, split by whether the receipt was the customer's first-ever receipt.",
                new[] { "Receipts.PurchaseDate", "Receipts.CustomerId", "Purchases.IsVoided" },
                new[] { "Period: months of the date range.", NoVoided, BranchFilter },
                "Per receipt, per month", 0,
                "Customer retention and the loyalty effect: Reichheld, F. F. (1996) The Loyalty Effect, Harvard Business School Press."),

            new("graph-2", "What are customers asking about?", GraphKind,
                "Which product categories do customers ask about most?",
                "Questions are demand signals; they show what to stock and what staff must know.",
                "Guides stocking and staff training; feeds the inquiry follow-up queue.",
                "A large slice with low conversion means demand the store is not meeting.",
                "Inquiries created in the period, counted per product category (small categories grouped as Other).",
                new[] { "Inquiries.CategoryId", "Inquiries.CreatedAt", "ProductCategories.Name" },
                new[] { "Period: inquiries created in the date range, any status.", BranchFilter },
                "Per inquiry", 10,
                "Demand sensing from customer inquiries in the sales funnel: Kotler, P. and Keller, K. L. (2016) Marketing Management, 15th ed."),

            new("graph-3", "Where do we let customers down?", GraphKind,
                "Which kinds of complaint come up most?",
                "A few complaint types usually cause most complaints; fixing those first gives the biggest gain.",
                "Picks the one process to fix first.",
                "The tallest bars are where to start.",
                "Complaints created in the period, counted per complaint type, largest first.",
                new[] { "Complaints.ComplaintTypeId", "Complaints.CreatedAt", "ComplaintTypes.Name" },
                new[] { "Period: complaints created in the date range, any status.", BranchFilter },
                "Per complaint", 10,
                "Pareto analysis of quality problems: Juran, J. M. and De Feo, J. A. (2010) Juran's Quality Handbook, 6th ed., McGraw-Hill."),

            new("graph-4", "Which retention actions work?", GraphKind,
                "For each kind of retention action, how many customers were retained, did not respond, or were lost?",
                "The same effort spent on a better action type keeps more customers.",
                "Decides which action types to use more and which to drop.",
                "Compare the Retained share between action types with enough outcomes.",
                "Retention actions with an outcome recorded in the period, per action type and outcome.",
                new[] { "RetentionActions.ActionTypeId", "RetentionActions.Status", "RetentionActions.OutcomeAt", "RetentionActionTypes.Name" },
                new[] { "Period: outcomes recorded in the date range.", "Pending actions are left out.", BranchFilter },
                "Per retention action", 10,
                "Retention campaign response measurement: Blattberg, Kim and Neslin (2008) Database Marketing, Springer."),

            new("graph-5", "Are complaints handled fast enough?", GraphKind,
                "Each month, how many days did it take on average to resolve a complaint?",
                "Speed of recovery matters as much as the fix; the store's time limit is the promise to keep.",
                "Shows whether complaint handling needs more people or a faster process.",
                "Bars under the time-limit line are good; bars above it break the store's promise.",
                "Average of (resolved date minus logged date) for complaints logged in the month and resolved.",
                new[] { "Complaints.CreatedAt", "Complaints.ResolvedAt", "TenantSettings.ComplaintTimeLimitDays" },
                new[] { "Period: months of the date range.", "Unresolved complaints are left out (they have no resolution time yet).", BranchFilter },
                "Per complaint, per month", 5,
                "Timeliness of complaint handling: ISO 10002:2018 Quality management — Customer satisfaction — Guidelines for complaints handling."),

            new("graph-6", "How much customer value is at risk?", GraphKind,
                "How much lifetime value sits with customers who are At risk or Lost, by value band?",
                "Not every at-risk customer is worth the same; acting on high-value ones first protects the most revenue.",
                "Orders the retention work: highest bands first.",
                "Large value in the top bands is urgent; the dots show who.",
                "Customers At risk or Lost today, grouped by lifetime value band (sum of recorded sales).",
                new[] { RiskSource },
                new[] { "As of today, not the period.", ActiveOnly, NoVoided, BranchFilter },
                "Per customer, today", 0,
                "Customer lifetime value: Gupta, S. et al. (2006) \"Modeling Customer Lifetime Value\", Journal of Service Research 9(2)."),
        };

        private static readonly Dictionary<string, MetricDefinition> ByKey = All.ToDictionary(m => m.Key);
        private static readonly Dictionary<string, MetricDefinition> ByName = All.Where(m => m.Kind == KpiKind).ToDictionary(m => m.Name);

        public static MetricDefinition? Find(string key) => ByKey.TryGetValue(key, out var m) ? m : null;
        public static MetricDefinition? FindKpi(string name) => ByName.TryGetValue(name, out var m) ? m : null;
        public static MetricDefinition Graph(int number) => ByKey[$"graph-{number}"];
        public static IEnumerable<MetricDefinition> Kpis => All.Where(m => m.Kind == KpiKind);
    }
}
