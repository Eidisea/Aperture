using System;
using System.Collections.Generic;
using System.Linq;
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
    /// UC Configure store settings (Admin Client): the store lists (categories, complaint types, custom fields and, from
    /// Lab 2, retention actions), each with Add, Rename and Deactivate, and the thresholds with the at-risk rules
    /// (ConfigureStoreSettingsView, ListEditor, ListItemDialog, CustomFieldPanel). Nothing is deleted.
    /// </summary>
    public sealed class ConfigureStoreSettingsClient
    {
        public ConfigureStoreSettingsClient() { }

        public const int MaxCustomFields = 10;

        /// <summary>The Retention actions tab and the at-risk rules are Lab 2: Standard plan and up.</summary>
        public bool ShowsRetention => Features.StandardOrUp;
        public bool CanEditRules => Session.Role == "AdminClient";

        // ---------------- thresholds and at-risk rules ----------------
        public Task<StoreThresholds> ThresholdsAsync() => ApiClient.GetAsync<StoreThresholds>("tenant/settings");

        /// <summary>"With these rules: 9 at risk · 3 lost", from GET /risk (the saved rules); empty when it can't be read.</summary>
        public async Task<string> RiskCountsAsync()
        {
            try
            {
                var r = await ApiClient.GetAsync<RiskPage>("tenant/risk?page=1&size=1");
                return $"With these rules: {r.Counts.AtRisk} at risk · {r.Counts.Lost} lost";
            }
            catch (ApiException) { return ""; }
        }

        /// <summary>PUT /tenant/settings: the three thresholds, plus the at-risk rules on Standard and up. Returns the saved message.</summary>
        public async Task<string> SaveThresholdsAsync(StoreThresholds t)
        {
            object body = ShowsRetention
                ? (object)new
                {
                    inquiryFollowUpDays = t.InquiryFollowUpDays, complaintTimeLimitDays = t.ComplaintTimeLimitDays,
                    lowStockThreshold = t.LowStockThreshold,
                    recencyMultiplier = t.RecencyMultiplier, lostMultiplier = t.LostMultiplier,
                    minPurchasesForPersonalCycle = t.MinPurchasesForPersonalCycle, defaultCycleDays = t.DefaultCycleDays,
                    minCycleDays = t.MinCycleDays, engagementWindowDays = t.EngagementWindowDays,
                    ratingWindow = t.RatingWindow, lowRatingThreshold = t.LowRatingThreshold, newCustomerDays = t.NewCustomerDays,
                    autoRetentionEnabled = t.AutoRetentionEnabled, autoRetentionRunHour = t.AutoRetentionRunHour,
                    promoConversionWindowDays = t.PromoConversionWindowDays, promoHoldoutPercent = t.PromoHoldoutPercent
                }
                : new { inquiryFollowUpDays = t.InquiryFollowUpDays, complaintTimeLimitDays = t.ComplaintTimeLimitDays, lowStockThreshold = t.LowStockThreshold };
            await ApiClient.PutAsync<StoreThresholds>("tenant/settings", body);
            return ShowsRetention ? "Saved. Follow-ups, Stock and the at-risk list use the new values now." : "Saved. Follow-ups and Stock use the new values now.";
        }

        // ---------------- dynamic retention rules & automation ----------------
        public Task<List<RetentionRuleView>> RulesAsync() => ApiClient.GetAsync<List<RetentionRuleView>>("tenant/retention/rules");

        public Task<List<RetentionRuleAuditView>> RuleAuditsAsync(int? ruleId = null, int take = 100) =>
            ApiClient.GetAsync<List<RetentionRuleAuditView>>(ruleId == null
                ? $"tenant/retention/rules/audits?take={take}"
                : $"tenant/retention/rules/audits?ruleId={ruleId.Value}&take={take}");

        public Task<RetentionRuleView> SaveRuleAsync(int? ruleId, RetentionRuleSaveDto body) =>
            ruleId == null
                ? ApiClient.PostAsync<RetentionRuleView>("tenant/retention/rules", body)
                : ApiClient.PutAsync<RetentionRuleView>($"tenant/retention/rules/{ruleId.Value}", body);

        public Task ToggleRuleAsync(int ruleId, bool isActive) =>
            ApiClient.PutAsync($"tenant/retention/rules/{ruleId}/active", new { isActive });

        public Task ReorderRulesAsync(List<int> ruleIds) =>
            ApiClient.PutAsync("tenant/retention/rules/reorder", new { ruleIds });

        public Task<AutomationStatusView> AutomationStatusAsync() =>
            ApiClient.GetAsync<AutomationStatusView>("tenant/retention/automation");

        public Task<AutomationRunView> RunAutomationNowAsync() =>
            ApiClient.PostAsync<AutomationRunView>("tenant/retention/automation/run-now", new { });

        public async Task<List<EmailTemplate>> ActiveTemplatesAsync()
        {
            var p = await ApiClient.GetAsync<Paged<EmailTemplate>>("tenant/email/templates?size=100&includeInactive=false");
            return p?.Items ?? new List<EmailTemplate>();
        }

        public async Task<List<RetentionActionType>> ActionTypesAsync()
        {
            var p = await Lookups.PageAsync<RetentionActionType>("tenant/retention/action-types", "", 1, 100, CancellationToken.None, ("includeInactive", false));
            return p?.Items ?? new List<RetentionActionType>();
        }

        // ---------------- the store lists ----------------
        private static string PathOf(ListEditorMode mode) =>
            mode == ListEditorMode.Categories ? "tenant/categories" : mode == ListEditorMode.ComplaintTypes ? "tenant/complaint-types"
            : mode == ListEditorMode.RetentionActionTypes ? "tenant/retention/action-types" : "tenant/custom-fields";

        /// <summary>One page of a store list, inactive values included (they stay on old records).</summary>
        public Task<Paged<T>> PageAsync<T>(ListEditorMode mode, string query, int page, int size, CancellationToken ct) =>
            Lookups.PageAsync<T>(PathOf(mode), query, page, size, ct, ("includeInactive", true));

        /// <summary>Whether a list value is in use; a new one (null) starts active.</summary>
        public static bool IsActive(object item) =>
            item == null || (item is Category c ? c.IsActive : item is ComplaintTypeItem t ? t.IsActive
            : item is RetentionActionType r ? r.IsActive : item is CustomFieldItem f && f.IsActive);

        /// <summary>Deactivate (or reactivate) without a form: the same values with IsActive flipped.</summary>
        public Task ToggleAsync(ListEditorMode mode, object item) => SaveItemAsync(mode, item, !IsActive(item));

        /// <summary>Add or rename a category (with its Kind), a complaint type or a retention action: the name is required.</summary>
        public Task SaveListItemAsync(ListEditorMode mode, object item, string name, string kind)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) throw new InputException("name", "Enter a name.");
            return SaveItemAsync(mode, item, IsActive(item), name, mode == ListEditorMode.Categories ? kind : null);
        }

        // ---------------- a custom field ----------------
        /// <summary>The custom fields in use (Add contact shows them); a store has up to 10.</summary>
        public async Task<int> CustomFieldsInUseAsync() => (await Lookups.CustomFieldsAsync()).Count;

        /// <summary>
        /// Adds or edits a custom field after the client checks: a label, and for Choice at least one choice, none with "|"
        /// (choices are stored joined by "|"). Blank and repeated lines are dropped.
        /// </summary>
        public Task SaveCustomFieldAsync(CustomFieldItem field, string label, string type, IEnumerable<string> choiceLines, bool required)
        {
            label = (label ?? "").Trim();
            if (label.Length == 0) throw new InputException("label", "Enter the label.");
            type = type ?? "Text";
            var choices = (choiceLines ?? Enumerable.Empty<string>()).Select(l => l.Trim()).Where(l => l.Length > 0).Distinct().ToList();
            if (type == "Choice" && choices.Count == 0) throw new InputException("choices", "Add the choices, one per line.");
            if (choices.Any(c => c.Contains("|"))) throw new InputException("choices", "A choice can't contain |.");
            return SaveItemAsync(ListEditorMode.CustomFields, field, field?.IsActive ?? true, label, type, string.Join("|", choices), required);
        }

        /// <summary>One save path for the list dialog, the custom field panel and the list's Deactivate button.</summary>
        /// <summary>U6: a new place in the list (Store settings › Lists and rules, drag the handle); the rest stays as it is.</summary>
        public Task MoveAsync(ListEditorMode mode, object item, short sortOrder) =>
            SaveItemAsync(mode, item, IsActive(item), kind: (item as Category)?.Kind ?? (item as CustomFieldItem)?.FieldType, sortOrder: sortOrder);

        private static Task SaveItemAsync(ListEditorMode mode, object item, bool isActive,
            string name = null, string kind = null, string choices = null, bool? required = null, short? sortOrder = null)
        {
            switch (mode)
            {
                case ListEditorMode.Categories:
                {
                    var c = item as Category;
                    var body = new { name = name ?? c.Name, kind = kind ?? c?.Kind ?? "Product", sortOrder = sortOrder ?? c?.SortOrder ?? (short)99, isActive };
                    return c == null ? ApiClient.PostAsync("tenant/categories", body) : ApiClient.PutAsync($"tenant/categories/{c.CategoryId}", body);
                }
                case ListEditorMode.RetentionActionTypes:
                {
                    var r = item as RetentionActionType;
                    var body = new { name = name ?? r.Name, sortOrder = sortOrder ?? r?.SortOrder ?? (short)99, isActive };
                    return r == null ? ApiClient.PostAsync("tenant/retention/action-types", body) : ApiClient.PutAsync($"tenant/retention/action-types/{r.ActionTypeId}", body);
                }
                case ListEditorMode.ComplaintTypes:
                {
                    var t = item as ComplaintTypeItem;
                    var body = new { name = name ?? t.Name, sortOrder = sortOrder ?? t?.SortOrder ?? (short)99, isActive };
                    return t == null ? ApiClient.PostAsync("tenant/complaint-types", body) : ApiClient.PutAsync($"tenant/complaint-types/{t.ComplaintTypeId}", body);
                }
                default:
                {
                    var f = item as CustomFieldItem;
                    var type = kind ?? f?.FieldType ?? "Text";
                    var body = new
                    {
                        label = name ?? f.Label, fieldType = type,
                        choices = type == "Choice" ? (choices ?? f?.Choices) : null,
                        sortOrder = sortOrder ?? f?.SortOrder ?? (short)99, isActive, isRequired = required ?? f?.IsRequired ?? false
                    };
                    return f == null ? ApiClient.PostAsync("tenant/custom-fields", body) : ApiClient.PutAsync($"tenant/custom-fields/{f.FieldId}", body);
                }
            }
        }
    }
}
