using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CallerIDClient
{
    public sealed class AliasCandidate
    {
        public int InspectionId { get; set; }
        public string InspectionDescription { get; set; } = "";
        public string Alias { get; set; } = "";
        public int Frequency { get; set; }
        public double Confidence { get; set; }  // 0..1
        public string Evidence { get; set; } = ""; // excerpt or heuristic that triggered it
        public bool FromLLM { get; set; } = false;
    }

    public sealed class AliasGeneratorOptions
    {
        public int MinFrequency { get; set; } = 1;
        public double MinConfidence { get; set; } = 0.55;
        public int MaxEditDistance { get; set; } = 2;
        public int MaxSuggestionsPerInspection { get; set; } = 12;
        public bool UseLLM { get; set; } = false;
        public int LlmMaxPerInspection { get; set; } = 10;
        public string OllamaBase { get; set; } = "http://127.0.0.1:11434";
        public string LlmModel { get; set; } = "qwen2.5:3b-instruct";
        public string AuditLogPath { get; set; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "arionsoftware", "CallCRM", "kteo_alias_audit.jsonl");
    }

    public static class GreekText
    {
        public static string Normalize(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return input;
            var s = input.ToLowerInvariant();
            s = RemoveDiacritics(s);
            s = s.Replace('ς', 'σ');
            // common noise
            s = Regex.Replace(s, @"\s+", " ");
            return s;
        }
        public static string RemoveDiacritics(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            var normalized = input.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (var c in normalized)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(c);
                if (cat != UnicodeCategory.NonSpacingMark) sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        public static string Canonicalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            // If you've added a homoglyph normalizer, do it first (optional but recommended):
            // text = HomoglyphNormalizer.ToGreekHomoglyphs(text);

            // Your existing NormalizeGreek method (accents → base letters, final sigma → sigma, etc.)
            text = Normalize(text);

            return text.ToLowerInvariant();
        }

        public static IEnumerable<string> Tokenize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) yield break;
            var norm = Normalize(text);
            foreach (var t in Regex.Split(norm, @"[^α-ω0-9]+"))
            {
                var tok = t.Trim();
                if (tok.Length >= 2) yield return tok;
            }
        }
        public static bool IsGreekWord(string s)
        {
            foreach (char c in s)
            {
                if ((c < 'α' || c > 'ω') && c != 'σ')
                    return false;
            }
            return true;
        }

        public static IEnumerable<string> Ngrams(IEnumerable<string> tokens, int minN = 1, int maxN = 3)
        {
            var list = tokens?.ToList() ?? new List<string>();
            for (int n = minN; n <= maxN; n++)
            {
                for (int i = 0; i + n <= list.Count; i++)
                {
                    yield return string.Join(" ", list.Skip(i).Take(n));
                }
            }
        }
        // Fast Levenshtein for short strings
        public static int EditDistance(string a, string b)
        {
            a = Normalize(a ?? "");
            b = Normalize(b ?? "");
            if (a == b) return 0;
            if (a.Length == 0) return b.Length;
            if (b.Length == 0) return a.Length;

            int[,] d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;

            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    d[i, j] = Math.Min(
                        Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                        d[i - 1, j - 1] + cost
                    );
                }
            return d[a.Length, b.Length];
        }
    }

    public sealed class AliasGenerator
    {
        private readonly AliasGeneratorOptions _opt;
        private readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        public AliasGenerator(AliasGeneratorOptions options = null)
        {
            _opt = options ?? new AliasGeneratorOptions();
        }



        private static HashSet<string> BuildAliasSet(Domain domain)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var i in domain.Inspections)
            {
                if (!string.IsNullOrWhiteSpace(i.Description)) set.Add(GreekText.Normalize(i.Description));
                foreach (var al in (i.Aliases ?? new List<string>()))
                    if (!string.IsNullOrWhiteSpace(al)) set.Add(GreekText.Normalize(al));
            }
            return set;
        }


        private static double SimilarityToAliases(string candidate, IEnumerable<string> aliases, int maxEdit)
        {
            var cand = GreekText.Normalize(candidate);
            double best = 0;
            foreach (var a in aliases)
            {
                var alias = GreekText.Normalize(a);
                if (alias.Length == 0) continue;
                if (cand == alias) return 1.0;
                if (alias.Contains(cand) || cand.Contains(alias))
                    best = Math.Max(best, 0.85);
                var dist = GreekText.EditDistance(cand, alias);
                var L = Math.Max(3, Math.Max(cand.Length, alias.Length));
                var sim = 1.0 - (double)dist / L;
                if (dist <= maxEdit) best = Math.Max(best, sim);
            }
            return best;
        }

        public List<AliasCandidate> SuggestFromTranscript(string transcript, Domain domain)
        {
            var suggestions = new List<AliasCandidate>();
            if (string.IsNullOrWhiteSpace(transcript) || domain == null)
                return suggestions;





            //
            // 1. Tokenize and apply XML-driven normalizations
            //
            var tokens = GreekText.Tokenize(transcript)
                .Select(t =>
                {
                    var normKey = GreekText.Normalize(t);
                    if (domain.Normalizations.TryGetValue(normKey, out var mapped))
                        return mapped;   // normalized from XML
                    return t;
                })
                .ToList();

            //
            // 2. Build n-grams (1 to 3 words) and normalize
            //
            var grams = GreekText.Ngrams(tokens, 1, 3)
                .Select(GreekText.Normalize)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();

            //
            // 3. Minimal, non-language filtering ONLY
            //    (a) length >= 2
            //    (b) not pure digits
            //    (c) not already known globally in domain
            //
            var allKnown = BuildAliasSet(domain);  // contains all inspection aliases/descriptions
            var stop = new HashSet<string>(domain.StopWords, StringComparer.OrdinalIgnoreCase);

            var filtered = grams
                .Where(s => s.Length > 1)
                .Where(s => !s.All(char.IsDigit))
                .Where(s => !stop.Contains(s))   // <-- IGNORE STOPWORDS HERE
                .Where(s => !allKnown.Contains(s))     // skip known aliases / duplicates
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            //
            // 4. Group by frequency
            //
            var grouped = filtered
                .GroupBy(s => s)
                .Select(g => (phrase: g.Key, freq: g.Count()))
                .OrderByDescending(g => g.freq)
                .ToList();

            //
            // 5. Compute similarity against each inspection
            //
            foreach (var insp in domain.Inspections)
            {
                // Build normalized set of known phrases for this inspection
                var knownForThis = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (!string.IsNullOrWhiteSpace(insp.Description))
                    knownForThis.Add(GreekText.Normalize(insp.Description));

                foreach (var a in insp.Aliases ?? new List<string>())
                {
                    if (!string.IsNullOrWhiteSpace(a))
                        knownForThis.Add(GreekText.Normalize(a));
                }

                // Now test each candidate phrase
                foreach (var (phrase, freq) in grouped)
                {
                    if (_opt.MinFrequency > 1 && freq < _opt.MinFrequency)
                        continue;

                    // compute similarity
                    var sim = AliasGenerator.SimilarityToAliases(phrase, knownForThis, _opt.MaxEditDistance);

                    if (sim >= _opt.MinConfidence)
                    {
                        suggestions.Add(new AliasCandidate
                        {
                            InspectionId = insp.Id,
                            InspectionDescription = insp.Description,
                            Alias = phrase,
                            Frequency = freq,
                            Confidence = Math.Round(sim, 3),
                            Evidence = "similarity",
                            FromLLM = false
                        });
                    }
                }
            }

            //
            // 6. Keep top N suggestions per inspection
            //
            return suggestions
                .GroupBy(s => s.InspectionId)
                .SelectMany(g => g
                    .OrderByDescending(x => x.Confidence)
                    .ThenByDescending(x => x.Frequency)
                    .Take(_opt.MaxSuggestionsPerInspection))
                .ToList();
        }


        /// <summary>
        /// Mine alias candidates from a single transcript blob (call).
        /// </summary>
        //public List<AliasCandidate> SuggestFromTranscript(string transcript, KteoDomain domain)
        //{
        //    var suggestions = new List<AliasCandidate>();
        //    if (string.IsNullOrWhiteSpace(transcript) || domain == null) return suggestions;

        //    var allKnown = BuildAliasSet(domain);
        //    var tokens = GreekText.Tokenize(transcript).ToList();
        //    var grams = GreekText.Ngrams(tokens, 1, 3)
        //                         .Select(GreekText.Normalize)
        //                         .Where(s => !LooksLikeNoise(s))
        //                         .GroupBy(s => s)
        //                         .Select(g => (phrase: g.Key, freq: g.Count()))
        //                         .OrderByDescending(t => t.freq)
        //                         .ToList();

        //    foreach (var insp in domain.Inspections)
        //    {
        //        var knownForThis = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        //        if (!string.IsNullOrWhiteSpace(insp.Description)) knownForThis.Add(insp.Description);
        //        foreach (var a in insp.Aliases ?? new List<string>()) if (!string.IsNullOrWhiteSpace(a)) knownForThis.Add(a);

        //        foreach (var (phrase, freq) in grams)
        //        {
        //            if (_opt.MinFrequency > 1 && freq < _opt.MinFrequency) continue;
        //            if (allKnown.Contains(phrase)) continue; // already known globally

        //            // similarity against this inspection's known strings
        //            var sim = SimilarityToAliases(phrase, knownForThis, _opt.MaxEditDistance);

        //            // tiny boost if context words exist inside phrase
        //            if (Regex.IsMatch(phrase, @"\b(ελεγχ|καρτα|καυσαερ|σφραγ|ραντεβ|κτεο|τεχνικ)\b"))
        //                sim = Math.Max(sim, 0.65);

        //            if (sim >= _opt.MinConfidence)
        //            {
        //                suggestions.Add(new AliasCandidate
        //                {
        //                    InspectionId = insp.Id,
        //                    InspectionDescription = insp.Description,
        //                    Alias = phrase,
        //                    Frequency = freq,
        //                    Confidence = Math.Round(sim, 3),
        //                    Evidence = "sim/ctx",
        //                    FromLLM = false
        //                });
        //            }
        //        }
        //    }

        //    // Keep top N per inspection
        //    return suggestions
        //        .GroupBy(s => s.InspectionId)
        //        .SelectMany(g => g.OrderByDescending(x => x.Confidence)
        //                          .ThenByDescending(x => x.Frequency)
        //                          .Take(_opt.MaxSuggestionsPerInspection))
        //        .ToList();
        //}

        /// <summary>
        /// Optional: ask local Ollama to suggest colloquial aliases for each inspection.
        /// </summary>
        public async Task<List<AliasCandidate>> SuggestFromLLMAsync(Domain domain)
        {
            var results = new List<AliasCandidate>();
            if (!_opt.UseLLM || domain == null) return results;

            foreach (var insp in domain.Inspections)
            {
                var prompt = $@"
                            Return ONLY JSON with array 'aliases' of up to {_opt.LlmMaxPerInspection} short Greek colloquial phrases people might say
                            to refer to this inspection type. Avoid duplicates, keep 1-3 words each, no punctuation.

                            INSPECTION: ""{insp.Description}""
                            KNOWN ALIASES: ""{string.Join(", ", insp.Aliases ?? new List<string>())}""

                            JSON:
                            {{ ""aliases"": [] }}";

                try
                {
                    var req = new
                    {
                        model = _opt.LlmModel,
                        messages = new object[] {
                           new { role = "system", content = "Return only JSON."},
                           new { role = "user", content = prompt }
                        },
                        stream = false,
                        options = new { temperature = 0.3, top_p = 0.9, num_predict = 128 }
                    };
                    var json = JsonSerializer.Serialize(req);
                    using (var http = new HttpClient() { Timeout = TimeSpan.FromSeconds(40) })
                    {
                        using (var res = await http.PostAsync($"{_opt.OllamaBase.TrimEnd('/')}/api/chat",
                            new StringContent(json, Encoding.UTF8, "application/json")))
                        {
                            var body = await res.Content.ReadAsStringAsync();

                            res.EnsureSuccessStatusCode();

                            using (var doc = JsonDocument.Parse(body))
                            {
                                string content = null;
                                if (doc.RootElement.TryGetProperty("message", out var msg) &&
                                    msg.TryGetProperty("content", out var contentNode))
                                    content = contentNode.GetString();

                                if (string.IsNullOrWhiteSpace(content)) continue;

                                // clean code fences if any
                                var cleaned = content.Trim().Trim('`', '\n', '\r', ' ');
                                using (var parsed = JsonDocument.Parse(cleaned))
                                {
                                    if (!parsed.RootElement.TryGetProperty("aliases", out var arr) || arr.ValueKind != JsonValueKind.Array)
                                        continue;

                                    foreach (var el in arr.EnumerateArray())
                                    {
                                        var alias = GreekText.Normalize(el.GetString() ?? "");
                                        if (string.IsNullOrWhiteSpace(alias)) continue;

                                        results.Add(new AliasCandidate
                                        {
                                            InspectionId = insp.Id,
                                            InspectionDescription = insp.Description,
                                            Alias = alias,
                                            Frequency = 0,
                                            Confidence = 0.7, // base; will be re-scored when merged
                                            Evidence = "llm",
                                            FromLLM = true
                                        });
                                    }
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // ignore per-inspection errors to keep batch robust
                }
            }

            return results;
        }

        public static List<AliasCandidate> MergeAndRescore(
            IEnumerable<AliasCandidate> a, IEnumerable<AliasCandidate> b, Domain domain, AliasGeneratorOptions opt)
        {
            var list = new List<AliasCandidate>();
            if (a != null) list.AddRange(a);
            if (b != null) list.AddRange(b);

            // dedupe per (inspectionId, alias)
            var merged = list
                .GroupBy(x => (x.InspectionId, alias: GreekText.Normalize(x.Alias)))
                .Select(g =>
                {
                    var top = g.OrderByDescending(x => x.Confidence).ThenByDescending(x => x.Frequency).First();
                    // small boost from multiple evidence sources
                    var conf = top.Confidence + Math.Min(0.1, 0.02 * (g.Count() - 1));
                    return new AliasCandidate
                    {
                        InspectionId = top.InspectionId,
                        InspectionDescription = top.InspectionDescription,
                        Alias = top.Alias,
                        Frequency = g.Sum(x => x.Frequency),
                        Confidence = Math.Min(0.98, conf),
                        Evidence = string.Join("+", g.Select(x => x.Evidence).Distinct()),
                        FromLLM = g.Any(x => x.FromLLM)
                    };
                })
                .Where(x => x.Confidence >= (opt?.MinConfidence ?? 0.55))
                .ToList();

            return merged;
        }
    }
}