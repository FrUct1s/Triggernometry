using System;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Triggernometry.UI.Forms
{
    // The window for one substitution: a check box that turns "Search for" into a regular expression.
    public partial class SubstitutionForm
    {
        private CheckBox chkIsRegex;

        internal bool IsRegex
        {
            get => chkIsRegex.Checked;
            set => chkIsRegex.Checked = value;
        }

        /// <summary> Called right after InitializeComponent, so that translation and font also reach the check box. </summary>
        private void AddRegexOption()
        {
            chkIsRegex = new CheckBox
            {
                Name = "chkIsRegex",
                Text = "Search for is a regular expression",
                AutoSize = true,
                TabIndex = 6,
                UseVisualStyleBackColor = true
            };
            tableSubstitution.SuspendLayout();
            tableSubstitution.RowCount++;
            tableSubstitution.RowStyles.Add(new RowStyle());
            tableSubstitution.Controls.Add(chkIsRegex, 1, tableSubstitution.RowCount - 1);
            tableSubstitution.ResumeLayout(true);
            FormClosing += CheckRegexOnClosing;
        }

        private void CheckRegexOnClosing(object sender, FormClosingEventArgs e)
        {
            if (DialogResult != DialogResult.OK || !chkIsRegex.Checked)
            {
                return;
            }
            try
            {
                new Regex(txtSearchFor.Text);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.Cancel = true;
            }
        }
    }
}
