using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Shared.Base
{
    /// <summary>
    /// Every screen inherits this. It gives the top bar (title, helper subtitle, actions), the paging
    /// state (Query, Filters, Page, PageSize, Total) and ONE hook, LoadPageAsync(query, page, size),
    /// that the search box, the filters, the filter chips and the pager all call. Typing or filtering
    /// resets to page 1; a newer request cancels an older one; the current rows stay visible (dimmed)
    /// until the new page arrives. The shell reuses the view, so its state survives switching away.
    /// </summary>
    public partial class ViewBase : UserControl, IListHost
    {
        private CancellationTokenSource _cts;
        private bool _shownOnce;
        private readonly Dictionary<string, KeyValuePair<string, object>> _filters = new Dictionary<string, KeyValuePair<string, object>>();

        public ViewBase()
        {
            InitializeComponent();
        }

        // ---------------- paging state ----------------
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Query { get; private set; } = "";

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Page { get; private set; } = 1;

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int PageSize { get; private set; } = Tokens.PageSizeDefault;

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Total { get; private set; }

        /// <summary>Word used in the count label: "45 customers".</summary>
        protected virtual string CountNoun => "rows";

        /// <summary>The count word for one: "1 person", "1 category", "1 sale" (Revisions R4: the list said "1 people").</summary>
        public static string One(string noun)
        {
            if (string.IsNullOrEmpty(noun)) return noun;
            if (noun.EndsWith("people")) return noun.Substring(0, noun.Length - 6) + "person";
            if (noun.EndsWith("ies")) return noun.Substring(0, noun.Length - 3) + "y";
            return noun.EndsWith("s") ? noun.Substring(0, noun.Length - 1) : noun;
        }

        /// <summary>The screen's one data call: fill the grid with this page and return the total count.</summary>
        protected virtual Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct) => Task.FromResult(0);

        /// <summary>U4: a screen shown inside another (Interactions as a Follow-ups tab) drops its own title row.</summary>
        public void HideHeader() => pnlTop.Visible = false;

        /// <summary>Runs the first time the view is shown (load lookups here, then the first page).</summary>
        protected virtual Task OnFirstShownAsync() => RefreshAsync();

        protected bool IsRuntime => !DesignMode && LicenseManager.UsageMode != LicenseUsageMode.Designtime;

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (!IsRuntime || _shownOnce) return;
            _shownOnce = true;
            pnlTop.SendToBack();   // dock the top bar first, above the screen's own tool rows
            UiTheme.Apply(this);
            WireSorting();
            // until its first page arrives an empty list says "Loading…", never its empty-state text (F7)
            var grid = MainGrid;
            var mine = grid != null && OwnerOf(grid) == this;
            if (mine) UiTheme.SetLoading(grid, true);
            try { await OnFirstShownAsync(); }
            catch (OperationCanceledException) { }   // left the screen (or clicked a KPI) before the first page arrived
            catch (ApiException ex) { ShowError(ex.Message); }
            finally { if (mine && _cts == null) UiTheme.SetLoading(grid, false); }
            Offline.ScreenLoaded();   // the offline copy refreshes after the first screen, not beside it (PERF-03)
        }

        private static ViewBase OwnerOf(Control c)
        {
            for (var p = c.Parent; p != null; p = p.Parent) if (p is ViewBase v) return v;
            return null;
        }

        /// <summary>A search or a filter is on: an empty list then says nothing matches, not that there is nothing yet.</summary>
        protected bool IsFiltered => !string.IsNullOrEmpty(Query) || _filters.Count > 0;

        // ---------------- controls found by role ----------------
        protected DataGridView MainGrid => Find<DataGridView>(this, c => true);
        private FlowLayoutPanel ListPager => Find<FlowLayoutPanel>(this, c => UiTheme.RoleOf(c) == "pager");
        private FlowLayoutPanel ListFilters => Find<FlowLayoutPanel>(this, c => UiTheme.RoleOf(c) == "filter-chips");
        private Label CountLabel => Find<Label>(this, c => c.Name == "lblCount");
        private TextBox SearchBox => Find<TextBox>(this, c => UiTheme.RoleOf(c) == "search");

        private const string SearchChip = "__search";

        /// <summary>Active filters as chips; the search text is shown first, like any other filter.</summary>
        private IEnumerable<KeyValuePair<string, string>> Chips()
        {
            if (!string.IsNullOrEmpty(Query)) yield return new KeyValuePair<string, string>(SearchChip, $"Search: “{Query}”");
            foreach (var f in _filters) yield return new KeyValuePair<string, string>(f.Key, f.Value.Key);
        }

        private static T Find<T>(Control root, Func<T, bool> match) where T : Control
        {
            foreach (Control c in root.Controls)
            {
                if (c is T t && match(t)) return t;
                if (c is ViewBase) continue;   // nested editors keep their own lists
                var found = Find(c, match);
                if (found != null) return found;
            }
            return null;
        }

        // ---------------- a change elsewhere ----------------
        private Func<Task> _whenShown;

        /// <summary>
        /// A save on another screen (AppEvents): reload now if this screen is on show, otherwise once it is next shown, so
        /// hidden screens send no requests (PERF-20). <paramref name="refresh"/> defaults to <see cref="RefreshAsync"/>.
        /// </summary>
        protected async Task RefreshWhenShownAsync(Func<Task> refresh = null)
        {
            if (IsDisposed || !_shownOnce) return;   // not loaded yet: its first load reads the latest
            var run = refresh ?? RefreshAsync;
            if (Visible)
            {
                _whenShown = null;
                try { await run(); }
                catch (OperationCanceledException) { }   // a newer request or a page change replaced this one
            }
            else _whenShown = run;
        }

        /// <summary>Reload when next shown (now, if on show): the shell's screens loaded while offline.</summary>
        public void MarkStale() => _ = RefreshWhenShownAsync();

        protected override async void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible || IsDisposed || _whenShown == null) return;
            var run = _whenShown;
            _whenShown = null;
            try { await run(); }
            catch (OperationCanceledException) { }
            catch (ApiException ex) { ShowError(ex.Message); }
        }

        // ---------------- load ----------------
        /// <summary>Loads the current page. Cancels a request still running.</summary>
        public async Task RefreshAsync()
        {
            _cts?.Cancel();
            ClearError();
            var cts = _cts = new CancellationTokenSource();
            var grid = MainGrid;
            UiTheme.SetLoading(grid, true);
            Pager.UpdatePager(ListPager, Page, PageSize, Total, loading: true);
            if (CountLabel != null) CountLabel.Text = string.IsNullOrEmpty(Query) ? "Loading…" : "Searching…";
            UseWaitCursor = true;
            try
            {
                var total = await LoadPageAsync(Query, Page, PageSize, cts.Token);
                if (cts.IsCancellationRequested) return;
                Total = total;
                // A page past the end (e.g. after a filter) falls back to the last page.
                var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
                if (Page > pages) { Page = pages; await RefreshAsync(); return; }
                if (grid != null) grid.AccessibleDescription = EmptyText();
            }
            catch (OperationCanceledException) { return; }
            catch (ApiException ex)
            {
                if (cts.IsCancellationRequested) return;
                if (grid != null) { grid.AccessibleDescription = ex.Message; grid.DataSource = null; }
                Total = 0;
            }
            finally
            {
                if (ReferenceEquals(_cts, cts))
                {
                    UseWaitCursor = false;
                    UiTheme.SetLoading(grid, false);
                    Pager.UpdatePager(ListPager, Page, PageSize, Total, loading: false);
                    FilterChips.ShowFilters(ListFilters, Chips());
                    if (CountLabel != null) CountLabel.Text = $"{Total:N0} {(Total == 1 ? One(CountNoun) : CountNoun)}";
                }
            }
        }

        /// <summary>What an empty list says (plan 7: why it's empty and what to do).</summary>
        protected virtual string EmptyText() =>
            !string.IsNullOrEmpty(Query) || _filters.Count > 0
                ? $"No {CountNoun} match the search or filters."
                : $"No {CountNoun} yet.";

        // ---------------- filters ----------------
        /// <summary>Sets a filter (shown as a removable chip) and reloads from page 1.</summary>
        protected void SetFilter(string key, string chipText, object value)
        {
            if (value == null || (value is string s && s.Length == 0)) _filters.Remove(key);
            else _filters[key] = new KeyValuePair<string, object>(chipText, value);
            Page = 1;
            _ = RefreshAsync();
        }

        /// <summary>Sets a filter without reloading (a default filter set before the first load).</summary>
        protected void SetFilterSilently(string key, string chipText, object value)
        {
            if (value == null) _filters.Remove(key);
            else _filters[key] = new KeyValuePair<string, object>(chipText, value);
        }

        protected object FilterValue(string key) => _filters.TryGetValue(key, out var v) ? v.Value : null;

        /// <summary>
        /// Starts the list over before it opens filtered from elsewhere (a dashboard tile): every chip, the search, the
        /// sort and the page go, and each dropdown is reset. Doesn't load: the caller sets its filters, then refreshes.
        /// </summary>
        protected void ResetFilters()
        {
            foreach (var key in _filters.Keys.ToList()) OnFilterRemoved(key);
            _filters.Clear();
            if (SearchBox != null) UiTheme.ClearSearch(SearchBox);
            Query = "";
            Page = 1;
            Sort = null;
            ShowSortGlyph(MainGrid);
        }

        // ---------------- column sorting (FRONTEND-HANDOFF §6.2 item 1) ----------------
        /// <summary>
        /// The columns the API can sort by: the column's DataPropertyName → the API's sortBy key. A click on such a header
        /// sorts by it (first click: the column's natural order, see <see cref="SortStartsDescending"/>), a second click
        /// reverses it, and the list reloads from page 1. Other headers stay plain. Empty (the default) = no sorting.
        /// </summary>
        protected virtual IReadOnlyDictionary<string, string> SortKeys => NoSort;
        private static readonly IReadOnlyDictionary<string, string> NoSort = new Dictionary<string, string>();

        /// <summary>Dates, money and counts start newest or largest first; names and codes A to Z.</summary>
        protected virtual bool SortStartsDescending(string sortBy) => sortBy != "dueDate" &&   // due dates: soonest first
            System.Text.RegularExpressions.Regex.IsMatch(sortBy, "(At|Date|Value|Count|total|daysSinceLast|rating|lifetimeValue|saleDate|createdAt)$");

        /// <summary>The order the user picked, for the use-case client's request (null = the API's default order).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Aperture_CRM.Models.Shared.Common.ListSort Sort { get; private set; }

        private void WireSorting()
        {
            var grid = MainGrid;
            if (grid == null) return;
            foreach (DataGridViewColumn c in grid.Columns)
                c.SortMode = SortKeys.ContainsKey(c.DataPropertyName ?? "") ? DataGridViewColumnSortMode.Programmatic : DataGridViewColumnSortMode.NotSortable;
            if (SortKeys.Count == 0) return;
            grid.ColumnHeaderMouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && e.ColumnIndex >= 0) SortBy(grid.Columns[e.ColumnIndex]);
            };
            grid.DataBindingComplete += (s, e) => ShowSortGlyph(grid);   // a new DataSource clears the glyph
        }

        /// <summary>An order set from elsewhere (a dashboard tile: lowest rating first). Doesn't load; the glyph shows on its column, if any.</summary>
        protected void SetSort(string by, string dir)
        {
            Sort = by == null ? null : new Aperture_CRM.Models.Shared.Common.ListSort(by, dir);
            ShowSortGlyph(MainGrid);
        }

        /// <summary>Sorts by a column (the header click, or a harness). Returns false for a column the API can't sort by.</summary>
        public bool SortBy(DataGridViewColumn column)
        {
            if (column == null || !SortKeys.TryGetValue(column.DataPropertyName ?? "", out var key)) return false;
            var dir = Sort?.By == key ? (Sort.Dir == "asc" ? "desc" : "asc") : (SortStartsDescending(key) ? "desc" : "asc");
            Sort = new Aperture_CRM.Models.Shared.Common.ListSort(key, dir);
            ShowSortGlyph(column.DataGridView);
            Page = 1;
            _ = RefreshAsync();
            return true;
        }

        private void ShowSortGlyph(DataGridView grid)
        {
            if (grid == null) return;
            foreach (DataGridViewColumn c in grid.Columns)
            {
                if (c.SortMode != DataGridViewColumnSortMode.Programmatic) continue;
                var on = Sort != null && SortKeys.TryGetValue(c.DataPropertyName ?? "", out var k) && k == Sort.By;
                c.HeaderCell.SortGlyphDirection = !on ? SortOrder.None : Sort.Dir == "asc" ? SortOrder.Ascending : SortOrder.Descending;
            }
        }

        /// <summary>Called when a chip is removed, so the screen can reset its dropdown.</summary>
        protected virtual void OnFilterRemoved(string key) { }

        // ---------------- IListHost ----------------
        void IListHost.OnSearch(string query)
        {
            Query = query ?? "";
            Page = 1;
            _ = RefreshAsync();
        }

        void IListHost.OnPage(int page)
        {
            Page = Math.Max(1, page);
            _ = RefreshAsync();
        }

        void IListHost.OnPageSize(int size)
        {
            PageSize = size;
            Page = 1;
            _ = RefreshAsync();
        }

        void IListHost.OnRemoveFilter(string key)
        {
            if (key == SearchChip) { UiTheme.ClearSearch(SearchBox); Query = ""; }
            _filters.Remove(key);
            OnFilterRemoved(key);
            Page = 1;
            _ = RefreshAsync();
        }

        void IListHost.OnClearFilters()
        {
            foreach (var key in _filters.Keys.ToList()) OnFilterRemoved(key);
            _filters.Clear();
            UiTheme.ClearSearch(SearchBox);
            Query = "";
            Page = 1;
            _ = RefreshAsync();
        }

        // ---------------- actions ----------------
        /// <summary>Runs an action with a wait cursor; API errors (403, 409...) appear in the top bar.</summary>
        protected async Task<bool> RunApiAsync(Func<Task> action)
        {
            ClearError();
            UseWaitCursor = true;
            try
            {
                await action();
                return true;
            }
            catch (ApiException ex)
            {
                ShowError(ex.Message);
                return false;
            }
            finally { UseWaitCursor = false; }
        }

        /// <summary>Diagnostics only (test harness): every error shown is also written here.</summary>
        public static Action<string> ErrorSink { get; set; }

        /// <summary>
        /// Shows an error on the subtitle line of the top bar, in red, until the next load or action (no message box).
        /// A nested list (its own top bar hidden) shows it in the screen that holds it.
        /// </summary>
        protected void ShowError(string message)
        {
            ErrorSink?.Invoke($"{GetType().Name}: {message}");
            var view = MessageHost();
            view.lblError.Location = view.lblSubtitle.Location;
            view.lblError.Width = Math.Max(UiTheme.Px(view, 120), view.flpActions.Left - view.lblError.Left - UiTheme.Px(view, 12));
            view.lblSubtitle.Visible = false;
            UiTheme.ShowMessage(view.lblError, message, isError: true);
        }

        /// <summary>Hides the error line and brings the subtitle back.</summary>
        protected void ClearError()
        {
            var view = MessageHost();
            if (!view.lblError.Visible) return;
            UiTheme.ShowMessage(view.lblError, "", isError: true);
            view.lblSubtitle.Visible = true;
        }

        private ViewBase MessageHost()
        {
            for (Control c = this; c != null; c = c.Parent)
                if (c is ViewBase v && v.pnlTop.Visible) return v;
            return this;
        }

        /// <summary>Opens a dialog over the shell and returns true when it was saved.</summary>
        protected bool ShowDialog(Form dialog)
        {
            using (dialog) return dialog.ShowDialog(FindForm()) == DialogResult.OK;
        }
    }
}
