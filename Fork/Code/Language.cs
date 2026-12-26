using Triggernometry.Localization;

namespace Triggernometry.Core
{
    // Keeps the selected language after a restart. The official version always starts in Chinese.
    public partial class RealPlugin
    {
        /// <summary> Used until the user picks another language, as in the official version. </summary>
        private const string DefaultStartupLanguage = "简体中文 (zh-CN)";

        /// <summary> Restores the saved language, if it is still available. </summary>
        private void RestoreLanguage()
        {
            string saved = Config.Language;
            bool available = !string.IsNullOrEmpty(saved) && I18n.RegisteredLanguages.ContainsKey(saved);
            ChangeLanguage(available ? saved : DefaultStartupLanguage);
        }

        /// <summary> Also stores English, which the official code saves as null, the same as "never chosen". </summary>
        private void RememberLanguage()
        {
            Config.Language = I18n.CurrentLanguage.LanguageName;
        }
    }
}
