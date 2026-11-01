using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

//public sealed class DateLexicon
//{
//    public HashSet<string> TodayTokens { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
//    public HashSet<string> TomorrowTokens { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
//    public HashSet<string> RelativeTokens { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
//    public Dictionary<string, int> WeekdayIndexByToken { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

//    public static DateLexicon Load(string xmlPathOrUrl, Func<string, string> canonicalize)
//    {
//        var lex = new DateLexicon();
//        if (string.IsNullOrWhiteSpace(xmlPathOrUrl))
//            return lex;

//        var doc = XDocument.Load(xmlPathOrUrl);

//        // Load today tokens
//        foreach (var t in doc.Root.Element("TodayTokens")?.Elements("Token") ?? Enumerable.Empty<XElement>())
//        {
//            var raw = (t.Value ?? string.Empty).Trim();
//            if (raw.Length == 0) continue;
//            var can = canonicalize?.Invoke(raw) ?? raw;
//            if (!string.IsNullOrWhiteSpace(can))
//                lex.TodayTokens.Add(can);
//        }

//        foreach (var t in doc.Root.Element("TomorrowTokens")?.Elements("Token") ?? Enumerable.Empty<XElement>())
//        {
//            var raw = (t.Value ?? string.Empty).Trim();
//            if (raw.Length == 0) continue;
//            var can = canonicalize?.Invoke(raw) ?? raw;
//            if (!string.IsNullOrWhiteSpace(can))
//                lex.TomorrowTokens.Add(can);
//        }

//        foreach (var t in doc.Root.Element("RelativeTokens")?.Elements("Token") ?? Enumerable.Empty<XElement>())
//        {
//            var raw = (t.Value ?? string.Empty).Trim();
//            if (raw.Length == 0) continue;
//            var can = canonicalize?.Invoke(raw) ?? raw;
//            if (!string.IsNullOrWhiteSpace(can))
//                lex.RelativeTokens.Add(can);
//        }

//        // Load weekday tokens
//        foreach (var w in doc.Root.Element("Weekdays")?.Elements("Weekday") ?? Enumerable.Empty<XElement>())
//        {
//            if (!int.TryParse((string)w.Attribute("index"), out var idx)) continue;
//            foreach (var t in w.Elements("Token"))
//            {
//                var raw = (t.Value ?? string.Empty).Trim();
//                if (raw.Length == 0) continue;
//                var can = canonicalize?.Invoke(raw) ?? raw;
//                if (!string.IsNullOrWhiteSpace(can) && !lex.WeekdayIndexByToken.ContainsKey(can))
//                    lex.WeekdayIndexByToken[can] = idx;
//            }
//        }

//        return lex;
//    }
//}