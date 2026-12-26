using System;

namespace Triggernometry.UI.CustomControls
{
    public partial class UserInterface
    {
        /// <summary> Same as the save button of the main window, including its warning after a failed load. </summary>
        internal void SaveConfigurationNow()
        {
            saveConfigurationManuallyToolStripMenuItem_Click(this, EventArgs.Empty);
        }
    }
}
