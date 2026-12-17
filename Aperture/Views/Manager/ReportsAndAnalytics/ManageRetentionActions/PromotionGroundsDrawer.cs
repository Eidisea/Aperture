using System;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    /// <summary>
    /// Phase E / Phase C: 4-Pillar Promotion Grounds Dossier slide-over drawer.
    /// Renders (1) Behavioral & Risk Trigger Grounds, (2) Offer & Merchandising Grounds,
    /// (3) RA 10173 Compliance & Frequency Grounds (with graceful pre-P7 legacy fallback),
    /// and (4) Closed-Loop Attribution Grounds.
    /// </summary>
    public sealed class PromotionGroundsDrawer : SidePanelBase
    {
        private readonly RetentionEmailClient _email = new RetentionEmailClient();
        private readonly int? _sendId;
        private readonly int? _actionId;
        private readonly PromotionGroundsDossierView _previewDossier;
        private readonly string _previewCustomerName;

        private readonly Panel _scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(14) };
        private readonly Label _lblBanner = new Label { AutoSize = false, Visible = false };
        private readonly TextBox _txtDossier = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            Dock = DockStyle.Fill
        };

        public PromotionGroundsDrawer(int? sendId, int? actionId)
        {
            _sendId = sendId;
            _actionId = actionId;
            InitShell();
        }

        public PromotionGroundsDrawer(string customerName, PromotionGroundsDossierView previewDossier)
        {
            _previewCustomerName = customerName;
            _previewDossier = previewDossier;
            InitShell();
        }

        private void InitShell()
        {
            Width = UiTheme.Px(this, Tokens.WSidePanelWide);
            SetHeader("Promotion grounds dossier", "4-Pillar Evidence", "Loading frozen send-time and behavioral evidence…");
            btnSave.Visible = false;
            btnCancel.Text = "Close";

            _lblBanner.Dock = DockStyle.Top;
            _lblBanner.Height = UiTheme.Px(this, 42);
            _lblBanner.Padding = new Padding(10, 6, 10, 6);
            _lblBanner.Font = UiTheme.Font(Tokens.BodyStrong, this);

            _txtDossier.BackColor = Tokens.Page;
            _txtDossier.ForeColor = Tokens.Text;
            _txtDossier.Font = new Font(Tokens.Inter, 9.2f);

            _scroll.Controls.Add(_txtDossier);
            _scroll.Controls.Add(_lblBanner);
            pnlBody.Controls.Add(_scroll);
            UiTheme.Apply(this);
        }

        protected override async Task OnLoadDataAsync()
        {
            if (_previewDossier != null)
            {
                SetHeader("Pre-send grounds dossier", "Preview", $"Customer: {_previewCustomerName}");
                RenderDossier(_previewDossier, isLegacyFallback: false, isTestMode: false, status: "Preview");
                return;
            }

            if (_sendId is int sid)
            {
                var ev = await _email.SendEvidenceAsync(sid);
                if (IsDisposed || ev == null) return;
                SetHeader("Promotion grounds dossier", ev.Status, $"{ev.CustomerName} · Send #{ev.SendId} · {ev.SentAt:MMM d, yyyy HH:mm}");
                var isLegacy = ev.Eligibility == null && ev.Dossier?.ComplianceGrounds == null;
                RenderSendEvidence(ev, isLegacy);
                return;
            }

            if (_actionId is int aid)
            {
                var ae = await _email.ActionEvidenceAsync(aid);
                if (IsDisposed || ae == null) return;
                SetHeader("Retention action evidence", ae.InsightSource ?? "Frozen", $"{ae.CustomerName} · Action #{ae.ActionId} · {ae.CreatedAt:MMM d, yyyy HH:mm}");
                RenderActionEvidence(ae);
            }
        }

        private void RenderSendEvidence(SendEvidenceView ev, bool isLegacy)
        {
            if (isLegacy)
            {
                _lblBanner.Visible = true;
                _lblBanner.BackColor = Tokens.Tile;
                _lblBanner.ForeColor = Tokens.TextLabel;
                _lblBanner.Text = "Legacy send (pre-P7): frozen send-time compliance snapshot was not captured for this historical send.";
            }
            else if (ev.Dossier?.AttributionGrounds?.Converted == true || ev.Conversion?.Converted == true)
            {
                var rcpt = ev.Dossier?.AttributionGrounds?.ConvertedReceiptNo ?? ev.Conversion?.ReceiptNo ?? "Receipt";
                _lblBanner.Visible = true;
                _lblBanner.BackColor = Color.FromArgb(220, 252, 231);
                _lblBanner.ForeColor = Color.FromArgb(22, 101, 52);
                _lblBanner.Text = $"✓ Converted within attribution window — Receipt {rcpt}";
            }

            if (ev.Dossier != null)
            {
                RenderDossier(ev.Dossier, isLegacy, ev.TestMode, ev.Status);
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("PILLAR 1 — TRIGGER & RISK GROUNDS");
            sb.AppendLine($"  Rule: {ev.Action?.RuleName ?? "Store default scoring"}");
            if (!string.IsNullOrWhiteSpace(ev.Action?.RuleBusinessReason)) sb.AppendLine($"  Business reason: {ev.Action.RuleBusinessReason}");
            if (!string.IsNullOrWhiteSpace(ev.Action?.RiskReasons)) sb.AppendLine($"  Signals: {ev.Action.RiskReasons}");
            sb.AppendLine();
            sb.AppendLine("PILLAR 2 — OFFER & MERCHANDISING GROUNDS");
            if (ev.Offer != null)
            {
                sb.AppendLine($"  Template: {ev.Offer.TemplateName} (Reason: {ev.Offer.TemplateReason})");
                sb.AppendLine($"  Value band: {ev.Offer.ValueBand ?? "—"} · LTV: ₱{(ev.Offer.LifetimeValue ?? 0m):N2}");
                if (!string.IsNullOrWhiteSpace(ev.Offer.LastCategory)) sb.AppendLine($"  Last purchased category: {ev.Offer.LastCategory}");
                if (!string.IsNullOrWhiteSpace(ev.Offer.CategoryMatch)) sb.AppendLine($"  Category match: {ev.Offer.CategoryMatch}");
            }
            else sb.AppendLine("  (Legacy send — offer snapshot unavailable)");
            sb.AppendLine();
            sb.AppendLine("PILLAR 3 — RA 10173 COMPLIANCE & FREQUENCY GROUNDS");
            if (ev.Eligibility != null)
            {
                sb.AppendLine($"  Opt-in consent: {(ev.Eligibility.ConsentOptIn ? "PASS" : "FAIL")} ({ev.Eligibility.ConsentSource ?? "—"}, {ev.Eligibility.ConsentAt?.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) ?? "—"})");
                sb.AppendLine($"  Unsubscribed: {(ev.Eligibility.Unsubscribed ? "YES (blocked)" : "No")}");
                sb.AppendLine($"  Valid email: {(ev.Eligibility.AddressValid ? "PASS" : "FAIL")}");
                sb.AppendLine($"  Cooldown ({ev.Eligibility.CooldownDays}d): {(ev.Eligibility.CooldownPassed ? "PASS" : "FAIL")}");
                sb.AppendLine($"  Daily cap: {ev.Eligibility.SentTodayBefore} / {ev.Eligibility.DailyCap}");
            }
            else sb.AppendLine("  (Legacy send — compliance snapshot unavailable; gates were still enforced before sending)");
            sb.AppendLine();
            sb.AppendLine("PILLAR 4 — CLOSED-LOOP ATTRIBUTION GROUNDS");
            sb.AppendLine(ev.Conversion?.Converted == true
                ? $"  Converted: YES · Receipt {ev.Conversion.ReceiptNo} on {ev.Conversion.ConvertedAt:MMM d, yyyy}"
                : $"  Converted: No conversion recorded within {ev.Conversion?.WindowDays ?? 30}-day window.");
            _txtDossier.Text = sb.ToString();
        }

        private void RenderDossier(PromotionGroundsDossierView d, bool isLegacyFallback, bool isTestMode, string status)
        {
            var sb = new StringBuilder();
            var en = CultureInfo.InvariantCulture;

            sb.AppendLine("1. BEHAVIORAL & RISK GROUNDS (TRIGGER)");
            sb.AppendLine("────────────────────────────────────────────────────────────");
            var t = d.TriggerGrounds;
            if (t != null)
            {
                sb.AppendLine($"  Matched rule : {t.RuleName ?? "Store default risk scoring"}" + (t.Priority != null ? $" (Priority #{t.Priority})" : ""));
                if (!string.IsNullOrWhiteSpace(t.BusinessReason)) sb.AppendLine($"  Rationale    : {t.BusinessReason}");
                if (!string.IsNullOrWhiteSpace(t.LastReceiptNo))
                    sb.AppendLine($"  Anchor sale  : Receipt {t.LastReceiptNo} on {t.LastPurchaseDate?.ToString("MMM d, yyyy", en) ?? "—"}");
                if (!string.IsNullOrWhiteSpace(t.LastPurchasedItemsSummary))
                    sb.AppendLine($"  Last items   : {t.LastPurchasedItemsSummary}");
                if (t.OpenComplaintId != null) sb.AppendLine($"  Open complaint: #{t.OpenComplaintId}");
                if (t.RecentRatingAvg != null) sb.AppendLine($"  Recent rating : {t.RecentRatingAvg:0.0} / 5.0");
                if (t.Conditions != null && t.Conditions.Count > 0)
                {
                    sb.AppendLine("  Evaluated conditions & frozen context:");
                    foreach (var c in t.Conditions)
                        sb.AppendLine($"    • [{c.EvidenceType}] {c.Summary ?? $"{c.Metric} {c.Operator} {c.Threshold}"} (observed: {c.ObservedValue?.ToString("0.##", en) ?? "—"})");
                }
            }
            sb.AppendLine();

            sb.AppendLine("2. OFFER & MERCHANDISING GROUNDS");
            sb.AppendLine("────────────────────────────────────────────────────────────");
            var o = d.OfferGrounds;
            if (o != null)
            {
                sb.AppendLine($"  Summary        : {o.OfferRationaleSummary}");
                sb.AppendLine($"  Customer tier  : {o.ValueBand ?? "—"} · LTV ₱{(o.LifetimeValue ?? 0m):N2} · {o.PurchaseCount} purchase(s)");
                sb.AppendLine($"  Template       : {o.TemplateName ?? "—"} (Selection: {o.TemplateReason ?? "—"})");
                sb.AppendLine($"  Last category  : {o.LastCategory ?? "—"}");
                sb.AppendLine($"  Category match : {o.CategoryMatch ?? "None (general retention offer)"}");
            }
            sb.AppendLine();

            sb.AppendLine("3. RA 10173 COMPLIANCE & FREQUENCY GROUNDS");
            sb.AppendLine("────────────────────────────────────────────────────────────");
            var cg = d.ComplianceGrounds;
            if (cg != null)
            {
                sb.AppendLine($"  Overall gate    : {(cg.AllGatesPassed ? "✓ ALL GATES PASSED" : "✕ BLOCKED / INELIGIBLE")}");
                sb.AppendLine($"  Checked at      : {cg.CheckedAt.ToString("MMM d, yyyy HH:mm", en)}");
                sb.AppendLine($"  [{(cg.ConsentOptIn ? "✓" : "✕")}] Promo opt-in : {(cg.ConsentOptIn ? "Yes" : "No")} (Source: {cg.ConsentSource ?? "—"}, Recorded: {cg.ConsentAt?.ToString("MMM d, yyyy", en) ?? "—"})");
                sb.AppendLine($"  [{(!cg.Unsubscribed ? "✓" : "✕")}] Unsubscribed : {(cg.Unsubscribed ? "YES — opted out" : "No")}");
                sb.AppendLine($"  [{(cg.AddressValid ? "✓" : "✕")}] Email format : {(cg.AddressValid ? "Valid" : "Missing/Invalid")}");
                sb.AppendLine($"  [{(cg.CooldownPassed ? "✓" : "✕")}] Cooldown     : {cg.CooldownDays} days (Last promo: {cg.LastPromoAt?.ToString("MMM d, yyyy", en) ?? "Never"})");
                sb.AppendLine($"  [{(cg.SentTodayBefore < cg.DailyCap ? "✓" : "✕")}] Daily cap    : {cg.SentTodayBefore} of {cg.DailyCap} sent before this message");
            }
            else if (isLegacyFallback)
            {
                sb.AppendLine("  Legacy send (pre-P7): send-time compliance snapshot was not recorded.");
            }
            else
            {
                sb.AppendLine("  Compliance snapshot not available.");
            }
            sb.AppendLine();

            sb.AppendLine("4. CLOSED-LOOP ATTRIBUTION GROUNDS");
            sb.AppendLine("────────────────────────────────────────────────────────────");
            var a = d.AttributionGrounds;
            if (a != null)
            {
                if (a.Converted)
                {
                    sb.AppendLine($"  Outcome          : ✓ CONVERTED");
                    sb.AppendLine($"  Receipt          : {a.ConvertedReceiptNo ?? "—"} (₱{(a.ConvertedAmount ?? 0m):N2})");
                    sb.AppendLine($"  Purchased on     : {a.ConvertedAt?.ToString("MMM d, yyyy", en) ?? "—"} ({a.DaysToConvert?.ToString() ?? "—"} days after send; window {a.WindowDays ?? 30} days)");
                }
                else if (a.HeldOutAsControl)
                {
                    sb.AppendLine($"  Outcome          : Held out as control group (no email sent; tracked for {a.WindowDays ?? 30}-day lift comparison)");
                }
                else
                {
                    sb.AppendLine($"  Outcome          : No purchase recorded within {a.WindowDays ?? 30}-day attribution window yet.");
                }
            }
            else
            {
                sb.AppendLine("  Attribution tracking begins once the offer is sent.");
            }

            if (isTestMode) sb.AppendLine("\n[Note: Sent in Test Mode — routed only to configured test recipients.]");
            _txtDossier.Text = sb.ToString();
        }

        private void RenderActionEvidence(ActionEvidenceView ae)
        {
            var sb = new StringBuilder();
            sb.AppendLine("FROZEN ACTION EVIDENCE (AT CREATION TIME)");
            sb.AppendLine("────────────────────────────────────────────────────────────");
            sb.AppendLine($"  Action #{ae.ActionId} · Customer: {ae.CustomerName}");
            sb.AppendLine($"  Insight source : {ae.InsightSource}");
            sb.AppendLine($"  Matched rule   : {ae.RuleName ?? "Store default risk scoring"}");
            if (!string.IsNullOrWhiteSpace(ae.RuleBusinessReason)) sb.AppendLine($"  Business reason: {ae.RuleBusinessReason}");
            if (!string.IsNullOrWhiteSpace(ae.RiskReasons)) sb.AppendLine($"  Risk signals   : {ae.RiskReasons}");
            if (ae.ReasonCodes != null && ae.ReasonCodes.Count > 0) sb.AppendLine($"  Reason codes   : {string.Join(", ", ae.ReasonCodes)}");
            sb.AppendLine();
            sb.AppendLine("RECORDED METRICS & RULE CONDITIONS");
            sb.AppendLine("────────────────────────────────────────────────────────────");
            if (ae.Items == null || ae.Items.Count == 0)
            {
                sb.AppendLine("  Legacy action (pre-P7): no structured evidence rows recorded.");
            }
            else
            {
                foreach (var it in ae.Items)
                    sb.AppendLine($"  • [{it.EvidenceType}] {it.Summary ?? $"{it.Metric} {it.Operator} {it.Threshold}"} (Observed: {it.ObservedValue?.ToString("0.##", CultureInfo.InvariantCulture) ?? "—"})");
            }
            _txtDossier.Text = sb.ToString();
        }
    }
}
