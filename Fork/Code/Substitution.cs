using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace Triggernometry.Core
{
    public partial class Configuration
    {
        // Substitutions that can be switched off and that can search with a regular expression.
        public partial class Substitution
        {
            /// <summary> Disabled substitutions stay in the list but are skipped. Only written to the config when false. </summary>
            [XmlAttribute]
            [DefaultValue(true)]
            public bool Enabled { get; set; } = true;

            /// <summary> Treat SearchFor as a regular expression. Only written to the config when true. </summary>
            [XmlAttribute]
            [DefaultValue(false)]
            public bool IsRegex { get; set; }

            private static readonly ConcurrentDictionary<string, Regex> _regexCache = new ConcurrentDictionary<string, Regex>();

            /// <summary> Called by Replace for everything the official code doesn't know: disabled and regex entries. </summary>
            private string ReplaceExtended(string input)
            {
                if (!Enabled)
                {
                    return input;
                }
                try
                {
                    Regex rx = _regexCache.GetOrAdd(SearchFor,
                        pattern => new Regex(pattern, RegexOptions.Compiled, TimeSpan.FromMilliseconds(200)));
                    return rx.Replace(input, ReplaceWith ?? "");
                }
                catch (Exception ex) when (ex is ArgumentException || ex is RegexMatchTimeoutException)
                {
                    // Invalid or runaway pattern: keep the original text.
                    return input;
                }
            }
        }
    }
}
