using System;
using Triggernometry.Localization;
using Triggernometry.UI.Forms;

namespace Triggernometry.Core
{
    // Updates come from this fork and are only installed after asking.
    // The official version installs its own updates without asking, which would silently replace this fork.
    public partial class RealPlugin
    {
        private const string ForkUpdateUrl = "https://github.com/FrUct1s/Triggernometry/releases/latest/download/UpdateManifest.xml";

        /// <summary> Called after the official code has set its own update address, which it does at every start. </summary>
        private void UseForkUpdates()
        {
            Config.UpdateExternalChannelUrl = ForkUpdateUrl;
        }

        /// <summary> Shows a question instead of installing right away. Always returns true: the official code must not go on. </summary>
        private bool AskBeforeUpdate(UpdateManifest um, string manifestUrl, Version localVersion)
        {
            string msg = manifestUrl == ForkUpdateUrl
                ? I18n.Translate("internal/Plugin/forkupdate",
                    "Triggernometry (FrUct1s' fork): version {1} is available, you have {0}. Install it now?", localVersion, um.Version)
                : I18n.Translate("internal/Plugin/forkreplace",
                    "Another Triggernometry version ({1}) is offered from {2}. It would replace FrUct1s' fork ({0}). Install it anyway?", localVersion, um.Version, manifestUrl);
            new TraySlider(2, msg, I18n.Translate("internal/Plugin/triggernometryupdate", "Triggernometry Update"), TraySliderLevel.Info, 600000)
            {
                OnClick1 = () => UpdatePluginExternal(um, localVersion),
            }.Show();
            return true;
        }
    }
}
