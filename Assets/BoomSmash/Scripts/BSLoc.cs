using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace BoomSmash
{
    /// The game's words in the phone's language: English, German, French, Spanish, Portuguese (Brazil), Italian, Russian,
    /// Turkish, Indonesian, Japanese, Korean and Chinese (Simplified).
    ///
    /// THE SWITCH is <see cref="Enabled"/>. Off (false, as shipped): nothing here runs, every word is the English one and the
    /// labels are the plain Text they always were. On (true): the phone's language, or English for any other language.
    ///
    /// The English words are the keys: Resources/Localization/xx.txt holds one line a text, "English<TAB>translation", with
    /// "\n" for a line break. A key with {0}, {1}… stands for a text built from parts ("Level {0}"); the parts are put back in
    /// the translation's own places, and a part that is itself a known text ("the World") is translated too.
    /// Only in the editor or a development build, BoomSmash > Language picks a language to try even while the switch is off.
    public static class BSLoc
    {
        /// THE SWITCH. false: English only, the game exactly as before. true: the phone's language.
        public static readonly bool Enabled = false;

        public static readonly string[] Languages = { "en", "de", "fr", "es", "pt", "it", "ru", "tr", "id", "ja", "ko", "zh" };

        public const string TestKey = "bs_lang_test";

        static bool _ready;
        static string _lang = "en";
        static readonly Dictionary<string, string> Exact = new Dictionary<string, string>(StringComparer.Ordinal);
        static readonly List<Pattern> Patterns = new List<Pattern>();
        static readonly Dictionary<string, string> Built = new Dictionary<string, string>(StringComparer.Ordinal);
        static CultureInfo _culture = CultureInfo.InvariantCulture;

        class Pattern
        {
            public Regex Rx;
            public string To;
            public int Literal;
        }

        /// The language in use: "en" while the switch is off.
        public static string Lang { get { Ready(); return _lang; } }

        /// A language other than English is in use: only then is anything translated.
        public static bool Active { get { Ready(); return _lang != "en"; } }

        /// Dates are written the way the language in use writes them (the invariant, English way while off).
        public static CultureInfo Culture { get { Ready(); return _culture; } }

        /// "November 2026", or the language's own way of writing a month.
        public static string MonthYear(DateTime d) => Active ? d.ToString("Y", Culture) : d.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

        /// "November 3", or the language's own way of writing a day of the month.
        public static string MonthDay(DateTime d) => Active ? d.ToString("M", Culture) : d.ToString("MMMM d", CultureInfo.InvariantCulture);

        static void Ready()
        {
            if (_ready) return;
            _ready = true;
            string lang = Enabled ? FromPhone(Application.systemLanguage) : "en";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            string test = PlayerPrefs.GetString(TestKey, "");
            if (Array.IndexOf(Languages, test) >= 0) lang = test;
#endif
            if (lang == "en") return;
            if (!Load(lang)) return;
            _lang = lang;
            try { _culture = CultureInfo.GetCultureInfo(CultureName(lang)); }
            catch (Exception) { _culture = CultureInfo.InvariantCulture; }
        }

        public static string FromPhone(SystemLanguage l)
        {
            switch (l)
            {
                case SystemLanguage.German: return "de";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Portuguese: return "pt";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Indonesian: return "id";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Korean: return "ko";
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified: return "zh";
                default: return "en"; // Chinese (Traditional), Arabic and the rest: English for now
            }
        }

        static string CultureName(string lang) => lang switch
        {
            "pt" => "pt-BR",
            "zh" => "zh-CN",
            _ => lang,
        };

        static bool Load(string lang)
        {
            var file = Resources.Load<TextAsset>("Localization/" + lang);
            if (file == null) { Debug.LogWarning("Localization: no file for " + lang); return false; }
            foreach (var raw in file.text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                int tab = line.IndexOf('\t');
                if (tab <= 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                string key = Unescape(line.Substring(0, tab)), to = Unescape(line.Substring(tab + 1));
                if (to.Length == 0) continue;
                Exact[key] = to;
                if (key.Contains("{0}")) Patterns.Add(Compile(key, to));
            }
            Resources.UnloadAsset(file);
            // The most particular first: "Level {0}/{1} done!" before "Level {0}".
            Patterns.Sort((a, b) => b.Literal.CompareTo(a.Literal));
            return Exact.Count > 0;
        }

        static string Unescape(string s) => s.IndexOf('\\') < 0 ? s : s.Replace("\\n", "\n").Replace("\\t", "\t");

        static readonly Regex Slot = new Regex(@"\\\{(\d)\}", RegexOptions.CultureInvariant);

        static Pattern Compile(string key, string to)
        {
            string rx = Slot.Replace(Regex.Escape(key), m => "(?<p" + m.Groups[1].Value + ">.+?)");
            int literal = Regex.Replace(key, @"\{\d\}", "").Length;
            return new Pattern { Rx = new Regex("^" + rx + "$", RegexOptions.Singleline | RegexOptions.CultureInvariant), To = to, Literal = literal };
        }

        /// The text in the language in use; the English text itself while the switch is off or for a text not known.
        public static string T(string english) => T(english, 0);

        static string T(string s, int depth)
        {
            if (string.IsNullOrEmpty(s) || !Active) return s;
            if (Exact.TryGetValue(s, out var t)) return t;
            if (!HasLetters(s)) return s;
            if (depth == 0 && Built.TryGetValue(s, out t)) return t;
            t = s;
            foreach (var p in Patterns)
            {
                var m = p.Rx.Match(s);
                if (!m.Success) continue;
                var sb = new StringBuilder(p.To);
                for (int i = 0; i < 10; i++)
                {
                    var g = m.Groups["p" + i];
                    if (!g.Success) continue;
                    sb.Replace("{" + i + "}", depth < 2 ? T(g.Value, depth + 1) : g.Value);
                }
                t = sb.ToString();
                break;
            }
            if (depth == 0)
            {
                if (Built.Count > 600) Built.Clear(); // timers make a new text each second
                Built[s] = t;
            }
            return t;
        }

        static bool HasLetters(string s)
        {
            int n = 0;
            foreach (char c in s) if (char.IsLetter(c) && ++n >= 2) return true;
            return false;
        }
    }
}
