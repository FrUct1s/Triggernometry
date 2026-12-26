using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Triggernometry.Core;
using Triggernometry.Localization;
using Triggernometry.UI.CustomControls;

namespace Triggernometry.UI.Forms
{
    // The substitution list in the settings: columns for on/off and regex, save button, sorting and filtering.
    // The official list and its handlers stay in ConfigurationForm2.cs; this replaces them when the window opens.
    public partial class ConfigurationForm2
    {
        private DataGridViewCheckBoxColumn colSubEnabled;
        private DataGridViewCheckBoxColumn colSubRegex;
        private ToolStripButton btnSubSave;
        // What the list shows: subs, filtered and sorted. The order in subs (= order of execution) is not affected.
        private List<Configuration.Substitution> subsView = new List<Configuration.Substitution>();
        private DataGridViewColumn subsSortColumn = null;
        private bool subsSortDescending = false;
        private bool? subsFilterEnabled = null;
        private bool? subsFilterRegex = null;
        private Configuration.Substitution.SubstitutionScopeEnum subsFilterScopes = 0;
        private bool subsFilterNoScope = false;
        private int subsHotClearColumn = -1;
        private Image subsClearIcon;
        private const int SubsHeaderIconSize = 9;
        private const int SubsHeaderButtonSize = 16;
        // Button including the space around it.
        private const int SubsHeaderSideWidth = 20;
        private const int SubsHeaderTextMargin = 4;
        private static readonly TextFormatFlags SubsHeaderTextFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoClipping;

        /// <summary> Called right after InitializeComponent, so that translation and font also reach the new controls. </summary>
        private void ExtendSubstitutionList()
        {
            colSubEnabled = new DataGridViewCheckBoxColumn { Name = "colSubEnabled", HeaderText = "On", MinimumWidth = 6, Width = 45, ReadOnly = true, Resizable = DataGridViewTriState.False };
            colSubRegex = new DataGridViewCheckBoxColumn { Name = "colSubRegex", HeaderText = "Regex", MinimumWidth = 6, Width = 55, ReadOnly = true, Resizable = DataGridViewTriState.False };

            // The official handlers expect the official columns.
            dgvSubstitutions.CellValueNeeded -= dgvSubstitutions_CellValueNeeded;
            dgvSubstitutions.CellDoubleClick -= dgvSubstitutions_CellDoubleClick;
            dgvSubstitutions.KeyDown -= dgvSubstitutions_KeyDown;
            btnSubAdd.Click -= btnSubAdd_Click;
            btnSubEdit.Click -= btnSubEdit_Click;
            btnSubRemove.Click -= btnSubRemove_Click;

            dgvSubstitutions.Columns.Insert(0, colSubEnabled);
            dgvSubstitutions.Columns.Insert(1, colSubRegex);
            foreach (DataGridViewColumn column in new[] { colSubSearchFor, colSubReplaceWith, colSubScope })
            {
                column.SortMode = DataGridViewColumnSortMode.Programmatic;
            }

            dgvSubstitutions.CellValueNeeded += subsList_CellValueNeeded;
            dgvSubstitutions.CellClick += subsList_CellClick;
            dgvSubstitutions.CellDoubleClick += subsList_CellDoubleClick;
            dgvSubstitutions.CellFormatting += subsList_CellFormatting;
            dgvSubstitutions.CellMouseLeave += subsList_CellMouseLeave;
            dgvSubstitutions.CellMouseMove += subsList_CellMouseMove;
            dgvSubstitutions.CellPainting += subsList_CellPainting;
            dgvSubstitutions.ColumnHeaderMouseClick += subsList_ColumnHeaderMouseClick;
            dgvSubstitutions.KeyDown += subsList_KeyDown;
            btnSubAdd.Click += subsAdd_Click;
            btnSubEdit.Click += subsEdit_Click;
            btnSubRemove.Click += subsRemove_Click;

            // Same icons as in the main window.
            ComponentResourceManager mainResources = new ComponentResourceManager(typeof(UserInterface));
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
            subsClearIcon = (Image)mainResources.GetObject("btnRemoveTrigger.Image");

            dgvSubstitutions.FontChanged += (sender, e) => FitSubstitutionColumns();
            Shown += (sender, e) => FitSubstitutionColumns();
        }

        /// <summary> Called after the official code filled the list, which does not copy the fork's own fields. </summary>
        private void LoadExtendedSubstitutions(Configuration cfg)
        {
            subs = CopySubstitutions(cfg.Substitutions);
            subs.Sort();
            FitSubstitutionColumns();
            RefreshSubstitutionView();
        }

        private void subsList_CellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
            if (e.RowIndex >= subsView.Count)
            {
                return;
            }
            Configuration.Substitution sub = subsView[e.RowIndex];
            switch (e.ColumnIndex)
            {
                case 0:
                    e.Value = sub.Enabled;
                    break;
                case 1:
                    e.Value = sub.IsRegex;
                    break;
                case 2:
                    e.Value = sub.SearchFor;
                    break;
                case 3:
                    e.Value = sub.ReplaceWith;
                    break;
                case 4:
                    e.Value = DescribeScope(sub);
                    break;
            }
        }

        /// <summary>
        /// Fixed width with room for header text and button, so that the text is always shown in full.
        /// Measured with the font that is actually drawn, which is only final once the form is shown.
        /// </summary>
        private void FitSubstitutionColumns()
        {
            int HeaderWidth(DataGridViewColumn column) => SubsHeaderSideWidth + SubsHeaderTextMargin + 2
                + TextRenderer.MeasureText(column.HeaderText, column.HeaderCell.InheritedStyle.Font, Size.Empty, SubsHeaderTextFlags).Width;

            DataGridViewColumn[] checkBoxColumns = { colSubEnabled, colSubRegex };
            int width = checkBoxColumns.Max(HeaderWidth);
            foreach (DataGridViewColumn column in checkBoxColumns)
            {
                column.ToolTipText = I18n.Translate("internal/ConfigurationForm/subsfilterhint", "Click to filter: all / ticked only / unticked only");
                column.Width = width;
            }
            foreach (DataGridViewColumn column in new[] { colSubSearchFor, colSubReplaceWith, colSubScope })
            {
                column.MinimumWidth = HeaderWidth(column);
            }
            colSubScope.ToolTipText = I18n.Translate("internal/ConfigurationForm/subsscopefilterhint", "Click to choose which scopes are shown");
        }

        private void ToggleSubstitutions(IEnumerable<int> rowIndexes)
        {
            List<Configuration.Substitution> targets = rowIndexes.Where(i => i >= 0 && i < subsView.Count).Select(i => subsView[i]).ToList();
            if (targets.Count == 0)
            {
                return;
            }
            // Mixed selection: enable all first.
            bool enable = targets.Any(sub => !sub.Enabled);
            foreach (Configuration.Substitution sub in targets)
            {
                sub.Enabled = enable;
            }
            btnSubSave.Enabled = true;
            dgvSubstitutions.Invalidate();
        }

        private void subsList_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == colSubEnabled.Index)
            {
                ToggleSubstitutions(new[] { e.RowIndex });
            }
            else if (e.ColumnIndex == colSubRegex.Index && e.RowIndex >= 0 && e.RowIndex < subsView.Count)
            {
                ToggleSubstitutionRegex(subsView[e.RowIndex]);
            }
        }

        private void ToggleSubstitutionRegex(Configuration.Substitution sub)
        {
            if (!sub.IsRegex)
            {
                try
                {
                    new Regex(sub.SearchFor);
                }
                catch (ArgumentException ex)
                {
                    MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            sub.IsRegex = !sub.IsRegex;
            btnSubSave.Enabled = true;
            dgvSubstitutions.Invalidate();
        }

        private void subsList_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < subsView.Count && !subsView[e.RowIndex].Enabled)
            {
                e.CellStyle.ForeColor = SystemColors.GrayText;
            }
        }

        private string DescribeScope(Configuration.Substitution sub)
        {
            List<string> items = new List<string>();
            if ((sub.Scope & Configuration.Substitution.SubstitutionScopeEnum.CaptureGroup) == Configuration.Substitution.SubstitutionScopeEnum.CaptureGroup)
            {
                items.Add(I18n.Translate("internal/ConfigurationForm/subsregexgroup", "capture groups"));
            }
            if ((sub.Scope & Configuration.Substitution.SubstitutionScopeEnum.NumericExpression) == Configuration.Substitution.SubstitutionScopeEnum.NumericExpression)
            {
                items.Add(I18n.Translate("internal/ConfigurationForm/subsnumexpr", "numeric expressions"));
            }
            if ((sub.Scope & Configuration.Substitution.SubstitutionScopeEnum.StringExpression) == Configuration.Substitution.SubstitutionScopeEnum.StringExpression)
            {
                items.Add(I18n.Translate("internal/ConfigurationForm/subsstrexpr", "string expressions"));
            }
            if ((sub.Scope & Configuration.Substitution.SubstitutionScopeEnum.TextToSpeech) == Configuration.Substitution.SubstitutionScopeEnum.TextToSpeech)
            {
                items.Add(I18n.Translate("internal/ConfigurationForm/substts", "text to speech"));
            }
            if (items.Count > 0)
            {
                return Capitalize(string.Join(", ", items));
            }
            else
            {
                return I18n.Translate("internal/ConfigurationForm/subsnone", "None (inactive)");
            }
        }

        private static List<Configuration.Substitution> CopySubstitutions(IEnumerable<Configuration.Substitution> source)
        {
            return source.Select(sub => new Configuration.Substitution
            {
                SearchFor = sub.SearchFor,
                ReplaceWith = sub.ReplaceWith,
                Scope = sub.Scope,
                IsRegex = sub.IsRegex,
                Enabled = sub.Enabled
            }).ToList();
        }

        /// <summary> Applies filter and sorting to the list and selects the given entry. </summary>
        private void RefreshSubstitutionView(Configuration.Substitution selected = null)
        {
            if (selected != null && !MatchesSubstitutionFilter(selected))
            {
                // Never hide an entry that was just added or edited.
                subsFilterEnabled = null;
                subsFilterRegex = null;
                ClearSubstitutionScopeFilter();
            }
            IEnumerable<Configuration.Substitution> view = subs.Where(MatchesSubstitutionFilter);
            if (subsSortColumn != null)
            {
                Func<Configuration.Substitution, string> key = sub =>
                    subsSortColumn == colSubSearchFor ? sub.SearchFor : sub.ReplaceWith;
                view = subsSortDescending
                    ? view.OrderByDescending(key, StringComparer.CurrentCultureIgnoreCase)
                    : view.OrderBy(key, StringComparer.CurrentCultureIgnoreCase);
            }
            subsView = view.ToList();
            dgvSubstitutions.ClearSelection();
            dgvSubstitutions.RowCount = subsView.Count;
            int index = selected == null ? -1 : subsView.IndexOf(selected);
            if (index >= 0)
            {
                dgvSubstitutions.CurrentCell = dgvSubstitutions.Rows[index].Cells[0];
                dgvSubstitutions.Rows[index].Selected = true;
            }
            dgvSubstitutions.Invalidate();
        }

        private bool MatchesSubstitutionFilter(Configuration.Substitution sub)
        {
            return (subsFilterEnabled == null || sub.Enabled == subsFilterEnabled)
                && (subsFilterRegex == null || sub.IsRegex == subsFilterRegex)
                && (!HasSubstitutionScopeFilter || (sub.Scope & subsFilterScopes) != 0 || (subsFilterNoScope && sub.Scope == 0));
        }

        private bool HasSubstitutionScopeFilter => subsFilterScopes != 0 || subsFilterNoScope;

        private void ClearSubstitutionScopeFilter()
        {
            subsFilterScopes = 0;
            subsFilterNoScope = false;
        }

        private bool IsSubstitutionHeaderActive(DataGridViewColumn column)
        {
            return column == colSubEnabled ? subsFilterEnabled != null
                : column == colSubRegex ? subsFilterRegex != null
                : column == colSubScope ? HasSubstitutionScopeFilter
                : column == subsSortColumn;
        }

        /// <summary> all -> ticked only -> unticked only -> all </summary>
        private static bool? NextFilter(bool? filter)
        {
            return filter == null ? true : filter == true ? false : (bool?)null;
        }

        private void subsList_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            DataGridViewColumn column = dgvSubstitutions.Columns[e.ColumnIndex];
            bool clear = IsOnSubstitutionClearButton(column, e.X);
            if (column == colSubEnabled)
            {
                subsFilterEnabled = clear ? null : NextFilter(subsFilterEnabled);
            }
            else if (column == colSubRegex)
            {
                subsFilterRegex = clear ? null : NextFilter(subsFilterRegex);
            }
            else if (column == colSubScope)
            {
                if (!clear)
                {
                    ShowSubstitutionScopeMenu();
                    return;
                }
                ClearSubstitutionScopeFilter();
            }
            else if (clear)
            {
                subsSortColumn = null;
            }
            else
            {
                subsSortDescending = column == subsSortColumn && !subsSortDescending;
                subsSortColumn = column;
            }
            RefreshSubstitutionView();
        }

        /// <summary> Shows entries with at least one of the ticked scopes; nothing ticked = no filter. </summary>
        private void ShowSubstitutionScopeMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            foreach (Configuration.Substitution.SubstitutionScopeEnum scope in Enum.GetValues(typeof(Configuration.Substitution.SubstitutionScopeEnum)))
            {
                AddSubstitutionScopeItem(menu, scope, (subsFilterScopes & scope) != 0, () => subsFilterScopes ^= scope);
            }
            AddSubstitutionScopeItem(menu, 0, subsFilterNoScope, () => subsFilterNoScope = !subsFilterNoScope);
            // Stay open, so that several scopes can be ticked.
            menu.Closing += (sender, e) => e.Cancel = e.CloseReason == ToolStripDropDownCloseReason.ItemClicked;
            menu.Closed += (sender, e) => BeginInvoke(new System.Action(menu.Dispose));
            Rectangle header = dgvSubstitutions.GetCellDisplayRectangle(colSubScope.Index, -1, true);
            menu.Show(dgvSubstitutions, header.Left, header.Bottom);
        }

        private void AddSubstitutionScopeItem(ContextMenuStrip menu, Configuration.Substitution.SubstitutionScopeEnum scope, bool ticked, System.Action toggle)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(DescribeScope(new Configuration.Substitution { Scope = scope }))
            {
                Checked = ticked,
                CheckOnClick = true
            };
            item.Click += (sender, e) =>
            {
                toggle();
                RefreshSubstitutionView();
            };
            menu.Items.Add(item);
        }

        private bool IsOnSubstitutionClearButton(DataGridViewColumn column, int x)
        {
            return IsSubstitutionHeaderActive(column) && x >= column.Width - SubsHeaderSideWidth;
        }

        private void SetSubstitutionHotClearButton(int columnIndex)
        {
            if (subsHotClearColumn == columnIndex)
            {
                return;
            }
            int previous = subsHotClearColumn;
            subsHotClearColumn = columnIndex;
            foreach (int index in new[] { previous, columnIndex })
            {
                if (index >= 0)
                {
                    dgvSubstitutions.InvalidateCell(index, -1);
                }
            }
        }

        private void subsList_CellMouseMove(object sender, DataGridViewCellMouseEventArgs e)
        {
            bool hot = e.RowIndex == -1 && e.ColumnIndex >= 0 && IsOnSubstitutionClearButton(dgvSubstitutions.Columns[e.ColumnIndex], e.X);
            SetSubstitutionHotClearButton(hot ? e.ColumnIndex : -1);
        }

        private void subsList_CellMouseLeave(object sender, DataGridViewCellEventArgs e)
        {
            SetSubstitutionHotClearButton(-1);
        }

        /// <summary>
        /// Header text on the left and, while filtered or sorted, a button with the filter / sort icon on the right.
        /// Under the mouse the button becomes a red x; clicking it removes the filter / sorting of its column.
        /// </summary>
        private void subsList_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex != -1 || e.ColumnIndex < 0)
            {
                return;
            }
            DataGridViewColumn column = dgvSubstitutions.Columns[e.ColumnIndex];
            bool active = IsSubstitutionHeaderActive(column);
            Rectangle bounds = e.CellBounds;
            e.Paint(bounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);

            Size text = TextRenderer.MeasureText(e.Graphics, column.HeaderText, e.CellStyle.Font, Size.Empty, SubsHeaderTextFlags);
            TextRenderer.DrawText(e.Graphics, column.HeaderText, e.CellStyle.Font,
                new Point(bounds.Left + SubsHeaderTextMargin, bounds.Top + (bounds.Height - text.Height) / 2), e.CellStyle.ForeColor, SubsHeaderTextFlags);
            if (active)
            {
                Rectangle button = new Rectangle(
                    bounds.Right - SubsHeaderSideWidth + 1,
                    bounds.Top + (bounds.Height - SubsHeaderButtonSize) / 2,
                    SubsHeaderButtonSize, SubsHeaderButtonSize);
                if (subsHotClearColumn == e.ColumnIndex)
                {
                    e.Graphics.DrawImage(subsClearIcon, button);
                }
                else
                {
                    ButtonRenderer.DrawButton(e.Graphics, button, System.Windows.Forms.VisualStyles.PushButtonState.Normal);
                    int iconLeft = button.Left + (SubsHeaderButtonSize - SubsHeaderIconSize) / 2;
                    int iconTop = button.Top + (SubsHeaderButtonSize - SubsHeaderIconSize) / 2;
                    bool untickedOnly = column == colSubEnabled && subsFilterEnabled == false || column == colSubRegex && subsFilterRegex == false;
                    Point[] icon = column == subsSortColumn ? SortArrow(iconLeft, iconTop, subsSortDescending) : Funnel(iconLeft, iconTop);
                    if (!untickedOnly)
                    {
                        e.Graphics.FillPolygon(SystemBrushes.Highlight, icon);
                    }
                    e.Graphics.DrawPolygon(SystemPens.Highlight, icon);
                }
            }
            e.Handled = true;
        }

        private static Point[] Funnel(int x, int y)
        {
            return new[]
            {
                new Point(x, y), new Point(x + 8, y), new Point(x + 5, y + 4),
                new Point(x + 5, y + 8), new Point(x + 3, y + 8), new Point(x + 3, y + 4)
            };
        }

        private static Point[] SortArrow(int x, int y, bool descending)
        {
            return descending
                ? new[] { new Point(x, y + 2), new Point(x + 8, y + 2), new Point(x + 4, y + 6) }
                : new[] { new Point(x, y + 6), new Point(x + 8, y + 6), new Point(x + 4, y + 2) };
        }

        private void subsSave_Click(object sender, EventArgs e)
        {
            lock (plug.Config)
            {
                // A copy, so that later edits still only apply when saved or accepted with OK.
                plug.Config.Substitutions = CopySubstitutions(subs);
            }
            // Same as the save button of the main window, including its warning after a failed load.
            plug.ui.SaveConfigurationNow();
            btnSubSave.Enabled = false;
        }

        private void subsAdd_Click(object sender, EventArgs e)
        {
            using (Forms.SubstitutionForm sf = new Forms.SubstitutionForm())
            {
                sf.SettingsFromSubstitution(null);
                sf.Text = I18n.Translate("internal/UserInterface/addsubstitution", "Add new substitution");
                sf.btnOk.Text = I18n.Translate("internal/UserInterface/add", "Add");
                if (sf.ShowDialog() == DialogResult.OK)
                {
                    Configuration.Substitution sub = new Configuration.Substitution();
                    sf.SettingsToSubstitution(sub);
                    sub.IsRegex = sf.IsRegex;
                    subs.Add(sub);
                    subs.Sort();
                    btnSubSave.Enabled = true;
                    RefreshSubstitutionView(sub);
                }
            }
        }

        private void subsEdit_Click(object sender, EventArgs e)
        {
            using (Forms.SubstitutionForm sf = new Forms.SubstitutionForm())
            {
                DataGridViewRow r = dgvSubstitutions.SelectedRows[0];
                Configuration.Substitution sub = subsView[r.Index];
                sf.SettingsFromSubstitution(sub);
                sf.IsRegex = sub.IsRegex;
                sf.Text = I18n.Translate("internal/UserInterface/editsubstitution", "Edit substitution '{0}'", sub.SearchFor);
                sf.btnOk.Text = I18n.Translate("internal/UserInterface/savechanges", "Save changes");
                if (sf.ShowDialog() == DialogResult.OK)
                {
                    sf.SettingsToSubstitution(sub);
                    sub.IsRegex = sf.IsRegex;
                    subs.Sort();
                    btnSubSave.Enabled = true;
                    RefreshSubstitutionView(sub);
                }
            }
        }

        private void subsRemove_Click(object sender, EventArgs e)
        {
            string temp;
            if (dgvSubstitutions.SelectedRows.Count > 1)
            {
                temp = I18n.Translate("internal/ConfigurationForm/areyousurepluralsub", "Are you sure you want to remove the selected substitutions?");
            }
            else
            {
                temp = I18n.Translate("internal/ConfigurationForm/areyousuresingularsub", "Are you sure you want to remove the selected substitution?");
            }
            switch (MessageBox.Show(this, temp, I18n.Translate("internal/ConfigurationForm/confirmremoval", "Confirm removal"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning))
            {
                case DialogResult.Yes:
                    List<Configuration.Substitution> toRem = new List<Configuration.Substitution>();
                    foreach (DataGridViewRow r in dgvSubstitutions.SelectedRows)
                    {
                        toRem.Add(subsView[r.Index]);
                    }
                    foreach (Configuration.Substitution sub in toRem)
                    {
                        subs.Remove(sub);
                    }
                    btnSubSave.Enabled = true;
                    RefreshSubstitutionView();
                    break;
            }
        }

        private void subsList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyData == Keys.Space)
            {
                ToggleSubstitutions(dgvSubstitutions.SelectedRows.Cast<DataGridViewRow>().Select(r => r.Index));
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Delete)
            {
                if (btnSubRemove.Enabled == true)
                {
                    subsRemove_Click(this, null);
                }
            }
        }

        private void subsList_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == colSubEnabled.Index || e.ColumnIndex == colSubRegex.Index)
            {
                // The second click of a fast double click only arrives here.
                subsList_CellClick(sender, e);
                return;
            }
            if (e.RowIndex < 0) return;
            dgvSubstitutions.ClearSelection();
            dgvSubstitutions.Rows[e.RowIndex].Selected = true;
            subsEdit_Click(sender, null);
        }
    }
}
