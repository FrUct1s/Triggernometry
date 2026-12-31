using Triggernometry.Localization;

namespace Triggernometry.Core
{
    // Keeps the selected language after a restart. The official version always starts in Chinese.
    public partial class RealPlugin
    {
        /// <summary> Restores the saved language. Chinese if there is none or it is gone, as in the official version. </summary>
        private void RestoreLanguage()
        {
            var saved = Config.Language;
            ChangeLanguage(!string.IsNullOrEmpty(saved) && I18n.RegisteredLanguages.ContainsKey(saved) ? saved : "简体中文 (zh-CN)");
        }

        /// <summary> Also stores English, which the official code saves as null, the same as "never chosen". </summary>
        private void RememberLanguage() => Config.Language = I18n.CurrentLanguage.LanguageName;
    }
}
