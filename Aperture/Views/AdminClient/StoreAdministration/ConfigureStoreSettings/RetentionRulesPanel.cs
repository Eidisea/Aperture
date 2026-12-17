using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
{
    /// <summary>
    /// Phase E: Dynamic Retention Rules manager inside ConfigureStoreSettingsView.
    /// AdminClient can create, edit, reorder (Up/Down), and toggle Active/ExecutionMode;
    /// Managers view read-only. Every change writes to RetentionRuleAudits (viewable via Audit history drawer).
    /// </summary>
    public sealed class RetentionRulesPanel : UserControl
    {
        private readonly ConfigureStoreSettingsClient _client = new ConfigureStoreSettingsClient();
        private List<RetentionRuleView> _rules = new List<RetentionRuleView>();

        private readonly Label _lblTitle = new Label { Text = "Dynamic retention rules", Tag = "card-title", AutoSize = true };
        private readonly Label _lblHint = new Label { Text = "Evaluated top-to-bottom. First matching active rule decides segment, execution mode, and recommended offer.", Tag = "hint", AutoSize = true };
        private readonly Button _btnAudits = new Button { Name = "btnRuleAudits", Text = "Audit history", Tag = "secondary" };
        private readonly Button _btnNew = new Button { Name = "btnNewRule", Text = "+ New rule", Tag = "primary" };

        private readonly DataGridView _grid = new DataGridView { Name = "dgvRetentionRules" };
        private readonly FlowLayoutPanel _bar = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = false };
        private readonly Button _btnEdit = new Button { Name = "btnRuleEdit", Text = "Edit rule", Tag = "secondary" };
        private readonly Button _btnToggle = new Button { Name = "btnRuleToggle", Text = "Pause rule", Tag = "secondary" };
        private readonly Button _btnUp = new Button { Name = "btnRuleUp", Text = "↑ Move up", Tag = "secondary" };
        private readonly Button _btnDown = new Button { Name = "btnRuleDown", Text = "↓ Move down", Tag = "secondary" };
        private readonly Label _lblStatus = new Label { Name = "lblRulesStatus", Tag = "hint", AutoSize = true };

        public RetentionRulesPanel()
        {
            BackColor = Tokens.Page;
            Controls.AddRange(new Control[] { _lblTitle, _lblHint, _btnAudits, _btnNew, _bar, _lblStatus, _grid });

            foreach (var b in new[] { _btnEdit, _btnToggle, _btnUp, _btnDown })
            {
                b.AutoSize = true;
                b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                b.MinimumSize = new Size(92, 32);
                b.Margin = new Padding(0, 0, 8, 0);
            }
            _bar.Controls.AddRange(new Control[] { _btnEdit, _btnToggle, _btnUp, _btnDown });
            ConfigureGrid();

            _btnAudits.Click += (s, e) => OpenPanel(new RuleAuditsPanel(_client));
            _btnNew.Click += (s, e) => OpenEditor(null);
            _btnEdit.Click += (s, e) => { var r = SelectedRule; if (r != null) OpenEditor(r); };
            _btnToggle.Click += async (s, e) => await ToggleSelectedAsync();
            _btnUp.Click += async (s, e) => await MoveSelectedAsync(-1);
            _btnDown.Click += async (s, e) => await MoveSelectedAsync(+1);
            _grid.SelectionChanged += (s, e) => SyncButtons();
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0 && SelectedRule != null && _client.CanEditRules) OpenEditor(SelectedRule); };
            Resize += (s, e) => LayoutControls();
            VisibleChanged += (s, e) => { if (Visible) LayoutControls(); };

            UiTheme.Apply(this);
            _btnNew.Visible = _client.CanEditRules;
            _bar.Visible = _client.CanEditRules;
            if (!_client.CanEditRules)
                _lblHint.Text = "Staff & Manager Offer Guide — each rule shows the database condition that flags a customer and the exact template/action to offer.";
            LayoutControls();
        }

        private void ConfigureGrid()
        {
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.RowHeadersVisible = false;
            _grid.AutoGenerateColumns = false;
            _grid.BackgroundColor = Tokens.Surface;
            _grid.BorderStyle = BorderStyle.FixedSingle;
            _grid.RowTemplate.Height = 36;
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colPriority", HeaderText = "#", Width = 42 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colName", HeaderText = "Rule & business reason", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colBasis", HeaderText = "Trigger condition (DB basis)", Width = 200 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colOffer", HeaderText = "Recommended offer", Width = 175 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colSegment", HeaderText = "Segment", Width = 78 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colMode", HeaderText = "Mode", Width = 86 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colMatched", HeaderText = "Matched", Width = 68 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatus", HeaderText = "Status", Width = 68 });
        }

        private void LayoutControls()
        {
            if (ClientSize.Width <= 40) return;
            int px(float v) => UiTheme.Px(this, v);
            var pad = px(14);
            var btnH = px(Tokens.HButton);

            var right = ClientSize.Width - pad;
            if (_btnNew.Visible)
            {
                var nw = px(112);
                _btnNew.SetBounds(right - nw, pad, nw, btnH);
                right = _btnNew.Left - px(8);
            }
            var aw = px(116);
            _btnAudits.SetBounds(right - aw, pad, aw, btnH);

            _lblTitle.Location = new Point(pad, pad);
            _lblHint.Location = new Point(pad, _lblTitle.Bottom + px(3));

            var barTop = Math.Max(_lblHint.Bottom, _btnAudits.Bottom) + px(14);
            var barH = px(38);
            if (_bar.Visible)
            {
                _bar.SetBounds(pad, barTop, px(470), barH);
                _lblStatus.Location = new Point(_bar.Right + px(12), barTop + px(8));
            }
            else
            {
                _lblStatus.Location = new Point(pad, barTop + px(4));
            }

            var gridTop = (_bar.Visible ? barTop + barH : _lblStatus.Bottom) + px(10);
            _grid.SetBounds(pad, gridTop, Math.Max(px(200), ClientSize.Width - pad * 2), Math.Max(px(200), ClientSize.Height - gridTop - pad));
        }

        private RetentionRuleView SelectedRule =>
            _grid.CurrentRow?.Tag as RetentionRuleView;

        public async Task LoadAsync()
        {
            UiTheme.ShowMessage(_lblStatus, "Loading rules…", false);
            try
            {
                _rules = await _client.RulesAsync() ?? new List<RetentionRuleView>();
                if (IsDisposed) return;
                BindGrid();
                UiTheme.ShowMessage(_lblStatus, $"{_rules.Count} rules ({_rules.Count(r => r.IsActive)} active)", false);
                LayoutControls();
            }
            catch (ApiException ex) { if (!IsDisposed) UiTheme.ShowMessage(_lblStatus, ex.Message, true); }
        }

        private static string FormatConditions(List<RuleConditionView> conds)
        {
            if (conds == null || conds.Count == 0) return "—";
            return string.Join(" · ", conds.Select(c =>
            {
                var op = c.Operator == "GT" ? ">" : c.Operator == "GTE" ? ">=" : c.Operator == "LT" ? "<" : c.Operator == "LTE" ? "<=" : c.Operator == "EQ" ? "=" : c.Operator;
                var rhs = !string.IsNullOrWhiteSpace(c.CompareToSetting) ? c.CompareToSetting : (c.ThresholdValue?.ToString("0.##") ?? "0");
                return $"{c.Metric} {op} {rhs}";
            }));
        }

        private void BindGrid(int? selectRuleId = null)
        {
            _grid.Rows.Clear();
            foreach (var r in _rules.OrderBy(x => x.Priority).ThenBy(x => x.RuleId))
            {
                var summary = string.IsNullOrWhiteSpace(r.BusinessReason) ? r.Name : $"{r.Name} — {r.BusinessReason}";
                var basis = FormatConditions(r.Conditions);
                var offer = !string.IsNullOrWhiteSpace(r.DefaultTemplate) && !string.IsNullOrWhiteSpace(r.RecommendedActionType)
                    ? $"{r.DefaultTemplate} ({r.RecommendedActionType})"
                    : r.DefaultTemplate ?? r.RecommendedActionType ?? "Staff choice";
                var idx = _grid.Rows.Add(r.Priority, summary, basis, offer, r.TargetSegment, r.ExecutionMode ?? "Manual", r.MatchedCustomers, r.IsActive ? "Active" : "Paused");
                var row = _grid.Rows[idx];
                row.Tag = r;
                if (!r.IsActive) row.DefaultCellStyle.ForeColor = Tokens.Muted;
                if (selectRuleId != null && r.RuleId == selectRuleId.Value)
                    _grid.CurrentCell = row.Cells[0];
            }
            if (_grid.Rows.Count > 0 && _grid.CurrentRow == null)
                _grid.CurrentCell = _grid.Rows[0].Cells[0];
            SyncButtons();
        }

        private void SyncButtons()
        {
            var r = SelectedRule;
            var has = r != null && _client.CanEditRules;
            _btnEdit.Enabled = has;
            _btnToggle.Enabled = has;
            if (r != null) _btnToggle.Text = r.IsActive ? "Pause rule" : "Activate rule";
            var idx = _grid.CurrentRow?.Index ?? -1;
            _btnUp.Enabled = has && idx > 0;
            _btnDown.Enabled = has && idx >= 0 && idx < _grid.Rows.Count - 1;
        }

        private async Task ToggleSelectedAsync()
        {
            var r = SelectedRule;
            if (r == null) return;
            _btnToggle.Enabled = false;
            try
            {
                await _client.ToggleRuleAsync(r.RuleId, !r.IsActive);
                await LoadAsync();
                AppEvents.Raise(AppEvents.StoreLists);
            }
            catch (ApiException ex) { if (!IsDisposed) UiTheme.ShowMessage(_lblStatus, ex.Message, true); }
            finally { if (!IsDisposed) SyncButtons(); }
        }

        private async Task MoveSelectedAsync(int delta)
        {
            var r = SelectedRule;
            if (r == null) return;
            var ordered = _rules.OrderBy(x => x.Priority).ThenBy(x => x.RuleId).ToList();
            var i = ordered.FindIndex(x => x.RuleId == r.RuleId);
            var target = i + delta;
            if (i < 0 || target < 0 || target >= ordered.Count) return;
            ordered.RemoveAt(i);
            ordered.Insert(target, r);
            try
            {
                await _client.ReorderRulesAsync(ordered.Select(x => x.RuleId).ToList());
                await LoadAsync();
                BindGrid(r.RuleId);
            }
            catch (ApiException ex) { if (!IsDisposed) UiTheme.ShowMessage(_lblStatus, ex.Message, true); }
        }

        private void OpenEditor(RetentionRuleView rule)
        {
            var panel = new RetentionRuleEditorPanel(_client, rule, async () => await LoadAsync());
            OpenPanel(panel);
        }

        private void OpenPanel(SidePanelBase panel)
        {
            if (FindForm() is MainShellForm shell) shell.OpenPanel(panel);
        }
    }

    /// <summary>Slide-over drawer for creating or editing a Dynamic Retention Rule with AND/OR conditions and guardrails.</summary>
    internal sealed class RetentionRuleEditorPanel : SidePanelBase
    {
        private readonly ConfigureStoreSettingsClient _client;
        private readonly RetentionRuleView _rule;
        private readonly Func<Task> _onSaved;

        private readonly Panel _body = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly TextBox _txtName = new TextBox { Name = "txtRuleName" };
        private readonly TextBox _txtReason = new TextBox { Name = "txtRuleReason", Multiline = true, ScrollBars = ScrollBars.Vertical };
        private readonly ComboBox _cboSegment = new ComboBox { Name = "cboRuleSegment", DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _cboMode = new ComboBox { Name = "cboRuleMode", DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown _nudMinLtv = new NumericUpDown { Name = "nudRuleMinLtv", Maximum = 10000000, DecimalPlaces = 0, Increment = 500 };
        private readonly CheckBox _chkBlockComplaint = new CheckBox { Name = "chkRuleBlockComplaint", Text = "Block promotional offers while customer has an open complaint", AutoSize = true, Checked = true };
        private readonly NumericUpDown _nudCooldown = new NumericUpDown { Name = "nudRuleCooldown", Minimum = 0, Maximum = 365 };
        private readonly ComboBox _cboActionType = new ComboBox { Name = "cboRuleActionType", DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _cboDefaultTpl = new ComboBox { Name = "cboRuleDefaultTpl", DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _cboAutoTpl = new ComboBox { Name = "cboRuleAutoTpl", DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ListBox _lstConds = new ListBox { Name = "lstRuleConditions" };
        private readonly ComboBox _cboGroup = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _cboMetric = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _cboOp = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown _nudVal = new NumericUpDown { Minimum = 0, Maximum = 1000000, DecimalPlaces = 2 };
        private readonly Button _btnAddCond = new Button { Text = "+ Condition", Tag = "secondary" };
        private readonly Button _btnRemCond = new Button { Text = "Remove", Tag = "secondary" };
        private readonly Label _lblMsg = new Label { AutoSize = false };

        private readonly List<RuleConditionView> _conditions = new List<RuleConditionView>();
        private List<EmailTemplate> _templates = new List<EmailTemplate>();
        private List<RetentionActionType> _actionTypes = new List<RetentionActionType>();

        private static readonly string[] Metrics = { "DaysSinceLastPurchase", "CycleRatio", "EngagedInWindow", "OpenComplaintDays", "RecentAvgRating", "LifetimeValue", "ReceiptsCount" };
        private static readonly string[] Ops = { "GTE", "GT", "LTE", "LT", "EQ", "NEQ" };

        public RetentionRuleEditorPanel(ConfigureStoreSettingsClient client, RetentionRuleView rule, Func<Task> onSaved)
        {
            _client = client;
            _rule = rule;
            _onSaved = onSaved;
            Width = UiTheme.Px(this, Tokens.WSidePanelWide);

            SetHeader(rule == null ? "New retention rule" : $"Edit rule: {rule.Name}",
                rule?.ExecutionMode ?? "Manual",
                "Changes apply immediately to At-risk matching and are logged to RetentionRuleAudits.");
            btnSave.Text = "Save rule";

            _cboSegment.Items.AddRange(new object[] { "At risk", "Lost" });
            _cboMode.Items.AddRange(new object[] { "Manual", "AutoQueue", "Autonomous" });
            _cboMetric.Items.AddRange(Metrics);
            _cboOp.Items.AddRange(Ops);
            _cboGroup.Items.AddRange(new object[] { "Group 1 (AND)", "Group 2 (OR)" });
            _cboSegment.SelectedIndex = 0;
            _cboMode.SelectedIndex = 0;
            _cboMetric.SelectedIndex = 0;
            _cboOp.SelectedIndex = 0;
            _cboGroup.SelectedIndex = 0;

            BuildForm();
            btnSave.Click += async (s, e) => await SaveRuleInternalAsync();
        }

        private void BuildForm()
        {
            int px(float v) => UiTheme.Px(this, v);
            var x = px(18);
            var w = Math.Max(px(340), Width - x * 2 - SystemInformation.VerticalScrollBarWidth - px(10));
            var hIn = px(Tokens.HInput);

            var pairs = new (Label Lbl, Control Ctrl, int H)[]
            {
                (new Label { Text = "Rule name", Tag = "field-label", AutoSize = true }, _txtName, hIn),
                (new Label { Text = "Business reason (shown on Promotion Grounds Dossier)", Tag = "field-label", AutoSize = true }, _txtReason, px(64)),
                (new Label { Text = "Target segment", Tag = "field-label", AutoSize = true }, _cboSegment, hIn),
                (new Label { Text = "Execution mode (Manual · AutoQueue draft · Autonomous auto-send)", Tag = "field-label", AutoSize = true }, _cboMode, hIn),
                (new Label { Text = "Minimum lifetime value (₱, 0 = no minimum)", Tag = "field-label", AutoSize = true }, _nudMinLtv, hIn),
                (new Label { Text = "Rule cooldown override (days, 0 = store default)", Tag = "field-label", AutoSize = true }, _nudCooldown, hIn),
                (new Label { Text = "Recommended action type", Tag = "field-label", AutoSize = true }, _cboActionType, hIn),
                (new Label { Text = "Default email template", Tag = "field-label", AutoSize = true }, _cboDefaultTpl, hIn),
                (new Label { Text = "Autonomous send template (optional)", Tag = "field-label", AutoSize = true }, _cboAutoTpl, hIn),
            };

            var lblCond = new Label { Text = "Conditions (same group = AND, different groups = OR)", Tag = "field-label", AutoSize = true };

            foreach (var p in pairs) { _body.Controls.Add(p.Lbl); _body.Controls.Add(p.Ctrl); }
            _body.Controls.Add(_chkBlockComplaint);
            _body.Controls.AddRange(new Control[] { lblCond, _lstConds, _cboGroup, _cboMetric, _cboOp, _nudVal, _btnAddCond, _btnRemCond, _lblMsg });
            pnlBody.Controls.Add(_body);
            UiTheme.Apply(this);

            // Lay out AFTER UiTheme.Apply so framed input borders never overlap field labels
            var y = px(12);
            for (var i = 0; i < pairs.Length; i++)
            {
                y = UiTheme.PlaceField(pairs[i].Lbl, pairs[i].Ctrl, x, y, w, pairs[i].H) + px(12);
                if (i == 4)
                {
                    _chkBlockComplaint.Location = new Point(x, y);
                    y = _chkBlockComplaint.Bottom + px(12);
                }
            }

            lblCond.Location = new Point(x, y);
            _lstConds.SetBounds(x, lblCond.Bottom + px(6), w, px(88));
            y = _lstConds.Bottom + px(10);

            _cboGroup.SetBounds(x, y, px(112), hIn);
            _cboMetric.SetBounds(_cboGroup.Right + px(6), y, px(152), hIn);
            _cboOp.SetBounds(_cboMetric.Right + px(6), y, px(64), hIn);
            _nudVal.SetBounds(_cboOp.Right + px(6), y, Math.Max(px(80), x + w - (_cboOp.Right + px(6))), hIn);
            y = _cboGroup.Bottom + px(10);

            _btnAddCond.SetBounds(x, y, px(114), px(Tokens.HButton));
            _btnRemCond.SetBounds(_btnAddCond.Right + px(8), y, px(92), px(Tokens.HButton));
            _btnAddCond.Click += (s, e) => AddCondition();
            _btnRemCond.Click += (s, e) => RemoveCondition();
            y = _btnAddCond.Bottom + px(10);

            _lblMsg.SetBounds(x, y, w, px(28));
            _body.AutoScrollMinSize = new Size(0, _lblMsg.Bottom + px(16));

            if (_rule != null)
            {
                _txtName.Text = _rule.Name;
                _txtReason.Text = _rule.BusinessReason ?? "";
                _cboSegment.SelectedItem = _rule.TargetSegment ?? "At risk";
                _cboMode.SelectedItem = _rule.ExecutionMode ?? "Manual";
                _nudMinLtv.Value = _rule.MinLifetimeValue ?? 0;
                _chkBlockComplaint.Checked = _rule.BlockIfOpenComplaint;
                _nudCooldown.Value = _rule.CooldownDays ?? 0;
                if (_rule.Conditions != null) _conditions.AddRange(_rule.Conditions);
            }
            else
            {
                _conditions.Add(new RuleConditionView { LogicalGroup = 1, Metric = "DaysSinceLastPurchase", Operator = "GTE", ThresholdValue = 90 });
            }
            RefreshConditions();
        }

        protected override async Task OnLoadDataAsync()
        {
            try
            {
                var tplTask = _client.ActiveTemplatesAsync();
                var actTask = _client.ActionTypesAsync();
                await Task.WhenAll(tplTask, actTask);
                _templates = tplTask.Result;
                _actionTypes = actTask.Result;
                if (IsDisposed) return;

                _cboActionType.Items.Clear();
                _cboActionType.Items.Add(new PickItem(null, "(None)"));
                foreach (var a in _actionTypes) _cboActionType.Items.Add(new PickItem(a.ActionTypeId, a.Name));
                SelectPick(_cboActionType, _rule?.RecommendedActionTypeId);

                foreach (var cb in new[] { _cboDefaultTpl, _cboAutoTpl })
                {
                    cb.Items.Clear();
                    cb.Items.Add(new PickItem(null, "(None)"));
                    foreach (var t in _templates) cb.Items.Add(new PickItem(t.TemplateId, t.Name));
                }
                SelectPick(_cboDefaultTpl, _rule?.DefaultTemplateId);
                SelectPick(_cboAutoTpl, _rule?.AutoSendTemplateId);
            }
            catch (ApiException ex) { if (!IsDisposed) UiTheme.ShowMessage(_lblMsg, ex.Message, true); }
        }

        private static void SelectPick(ComboBox cb, int? id)
        {
            for (var i = 0; i < cb.Items.Count; i++)
            {
                if (cb.Items[i] is PickItem p && Equals(p.Value, id)) { cb.SelectedIndex = i; return; }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private void AddCondition()
        {
            _conditions.Add(new RuleConditionView
            {
                LogicalGroup = (byte)(_cboGroup.SelectedIndex + 1),
                Metric = _cboMetric.SelectedItem?.ToString() ?? "DaysSinceLastPurchase",
                Operator = _cboOp.SelectedItem?.ToString() ?? "GTE",
                ThresholdValue = _nudVal.Value
            });
            RefreshConditions();
        }

        private void RemoveCondition()
        {
            var i = _lstConds.SelectedIndex;
            if (i >= 0 && i < _conditions.Count) { _conditions.RemoveAt(i); RefreshConditions(); }
        }

        private void RefreshConditions()
        {
            _lstConds.Items.Clear();
            foreach (var c in _conditions)
            {
                var rhs = !string.IsNullOrWhiteSpace(c.CompareToSetting) ? c.CompareToSetting : (c.ThresholdValue?.ToString("0.##") ?? "0");
                _lstConds.Items.Add($"[Group {c.LogicalGroup}] {c.Metric} {c.Operator} {rhs}");
            }
        }

        private async Task SaveRuleInternalAsync()
        {
            var name = _txtName.Text.Trim();
            if (name.Length == 0) { UiTheme.ShowMessage(_lblMsg, "Enter a rule name.", true); return; }
            if (_conditions.Count == 0) { UiTheme.ShowMessage(_lblMsg, "Add at least one condition.", true); return; }

            btnSave.Enabled = false;
            try
            {
                var dto = new RetentionRuleSaveDto
                {
                    Name = name,
                    BusinessReason = _txtReason.Text.Trim(),
                    TargetSegment = _cboSegment.SelectedItem?.ToString() ?? "At risk",
                    ExecutionMode = _cboMode.SelectedItem?.ToString() ?? "Manual",
                    MinLifetimeValue = _nudMinLtv.Value > 0 ? (decimal?)_nudMinLtv.Value : null,
                    BlockIfOpenComplaint = _chkBlockComplaint.Checked,
                    CooldownDays = _nudCooldown.Value > 0 ? (int?)_nudCooldown.Value : null,
                    RecommendedActionTypeId = (_cboActionType.SelectedItem as PickItem)?.Value as int?,
                    DefaultTemplateId = (_cboDefaultTpl.SelectedItem as PickItem)?.Value as int?,
                    AutoSendTemplateId = (_cboAutoTpl.SelectedItem as PickItem)?.Value as int?,
                    Priority = _rule?.Priority,
                    IsActive = _rule?.IsActive ?? true,
                    Conditions = _conditions.ToList()
                };
                await _client.SaveRuleAsync(_rule?.RuleId, dto);
                if (_onSaved != null) await _onSaved();
                AppEvents.Raise(AppEvents.StoreLists);
                ClosePanel();
            }
            catch (ApiException ex) { if (!IsDisposed) UiTheme.ShowMessage(_lblMsg, ex.Message, true); }
            finally { if (!IsDisposed) btnSave.Enabled = true; }
        }
    }

    /// <summary>Slide-over drawer listing RetentionRuleAudits with explicit empty state (FRONTEND.md §3).</summary>
    internal sealed class RuleAuditsPanel : SidePanelBase
    {
        private readonly ConfigureStoreSettingsClient _client;
        private readonly Label _lblEmpty = new Label { Text = "Loading rule audit history…", Tag = "hint", Dock = DockStyle.Top, Height = 48, Padding = new Padding(16, 14, 16, 0), Visible = true };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Tokens.Surface, BorderStyle = BorderStyle.None, Visible = false };

        public RuleAuditsPanel(ConfigureStoreSettingsClient client)
        {
            _client = client;
            Width = UiTheme.Px(this, Tokens.WSidePanelWide);
            SetHeader("Rule audit history", "Governance", "Every creation, edit, reorder, and activation change recorded in RetentionRuleAudits.");
            btnSave.Visible = false;
            btnCancel.Text = "Close";

            _grid.Columns.Add("colAt", "When");
            _grid.Columns.Add("colAction", "Action");
            _grid.Columns.Add("colRule", "Rule");
            _grid.Columns.Add("colBy", "Changed by");

            pnlBody.Controls.Add(_grid);
            pnlBody.Controls.Add(_lblEmpty);
            UiTheme.Apply(this);
        }

        protected override async Task OnLoadDataAsync()
        {
            try
            {
                var rows = await _client.RuleAuditsAsync() ?? new List<RetentionRuleAuditView>();
                if (IsDisposed) return;
                _grid.Rows.Clear();
                if (rows.Count == 0)
                {
                    _lblEmpty.Text = "No rule edits yet — using the 4 seeded system default rules.";
                    _lblEmpty.Visible = true;
                    _grid.Visible = false;
                    return;
                }
                _lblEmpty.Visible = false;
                _grid.Visible = true;
                foreach (var a in rows)
                    _grid.Rows.Add(a.ChangedAt.ToString("MMM d, yyyy HH:mm"), a.Action, a.RuleName ?? $"Rule #{a.RuleId}", a.ChangedByName);
            }
            catch (ApiException ex)
            {
                if (!IsDisposed) { _lblEmpty.Text = ex.Message; _lblEmpty.Visible = true; _grid.Visible = false; }
            }
        }
    }
}
