// CallerIDClient/GlobalSemanticMap.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using System.Text.RegularExpressions;

namespace CallerIDClient
{
    public sealed class GlobalSemanticMap
    {
        private readonly Dictionary<string, DayOfWeek> _weekdayByToken = new Dictionary<string, DayOfWeek>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _relativeDaysByPhrase = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> _relativeNextWeek = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _daypartByPhrase = new Dictionary<string, string>(StringComparer.Ordinal); // morning|noon|afternoon|evening
        private readonly HashSet<string> _hourAliases = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _normalize = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> _stopWords = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _profanity = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _negatives = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _preHourTokens = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _postHourTokens = new HashSet<string>(StringComparer.Ordinal);

        public static GlobalSemanticMap Current { get; private set; }

        public static void LoadFromFile(string xmlPath)
        {
            var doc = XDocument.Load(xmlPath);
            var m = new GlobalSemanticMap();

            // Weekdays
            foreach (var d in doc.Root.Element("Weekdays").Elements("Day"))
            {
                var name = NormalizeKey(d.Attribute("name")?.Value);
                if (string.IsNullOrWhiteSpace(name)) continue;
                if (!int.TryParse(d.Attribute("index")?.Value, out var idx)) continue;

                // XML uses Monday=1..Sunday=7; DayOfWeek uses Sunday=0..Saturday=6
                DayOfWeek dow = DayOfWeek.Monday;
                switch (idx)
                {
                    case 1: dow = DayOfWeek.Monday; break;
                    case 2: dow = DayOfWeek.Tuesday; break;
                    case 3: dow = DayOfWeek.Wednesday; break;
                    case 4: dow = DayOfWeek.Thursday; break;
                    case 5: dow = DayOfWeek.Friday; break;
                    case 6: dow = DayOfWeek.Saturday; break;
                    case 7: dow = DayOfWeek.Sunday; break;
                }

                if (!m._weekdayByToken.ContainsKey(name))
                    m._weekdayByToken[name] = dow;
            }

            // RelativeDates
            foreach (var r in doc.Root.Element("RelativeDates").Elements("Expression"))
            {
                var phrase = NormalizeKey(r.Attribute("phrase")?.Value);
                if (string.IsNullOrWhiteSpace(phrase)) continue;

                var daysAttr = r.Attribute("days")?.Value;
                var offsetAttr = r.Attribute("offset")?.Value;
                if (!string.IsNullOrWhiteSpace(daysAttr) && int.TryParse(daysAttr, out var days))
                    m._relativeDaysByPhrase[phrase] = days;
                else if (string.Equals(offsetAttr, "next_week", StringComparison.OrdinalIgnoreCase))
                    m._relativeNextWeek.Add(phrase);
            }
      
            // TimeExpressions → dayparts
            foreach (var e in doc.Root.Element("TimeExpressions").Elements("Expression"))
            {
                var phrase = NormalizeKey(e.Attribute("phrase")?.Value);
                var def = (e.Attribute("default")?.Value ?? "").ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(phrase) || string.IsNullOrWhiteSpace(def)) continue;
                m._daypartByPhrase[phrase] = def; // "morning|noon|afternoon|evening"
            }
            // Hour aliases (bare-hour support)
            foreach (var a in doc.Root.Element("TimeExpressions").Elements("HourAlias"))
            {
                var text = NormalizeKey(a.Value);
                if (!string.IsNullOrWhiteSpace(text)) m._hourAliases.Add(text);
            }

            // Normalize rules
            foreach (var r in doc.Root.Element("Normalize").Elements("Rule"))
            {
                var input = NormalizeKey(r.Attribute("Input")?.Value);
                var output = NormalizeKey(r.Attribute("Output")?.Value ?? "");
                if (!string.IsNullOrWhiteSpace(input)) m._normalize[input] = output;
            }

            // Negative words / Negative
            foreach (var w in doc.Root.Element("Negatives").Elements("Word"))
            {
                var k = NormalizeKey(w.Value);
                if (!string.IsNullOrWhiteSpace(k)) m._negatives.Add(k);
            }

            // StopWords / Profanity
            foreach (var w in doc.Root.Element("StopWords").Elements("Word"))
            {
                var k = NormalizeKey(w.Value);
                if (!string.IsNullOrWhiteSpace(k)) m._stopWords.Add(k);
            }
            foreach (var w in doc.Root.Element("Profanity").Elements("Word"))
            {
                var k = NormalizeKey(w.Value);
                if (!string.IsNullOrWhiteSpace(k)) m._profanity.Add(k);
            }
            // PreHourTokens
            foreach (var t in doc.Root.Element("PreHourTokens").Elements("Token"))
            {
                var tok = NormalizeKey(t.Value);
                if (!string.IsNullOrWhiteSpace(tok)) m._preHourTokens.Add(tok);
            }

            // PostHourTokens
            foreach (var t in doc.Root.Element("PostHourTokens").Elements("Token"))
            {
                var tok = NormalizeKey(t.Value);
                if (!string.IsNullOrWhiteSpace(tok)) m._postHourTokens.Add(tok);
            }
            Current = m;
        }

        public bool IsNegativeExpression(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var norm = NormalizeText(text);

            foreach (var neg in _negatives)
            {
                if (norm.Contains(neg))
                    return true;
            }

            return false;
        }


        // ---------- Query helpers ----------
        public string NormalizeText(string s)
        {
            var t = RemoveDiacritics((s ?? "").ToLowerInvariant());
            foreach (var kv in _normalize)
                if (t.Contains(kv.Key)) t = t.Replace(kv.Key, kv.Value);
            while (t.Contains("  ")) t = t.Replace("  ", " ");
            return t.Trim();
        }

        public bool TryGetWeekday(string normalizedText, out DayOfWeek dow)
        {
            foreach (var kv in _weekdayByToken)
            {
                if (normalizedText.Contains(kv.Key))
                {
                    dow = kv.Value; return true;
                }
            }
            dow = default; return false;
        }

        public bool TryGetRelativeDays(string normalizedText, out int days)
        {
            foreach (var kv in _relativeDaysByPhrase)
            {
                if (normalizedText.Contains(kv.Key))
                {
                    days = kv.Value; return true;
                }
            }
            days = 0; return false;
        }

        public bool TryExtractPureDateFromSemanticMap(string text, out DateTime date)
        {
            date = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(text)) return false;

            // Normalize using the SAME engine as your XML
            string norm = GlobalSemanticMap.Current.NormalizeText(text);

            // Try relative (σήμερα/αύριο/μεθαύριο)
            if (GlobalSemanticMap.Current.TryGetRelativeDays(norm, out int days))
            {
                date = DateTime.Today.AddDays(days);
                return true;
            }

            // Try weekday (δευτέρα/τρίτη/κτλ)
            if (GlobalSemanticMap.Current.TryGetWeekday(norm, out var dow))
            {
                // Compute next occurrence of that weekday
                int todayIndex = (int)DateTime.Today.DayOfWeek;
                if (todayIndex == 0) todayIndex = 7; // Sunday correction

                int targetIndex = dow == DayOfWeek.Sunday ? 7 : (int)dow;

                int delta = targetIndex - todayIndex;
                if (delta <= 0) delta += 7;

                date = DateTime.Today.AddDays(delta);
                return true;
            }

            return false;
        }
        public bool IsNextWeek(string normalizedText)
            => _relativeNextWeek.Any(p => normalizedText.Contains(p));

        public bool IsPreHourToken(string tok) => _preHourTokens.Contains(tok);
        public bool IsPostHourToken(string tok) => _postHourTokens.Contains(tok);

        public bool TryGetDaypart(string normalizedText, out string daypartKey)
        {
            foreach (var kv in _daypartByPhrase)
            {
                if (normalizedText.Contains(kv.Key))
                {
                    daypartKey = kv.Value; return true;
                }
            }
            daypartKey = null; return false;
        }

        public bool TryGetBareHour(string normalized, out int hour)
        {
            hour = 0;
            var tokens = Tokenize(normalized);

            // 1) direct alias: from <HourAlias>
            foreach (var tok in tokens)
            {
                if (_hourAliases.Contains(tok) && int.TryParse(tok, out var h))
                {
                    hour = h;
                    return true;
                }
            }

            // 2) Greek/English scaffolding from XML lists
            for (int i = 0; i < tokens.Length; i++)
            {
                if (!int.TryParse(tokens[i], out var h)) continue;
                if (h < 0 || h > 23) continue;

                bool hasPre = (i > 0) && IsPreHourToken(tokens[i - 1]);
                bool hasPost = (i + 1 < tokens.Length) && IsPostHourToken(tokens[i + 1]);

                // Also support multiword post tokens, e.g. "η ωρα"
                if (!hasPost && i + 2 < tokens.Length)
                {
                    var combined = tokens[i + 1] + " " + tokens[i + 2];
                    if (IsPostHourToken(combined))
                        hasPost = true;
                }

                if (hasPre || hasPost)
                {
                    hour = h;
                    return true;
                }
            }
            return false;
        }

        public static string RemoveDiacritics(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            var n = input.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(n.Length);
            foreach (var c in n)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(c);
                if (cat != UnicodeCategory.NonSpacingMark) sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        private static string NormalizeKey(string s) => RemoveDiacritics((s ?? "").Trim().ToLowerInvariant());

        private static string[] Tokenize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return Array.Empty<string>();
            char[] seps = new char[]
                            {
                                ' ', '\t', '\r', '\n', ',', '.', ';', ':', '!', '?',
                                '«', '»', '"', '(', ')', '[', ']', '{', '}'
                            };
            return text.Split(seps, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}