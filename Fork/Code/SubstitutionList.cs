using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using Triggernometry.Core;
using Triggernometry.Localization;
using Triggernometry.UI.CustomControls;
using Scopes = Triggernometry.Core.Configuration.Substitution.SubstitutionScopeEnum;
using Substitution = Triggernometry.Core.Configuration.Substitution;

namespace Triggernometry.UI.Forms
{
    // The substitution list in the settings: columns for on/off and regex, save button, sorting and filtering.
    // The official list and its handlers stay in ConfigurationForm2.cs; this replaces them when the window opens.
    public partial class ConfigurationForm2
    {
        private DataGridViewCheckBoxColumn colSubEnabled;
        private DataGridViewCheckBoxColumn colSubRegex;
        private ToolStripButton btnSubSave;
        private Image subsClearIcon;

        // What the list shows: subs, filtered and sorted. The order in subs (= order of execution) is not affected.
        private List<Substitution> subsView = new List<Substitution>();
        private DataGridViewColumn subsSortColumn;
        private bool subsSortDescending;
        private bool? subsFilterEnabled;
        private bool? subsFilterRegex;
        private Scopes subsFilterScopes;
        private bool subsFilterNoScope;
        private int subsHotClearColumn = -1;

        private const int SubsHeaderIconSize = 9;
        private const int SubsHeaderButtonSize = 16;
        private const int SubsHeaderSideWidth = 20; // button and the space around it
        private const int SubsHeaderTextMargin = 4;
        // Not a const: ExecuteCommand/AddExecuteCommand.cs would need Windows Forms to copy it.
        private static readonly TextFormatFlags SubsHeaderTextFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoClipping;

        /// <summary> Called right after InitializeComponent, so that translation and font also reach the new controls. </summary>
        private void ExtendSubstitutionList()
        {
            // The official handlers expect the official columns.
            dgvSubstitutions.CellValueNeeded -= dgvSubstitutions_CellValueNeeded;
            dgvSubstitutions.CellDoubleClick -= dgvSubstitutions_CellDoubleClick;
            dgvSubstitutions.KeyDown -= dgvSubstitutions_KeyDown;
            btnSubAdd.Click -= btnSubAdd_Click;
            btnSubEdit.Click -= btnSubEdit_Click;
            btnSubRemove.Click -= btnSubRemove_Click;

            colSubEnabled = new DataGridViewCheckBoxColumn { Name = "colSubEnabled", HeaderText = "On", MinimumWidth = 6, Width = 45, ReadOnly = true, Resizable = DataGridViewTriState.False };
            colSubRegex = new DataGridViewCheckBoxColumn { Name = "colSubRegex", HeaderText = "Regex", MinimumWidth = 6, Width = 55, ReadOnly = true, Resizable = DataGridViewTriState.False };
            dgvSubstitutions.Columns.Insert(0, colSubEnabled);
            dgvSubstitutions.Columns.Insert(1, colSubRegex);
            foreach (var column in new[] { colSubSearchFor, colSubReplaceWith, colSubScope })
                column.SortMode = DataGridViewColumnSortMode.Programmatic;

            dgvSubstitutions.CellValueNeeded += subsList_CellValueNeeded;
            dgvSubstitutions.CellClick += subsList_CellClick;
            dgvSubstitutions.CellDoubleClick += subsList_CellDoubleClick;
            dgvSubstitutions.CellFormatting += subsList_CellFormatting;
            dgvSubstitutions.CellMouseLeave += (sender, e) => SetSubstitutionHotClearButton(-1);
            dgvSubstitutions.CellMouseMove += subsList_CellMouseMove;
            dgvSubstitutions.CellPainting += subsList_CellPainting;
            dgvSubstitutions.ColumnHeaderMouseClick += subsList_ColumnHeaderMouseClick;
            dgvSubstitutions.KeyDown += subsList_KeyDown;
            dgvSubstitutions.FontChanged += (sender, e) => FitSubstitutionColumns();
            Shown += (sender, e) => FitSubstitutionColumns();
            btnSubAdd.Click += (sender, e) => EditSubstitution(null);
            btnSubEdit.Click += (sender, e) => EditSubstitution(subsView[dgvSubstitutions.SelectedRows[0].Index]);
            btnSubRemove.Click += (sender, e) => RemoveSubstitutions();

            // Same icons as in the main window.
            var mainResources = new ComponentResourceManager(typeof(UserInterface));
            subsClearIcon = (Image)mainResources.GetObject("btnRemoveTrigger.Image");
            btnSubSave = new ToolStripButton
            {
                Name = "btnSubSave",
                Text = "Save",
                Enabled = false,
                ImageTransparentColor = Color.Magenta,
                Padding = new Padding(4),
                Image = (Image)mainResources.GetObject("btnSaveConfig.Image")
            };
            btnSubSave.Click += subsSave_Click;
            tlsSubstitutions.Items.Add(btnSubSave);
        }

        /// <summary> Called after the official code filled the list, which does not copy the fork's own fields. </summary>
        private void LoadExtendedSubstitutions(Configuration cfg)
        {
            subs = CopySubstitutions(cfg.Substitutions);
            subs.Sort();
            FitSubstitutionColumns();
            RefreshSubstitutionView();
        }

        private static List<Substitution> CopySubstitutions(IEnumerable<Substitution> source) => source.Select(sub => sub.Copy()).ToList();

        /// <summary> The substitution in a row, or null for the header and the like. </summary>
        private Substitution SubstitutionAt(int row) => row >= 0 && row < subsView.Count ? subsView[row] : null;

        /// <summary>
        /// Fixed width with room for header text and button, so that the text is always shown in full.
        /// Measured with the font that is actually drawn, which is only final once the form is shown.
        /// </summary>
        private void FitSubstitutionColumns()
        {
            int HeaderWidth(DataGridViewColumn column) => SubsHeaderSideWidth + SubsHeaderTextMargin + 2
                + TextRenderer.MeasureText(column.HeaderText, column.HeaderCell.InheritedStyle.Font, Size.Empty, SubsHeaderTextFlags).Width;

            colSubEnabled.Width = colSubRegex.Width = Math.Max(HeaderWidth(colSubEnabled), HeaderWidth(colSubRegex));
            foreach (var column in new[] { colSubSearchFor, colSubReplaceWith, colSubScope })
                column.MinimumWidth = HeaderWidth(column);

            colSubEnabled.ToolTipText = colSubRegex.ToolTipText = I18n.Translate("internal/ConfigurationForm/subsfilterhint", "Click to filter: all / ticked only / unticked only");
            colSubScope.ToolTipText = I18n.Translate("internal/ConfigurationForm/subsscopefilterhint", "Click to choose which scopes are shown");
        }

        private void subsList_CellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
            var sub = SubstitutionAt(e.RowIndex);
            if (sub == null) return;
            switch (e.ColumnIndex)
            {
                case 0: e.Value = sub.Enabled; break;
                case 1: e.Value = sub.IsRegex; break;
                case 2: e.Value = sub.SearchFor; break;
                case 3: e.Value = sub.ReplaceWith; break;
                case 4: e.Value = DescribeScope(sub.Scope); break;
            }
        }

        private string DescribeScope(Scopes scope)
        {
            var names = new List<string>();
            if (scope.HasFlag(Scopes.CaptureGroup)) names.Add(I18n.Translate("internal/ConfigurationForm/subsregexgroup", "capture groups"));
            if (scope.HasFlag(Scopes.NumericExpression)) names.Add(I18n.Translate("internal/ConfigurationForm/subsnumexpr", "numeric expressions"));
            if (scope.HasFlag(Scopes.StringExpression)) names.Add(I18n.Translate("internal/ConfigurationForm/subsstrexpr", "string expressions"));
            if (scope.HasFlag(Scopes.TextToSpeech)) names.Add(I18n.Translate("internal/ConfigurationForm/substts", "text to speech"));
            return names.Count > 0 ? Capitalize(string.Join(", ", names)) : I18n.Translate("internal/ConfigurationForm/subsnone", "None (inactive)");
        }

        private void subsList_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (SubstitutionAt(e.RowIndex)?.Enabled == false) e.CellStyle.ForeColor = SystemColors.GrayText;
        }

        private void subsList_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == colSubEnabled.Index)
                ToggleSubstitutions(new[] { e.RowIndex });
            else if (e.ColumnIndex == colSubRegex.Index)
                ToggleSubstitutionRegex(SubstitutionAt(e.RowIndex));
        }

        private void ToggleSubstitutions(IEnumerable<int> rows)
        {
            var targets = rows.Select(SubstitutionAt).Where(sub => sub != null).ToList();
            if (targets.Count == 0) return;
            var enable = targets.Any(sub => !sub.Enabled); // mixed selection: enable all first
            targets.ForEach(sub => sub.Enabled = enable);
            btnSubSave.Enabled = true;
            dgvSubstitutions.Invalidate();
        }

        private void ToggleSubstitutionRegex(Substitution sub)
        {
            if (sub == null || !sub.IsRegex && !SubstitutionForm.CheckRegex(this, sub.SearchFor)) return;
            sub.IsRegex = !sub.IsRegex;
            btnSubSave.Enabled = true;
            dgvSubstitutions.Invalidate();
        }

        private void subsList_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == colSubEnabled.Index || e.ColumnIndex == colSubRegex.Index)
                subsList_CellClick(sender, e); // the second click of a fast double click only arrives here
            else if (e.RowIndex >= 0)
            {
                dgvSubstitutions.ClearSelection();
                dgvSubstitutions.Rows[e.RowIndex].Selected = true;
                EditSubstitution(subsView[e.RowIndex]);
            }
        }

        private void subsList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyData == Keys.Space)
            {
                ToggleSubstitutions(dgvSubstitutions.SelectedRows.Cast<DataGridViewRow>().Select(row => row.Index));
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete && btnSubRemove.Enabled)
                RemoveSubstitutions();
        }

        /// <summary> Opens the window for one substitution. Null adds a new one. </summary>
        private void EditSubstitution(Substitution sub)
        {
            using (var form = new SubstitutionForm())
            {
                form.SettingsFromSubstitution(sub);
                form.IsRegex = sub != null && sub.IsRegex;
                form.Text = sub == null
                    ? I18n.Translate("internal/UserInterface/addsubstitution", "Add new substitution")
                    : I18n.Translate("internal/UserInterface/editsubstitution", "Edit substitution '{0}'", sub.SearchFor);
                form.btnOk.Text = sub == null
                    ? I18n.Translate("internal/UserInterface/add", "Add")
                    : I18n.Translate("internal/UserInterface/savechanges", "Save changes");
                if (form.ShowDialog() != DialogResult.OK) return;

                if (sub == null) subs.Add(sub = new Substitution());
                form.SettingsToSubstitution(sub);
                sub.IsRegex = form.IsRegex;
            }
            subs.Sort();
            btnSubSave.Enabled = true;
            RefreshSubstitutionView(sub);
        }

        private void RemoveSubstitutions()
        {
            var selected = dgvSubstitutions.SelectedRows.Cast<DataGridViewRow>().Select(row => subsView[row.Index]).ToList();
            var question = selected.Count > 1
                ? I18n.Translate("internal/ConfigurationForm/areyousurepluralsub", "Are you sure you want to remove the selected substitutions?")
                : I18n.Translate("internal/ConfigurationForm/areyousuresingularsub", "Are you sure you want to remove the selected substitution?");
            if (MessageBox.Show(this, question, I18n.Translate("internal/ConfigurationForm/confirmremoval", "Confirm removal"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            subs.RemoveAll(selected.Contains);
            btnSubSave.Enabled = true;
            RefreshSubstitutionView();
        }

        private void subsSave_Click(object sender, EventArgs e)
        {
            // A copy, so that later edits still only apply when saved or accepted with OK.
            lock (plug.Config) plug.Config.Substitutions = CopySubstitutions(subs);
            plug.ui.SaveConfigurationNow();
            btnSubSave.Enabled = false;
        }

        /// <summary> Applies filter and sorting to the list and selects the given entry. </summary>
        private void RefreshSubstitutionView(Substitution selected = null)
        {
            if (selected != null && !MatchesSubstitutionFilter(selected))
            {
                // Never hide an entry that was just added or edited.
                subsFilterEnabled = subsFilterRegex = null;
                ClearSubstitutionScopeFilter();
            }

            var view = subs.Where(MatchesSubstitutionFilter);
            if (subsSortColumn != null)
            {
                Func<Substitution, string> key = sub => subsSortColumn == colSubSearchFor ? sub.SearchFor : sub.ReplaceWith;
                view = subsSortDescending
                    ? view.OrderByDescending(key, StringComparer.CurrentCultureIgnoreCase)
                    : view.OrderBy(key, StringComparer.CurrentCultureIgnoreCase);
            }
            subsView = view.ToList();
            dgvSubstitutions.ClearSelection();
            dgvSubstitutions.RowCount = subsView.Count;

            var index = subsView.IndexOf(selected);
            if (index >= 0)
            {
                dgvSubstitutions.CurrentCell = dgvSubstitutions.Rows[index].Cells[0];
                dgvSubstitutions.Rows[index].Selected = true;
            }
            dgvSubstitutions.Invalidate();
        }

        private bool MatchesSubstitutionFilter(Substitution sub)
            => (subsFilterEnabled == null || sub.Enabled == subsFilterEnabled)
                && (subsFilterRegex == null || sub.IsRegex == subsFilterRegex)
                && (!HasSubstitutionScopeFilter || (sub.Scope & subsFilterScopes) != 0 || (subsFilterNoScope && sub.Scope == 0));

        private bool HasSubstitutionScopeFilter => subsFilterScopes != 0 || subsFilterNoScope;

        private void ClearSubstitutionScopeFilter()
        {
            subsFilterScopes = 0;
            subsFilterNoScope = false;
        }

        /// <summary> all -> ticked only -> unticked only -> all </summary>
        private static bool? NextFilter(bool? filter) => filter == null ? true : filter == true ? false : (bool?)null;

        private bool IsSubstitutionHeaderActive(DataGridViewColumn column)
            => column == colSubEnabled ? subsFilterEnabled != null
                : column == colSubRegex ? subsFilterRegex != null
                : column == colSubScope ? HasSubstitutionScopeFilter
                : column == subsSortColumn;

        private bool IsOnSubstitutionClearButton(DataGridViewColumn column, int x)
            => IsSubstitutionHeaderActive(column) && x >= column.Width - SubsHeaderSideWidth;

        private void subsList_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var column = dgvSubstitutions.Columns[e.ColumnIndex];
            var clear = IsOnSubstitutionClearButton(column, e.X);
            if (column == colSubEnabled)
                subsFilterEnabled = clear ? null : NextFilter(subsFilterEnabled);
            else if (column == colSubRegex)
                subsFilterRegex = clear ? null : NextFilter(subsFilterRegex);
            else if (column == colSubScope && !clear)
            {
                ShowSubstitutionScopeMenu();
                return;
            }
            else if (column == colSubScope)
                ClearSubstitutionScopeFilter();
            else
            {
                subsSortDescending = !clear && column == subsSortColumn && !subsSortDescending;
                subsSortColumn = clear ? null : column;
            }
            RefreshSubstitutionView();
        }

        /// <summary> Shows entries with at least one of the ticked scopes; nothing ticked = no filter. </summary>
        private void ShowSubstitutionScopeMenu()
        {
            var menu = new ContextMenuStrip();
            foreach (Scopes scope in Enum.GetValues(typeof(Scopes)))
                AddItem(scope, (subsFilterScopes & scope) != 0, () => subsFilterScopes ^= scope);
            AddItem(0, subsFilterNoScope, () => subsFilterNoScope = !subsFilterNoScope);

            // Stay open, so that several scopes can be ticked.
            menu.Closing += (sender, e) => e.Cancel = e.CloseReason == ToolStripDropDownCloseReason.ItemClicked;
            menu.Closed += (sender, e) => BeginInvoke(new System.Action(menu.Dispose));
            var header = dgvSubstitutions.GetCellDisplayRectangle(colSubScope.Index, -1, true);
            menu.Show(dgvSubstitutions, header.Left, header.Bottom);

            void AddItem(Scopes scope, bool ticked, System.Action toggle)
            {
                var item = new ToolStripMenuItem(DescribeScope(scope)) { Checked = ticked, CheckOnClick = true };
                item.Click += (sender, e) =>
                {
                    toggle();
                    RefreshSubstitutionView();
                };
                menu.Items.Add(item);
            }
        }

        private void subsList_CellMouseMove(object sender, DataGridViewCellMouseEventArgs e)
        {
            var hot = e.RowIndex == -1 && e.ColumnIndex >= 0 && IsOnSubstitutionClearButton(dgvSubstitutions.Columns[e.ColumnIndex], e.X);
            SetSubstitutionHotClearButton(hot ? e.ColumnIndex : -1);
        }

        private void SetSubstitutionHotClearButton(int column)
        {
            if (subsHotClearColumn == column) return;
            var previous = subsHotClearColumn;
            subsHotClearColumn = column;
            if (previous >= 0) dgvSubstitutions.InvalidateCell(previous, -1);
            if (column >= 0) dgvSubstitutions.InvalidateCell(column, -1);
        }

        /// <summary>
        /// Header text on the left and, while filtered or sorted, a button with the filter / sort icon on the right.
        /// Under the mouse the button becomes a red x; clicking it removes the filter / sorting of its column.
        /// </summary>
        private void subsList_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex != -1 || e.ColumnIndex < 0) return;
            e.Handled = true;
            var column = dgvSubstitutions.Columns[e.ColumnIndex];
            var bounds = e.CellBounds;
            e.Paint(bounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);

            var text = TextRenderer.MeasureText(e.Graphics, column.HeaderText, e.CellStyle.Font, Size.Empty, SubsHeaderTextFlags);
            TextRenderer.DrawText(e.Graphics, column.HeaderText, e.CellStyle.Font,
                new Point(bounds.Left + SubsHeaderTextMargin, bounds.Top + (bounds.Height - text.Height) / 2), e.CellStyle.ForeColor, SubsHeaderTextFlags);
            if (!IsSubstitutionHeaderActive(column)) return;

            var button = new Rectangle(bounds.Right - SubsHeaderSideWidth + 1, bounds.Top + (bounds.Height - SubsHeaderButtonSize) / 2,
                SubsHeaderButtonSize, SubsHeaderButtonSize);
            if (subsHotClearColumn == e.ColumnIndex)
            {
                e.Graphics.DrawImage(subsClearIcon, button);
                return;
            }

            ButtonRenderer.DrawButton(e.Graphics, button, PushButtonState.Normal);
            const int margin = (SubsHeaderButtonSize - SubsHeaderIconSize) / 2;
            var icon = column == subsSortColumn ? SortArrow(button.Left + margin, button.Top + margin, subsSortDescending) : Funnel(button.Left + margin, button.Top + margin);
            var untickedOnly = column == colSubEnabled && subsFilterEnabled == false || column == colSubRegex && subsFilterRegex == false;
            if (!untickedOnly) e.Graphics.FillPolygon(SystemBrushes.Highlight, icon);
            e.Graphics.DrawPolygon(SystemPens.Highlight, icon);
        }

        private static Point[] Funnel(int x, int y) => new[]
        {
            new Point(x, y), new Point(x + 8, y), new Point(x + 5, y + 4),
            new Point(x + 5, y + 8), new Point(x + 3, y + 8), new Point(x + 3, y + 4)
        };

        private static Point[] SortArrow(int x, int y, bool descending) => descending
            ? new[] { new Point(x, y + 2), new Point(x + 8, y + 2), new Point(x + 4, y + 6) }
            : new[] { new Point(x, y + 6), new Point(x + 8, y + 6), new Point(x + 4, y + 2) };
    }
}
