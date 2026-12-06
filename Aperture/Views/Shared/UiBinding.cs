using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>A grid column: which property, its header, an optional format, and a weight for its width.</summary>
    public sealed class Col
    {
        public string Property;
        public string Header;
        public string Format;
        public float Weight = 100;

        public Col(string property, string header, string format = null, float weight = 100)
        {
            Property = property; Header = header; Format = format; Weight = weight;
        }
    }

    /// <summary>
    /// Reusable data binding for designer controls (DRY): every grid and combo box in
    /// the app is filled through these helpers. Styling stays in UiTheme (Themes folder).
    /// </summary>
    public static class UiBinding
    {
        public const string Money = "₱#,##0.00";   // Philippine peso, as in the guide
        public const string Date = "yyyy-MM-dd";
        public const string DateTime = "yyyy-MM-dd HH:mm";

        /// <summary>Shows rows in a grid whose columns the designer declares (no auto-generated ones).</summary>
        public static void ShowRows<T>(this DataGridView grid, IEnumerable<T> rows)
        {
            grid.AutoGenerateColumns = false;
            grid.DataSource = rows?.ToList() ?? new List<T>();
        }

        /// <summary>
        /// Shows rows with columns that change with the grid's mode (Store settings' lists, the graph detail's records):
        /// the columns are built here when the set changes. Fixed columns belong in the designer.
        /// </summary>
        public static void ShowRows<T>(this DataGridView grid, IEnumerable<T> rows, params Col[] columns)
        {
            grid.AutoGenerateColumns = false;
            if (grid.Columns.Count != columns.Length || grid.Columns.Cast<DataGridViewColumn>()
                    .Select(c => c.DataPropertyName).Zip(columns, (a, b) => a != b.Property).Any(x => x))
            {
                grid.Columns.Clear();
                foreach (var c in columns)
                {
                    var col = new DataGridViewTextBoxColumn
                    {
                        DataPropertyName = c.Property,
                        HeaderText = c.Header,
                        Name = "col" + c.Property,
                        FillWeight = c.Weight,
                        SortMode = DataGridViewColumnSortMode.NotSortable
                    };
                    if (c.Format != null) col.DefaultCellStyle.Format = c.Format;
                    if (c.Format == Money) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    col.MinimumWidth = MinimumWidthFor(c);
                    grid.Columns.Add(col);
                }
            }
            grid.DataSource = rows?.ToList() ?? new List<T>();
            // Raising a column's minimum width (pill columns, the DPI scale) makes the grid rebalance the other columns' fill
            // weights; set the asked-for weights again so a short Date column doesn't end up wider than the names.
            foreach (var c in columns)
            {
                var col = grid.Columns["col" + c.Property];
                if (col != null && Math.Abs(col.FillWeight - c.Weight) > 0.5f) col.FillWeight = c.Weight;
            }
        }

        // Columns that must stay readable in a narrow grid: dates, amounts, status pills and names.
        // Free-text columns share what is left and end in "…".
        private static readonly string[] PillSuffixes = { "Status", "Availability", "Segment", "Outcome" };
        private static readonly string[] PersonProperties = { "CustomerName", "FullName", "Customer" };

        private static int MinimumWidthFor(Col c)
        {
            if (c.Format == DateTime) return 132;
            if (c.Format == Date) return 98;
            if (c.Format == Money) return 112;   // "₱124,990.00"
            if (PillSuffixes.Any(sfx => c.Property.EndsWith(sfx, StringComparison.Ordinal))) return 90;   // UiKit widens it to the longest pill
            if (PersonProperties.Contains(c.Property)) return 110;
            if (c.Property == "Kind" || c.Property == "RoleName") return 90;   // "Complaint", "Feedback", "Admin Client"
            return 60;
        }

        /// <summary>The object behind the selected grid row, or null.</summary>
        public static T Selected<T>(this DataGridView grid) where T : class =>
            grid.CurrentRow?.DataBoundItem as T;

        /// <summary>Fills a combo box from objects; optionally with a blank first item.</summary>
        public static void BindItems<T>(this ComboBox combo, IEnumerable<T> items, string display, string value,
            string blankText = null) where T : class
        {
            // Items (not DataSource), so the blank placeholder and the real items can share one list;
            // DisplayMember is read per item.
            combo.BeginUpdate();
            combo.DataSource = null;
            combo.Items.Clear();
            combo.DisplayMember = display;
            if (blankText != null) combo.Items.Add(new Blank(blankText));
            foreach (var item in items) combo.Items.Add(item);
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.SelectedIndex = combo.Items.Count > 0 ? 0 : -1;
            combo.EndUpdate();
        }

        /// <summary>Fills a combo box with fixed strings.</summary>
        public static void BindStrings(this ComboBox combo, IEnumerable<string> items, string selected = null)
        {
            combo.DataSource = null;
            combo.Items.Clear();
            combo.Items.AddRange(items.Cast<object>().ToArray());
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.SelectedItem = selected ?? (combo.Items.Count > 0 ? combo.Items[0] : null);
        }

        /// <summary>The selected item as T, or null when the blank item (or nothing) is selected.</summary>
        public static T SelectedItemAs<T>(this ComboBox combo) where T : class => combo.SelectedItem as T;

        /// <summary>Selects the item whose value property equals the given id (or the blank item).</summary>
        public static void SelectById<T>(this ComboBox combo, Func<T, bool> match) where T : class
        {
            for (var i = 0; i < combo.Items.Count; i++)
                if (combo.Items[i] is T item && match(item)) { combo.SelectedIndex = i; return; }
            if (combo.Items.Count > 0 && combo.Items[0] is Blank) combo.SelectedIndex = 0;
        }

        /// <summary>Placeholder first item ("— none —").</summary>
        public sealed class Blank
        {
            public Blank(string text) { Text = text; }
            public string Text { get; }
            // Property names the combo may ask for:
            public string Name => Text;
            public string Display => Text;
            public string ProductName => Text;
            public string CustomerName => Text;
            public string Label => Text;
            public override string ToString() => Text;
        }
    }
}
