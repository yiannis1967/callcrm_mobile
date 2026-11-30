
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace CallCRM_Maui
{
    public class CallSpeechToText
    {
        static string speechKey = "e16dce5bc6f1466fb5c8452ee3cecddf";
        static string speechRegion = "francecentral";

        private static readonly HttpClient httpClient = new HttpClient();

        // Azure OpenAI (correct v2 surface for .NET Framework)
        //static Uri endpoint = new Uri("https://arionaiagent.openai.azure.com/");
        //static string deploymentName = "gpt4o-mini";
        //static string apiKey = "6hLogUQPyeFQdKORwDnDSLfXUiTQ45v5e7aDI9uwPDasTtAjFVV9JQQJ99BHAC5RqLJXJ3w3AAABACOGqoJ2";

        // --------------------------------------------------------------
        //  MAIN ENTRY – From WAV file
        // --------------------------------------------------------------
        //public static async Task<(string text, string summary, bool success)> GetTextFromWavFile(string wavFile)
        //{
        //    if (SoftwareLock.Locker.CurrentAppLocker == null)
        //        return ("Software is not activated.", "", false);

        //    using (var wavReader = new WaveFileReader(wavFile))
        //    {
        //        int remainSeconds = await SipClientSettings.GetSpeechRecognitionTime();
        //        if (wavReader.TotalTime.TotalSeconds > remainSeconds)
        //            return ($"{Properties.Resource.TimeExceedingText} {TimeSpan.FromSeconds(remainSeconds).TotalMinutes} {Properties.Resource.MinutesText}", "", false);
        //    }

        //    try
        //    {
        //        var config = SpeechConfig.FromSubscription(speechKey, speechRegion);
        //        config.SpeechRecognitionLanguage = "el-GR";

        //        var audioInput = AudioConfig.FromWavFileInput(wavFile);
        //        var recognizer = new SpeechRecognizer(config, audioInput);

        //        var result = await recognizer.RecognizeOnceAsync();

        //        if (result.Reason == ResultReason.RecognizedSpeech)
        //        {
        //            string text = result.Text;

        //            var (summary, tokens) = await SummarizeTranscriptAsync(text, SipClientSettings.Current.SummaryAI);

        //            string deviceID = SoftwareLock.Locker.GetWebDeviceID();
        //            string appID = SoftwareLock.Locker.CurrentAppLocker.AppID;

        //            var speechRecognitionData = await ValidateSpeechRecognitionDataAsync(new SpeechRecognitionData()
        //            {
        //                SpeechRecognitionText = text,
        //                SpeechRecognitionSummary = summary,
        //                UsedTimeInSeconds = (int)new WaveFileReader(wavFile).TotalTime.TotalSeconds

        //            }, deviceID, appID);

        //            return (speechRecognitionData.SpeechRecognitionText,
        //                    speechRecognitionData.SpeechRecognitionSummary,
        //                    true);
        //        }
        //        else if (result.Reason == ResultReason.NoMatch)
        //            return ($"{Properties.Resource.NoSpeechDetectedText}", "", false);

        //        else if (result.Reason == ResultReason.Canceled)
        //        {
        //            var cancellation = CancellationDetails.FromResult(result);
        //            return ($"CANCELED: Reason={cancellation.Reason}", "", false);
        //        }

        //        return ("Unknown error.", "", false);
        //    }
        //    catch (Exception ex)
        //    {
        //        return ($"Exception: {ex.Message}", "", false);
        //    }
        //}

        // --------------------------------------------------------------
        //  SUMMARY ONLY (no WAVE)
        // --------------------------------------------------------------
        public static async Task<(string text, string summary, double consumingTime, bool success)> GetTextSummary(string conversationText, double consumingTime)
        {
            if (SoftwareLock.Locker.CurrentAppLocker == null)
                return (null, null, 0, false);

            string text = conversationText;

            string prompt = SipClientSettings.Current.SummaryAI.Replace("{{CURRENT_DATETIME}}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            //prompt = prompt.Replace("CURRENT_DAY", DateTime.Now.DayOfWeek.ToString());


            var (summary, tokens) = await SummarizeTranscriptAsync(text, prompt);

            (App.Current as App).KeepLogFile($"[GetTextSummary] Tokens used: {tokens}, Consuming time: {consumingTime} seconds");

            double chargingTime = double.TryParse(AzureAIConfig.ChargingTime, out double ct) ? ct : 1.20;

            consumingTime = consumingTime * chargingTime;

            (App.Current as App).KeepLogFile($"[GetTextSummary] Total consuming time: {consumingTime} seconds");

            string deviceID = SoftwareLock.Locker.GetWebDeviceID();
            string appID = SoftwareLock.Locker.CurrentAppLocker.AppID;

            var speechRecognitionData = await ValidateSpeechRecognitionDataAsync(new SpeechRecognitionData()
            {
                SpeechRecognitionText = text,
                SpeechRecognitionSummary = summary,
                UsedTimeInSeconds = (int)consumingTime

            }, deviceID, appID);

            SipClientSettings.Current.SetSpeechTime(speechRecognitionData.RemainingSpeechRecognitionTime);

            return (speechRecognitionData.SpeechRecognitionText,
                    speechRecognitionData.SpeechRecognitionSummary,
                    consumingTime,
                    true);
        }

        // --------------------------------------------------------------
        //  VALIDATION CALL
        // --------------------------------------------------------------
        public static async Task<SpeechRecognitionData> ValidateSpeechRecognitionDataAsync(SpeechRecognitionData data, string deviceID, string appID)
        {
#if DEBUG
            deviceID = "424645424642464630303041303635332F334B43575242332F434E5753323030313143303253522F334B43575242334E4430434E42303839313337303134334C"; // dinerakis
            string url = $"http://localhost/ArionApplicationsStore/api/ArionAppActivation/ValidateSpeechRecognitionData?deviceID={deviceID}&appID={appID}";
#else
            string url = $"https://arionapplicationsstore.azurewebsites.net/api/ArionAppActivation/ValidateSpeechRecognitionData?deviceID={deviceID}&appID={appID}";
#endif
             url = $"https://arionapplicationsstore.azurewebsites.net/api/ArionAppActivation/ValidateSpeechRecognitionData?deviceID={deviceID}&appID={appID}";

            string json = JsonConvert.SerializeObject(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();

            string responseJson = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<SpeechRecognitionData>(responseJson);
        }


        public static async Task<(string summary, int tokens)> SummarizeTranscriptAsync(string input, string commandToAI)
        {
            var url = $"{AzureAIConfig.Endpoint}openai/deployments/{AzureAIConfig.DeploymentName}/chat/completions?api-version={AzureAIConfig.ApiVersion}";

            var payload = new
            {

                response_format = new { type = "json_object" },
                messages = new[]
                {
                    new { role = "system", content = commandToAI },
                    new { role = "user", content = input }
                },
                max_tokens = 1024,
                temperature = 0.1
            };

            string json = JsonConvert.SerializeObject(payload);

            using (var req = new HttpRequestMessage(HttpMethod.Post, url))
            {
                req.Headers.Add("api-key", AzureAIConfig.ApiKey);
                req.Content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.SendAsync(req);
                string respJson = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return ("", 0);
                }

                JObject result = JObject.Parse(respJson);

                string summary =
                    result["choices"]?[0]?["message"]?["content"]?.ToString() ?? "";

                int tokens =
                    result["usage"]?["total_tokens"]?.Value<int>() ?? 0;

                return (summary, tokens);
                //string respJson = await response.Content.ReadAsStringAsync();

                //dynamic result = JsonConvert.DeserializeObject(respJson);

                //string summary = result.choices[0].message.content;
                //int tokens = result.usage.total_tokens;

                //return (summary, tokens);
            }
        }
    }


    // --------------------------------------------------------------
    //  MODEL USED FOR SERVER VALIDATION
    // --------------------------------------------------------------
    public class SpeechRecognitionData
    {
        public string SpeechRecognitionText { get; set; }
        public string SpeechRecognitionSummary { get; set; }
        public int UsedTimeInSeconds { get; set; }
        public int RemainingSpeechRecognitionTime { get; set; }
    }
    public class ConversationAnalysis
    {
        public string summary { get; set; }

        public int result_id { get; set; }

        public string result_description { get; set; }

        public int confidence { get; set; }

        public string tone { get; set; }

        public string callback_required { get; set; }

        public string next_action { get; set; }
        public string other_reason { get; set; }
        public string appointment_datetime { get; set; }
        public string appointment_evidence { get; set; }

    }

    public static class AzureAIConfig
    {
        public static string Endpoint { get; private set; }
        public static string DeploymentName { get; private set; }
        public static string ApiVersion { get; private set; }
        public static string ApiKey { get; private set; }
        public static string SpeechApiKey { get; private set; }
        public static string SpeechRegion { get; private set; }
        public static string SpeechRecognitionLanguage { get; private set; }
        public static string ChargingTime { get; private set; }


        public static void Load(string filePath)
        {
            var x = System.Xml.Linq.XDocument.Load(filePath);

            var root = x.Element("AzureAI");

            Endpoint = root.Element("Endpoint").Value;
            DeploymentName = root.Element("DeploymentName").Value;
            ApiVersion = root.Element("ApiVersion").Value;
            ApiKey = root.Element("ApiKey").Value;
            SpeechApiKey = root.Element("SpeechApiKey").Value;
            SpeechRegion = root.Element("SpeechRegion").Value;
            SpeechRecognitionLanguage = root.Element("SpeechRecognitionLanguage").Value;
            ChargingTime = root.Element("ChargingTime").Value;

        }
    }




    public static class NonsenseDetector
    {
        // --- Greek helpers ---
        private static readonly HashSet<char> GreekVowels = new HashSet<char>()
    {
        'α','ε','η','ι','ο','υ','ω',
        'ά','έ','ή','ί','ό','ύ','ώ'
    };

        private static bool IsGreek(char c)
            => (c >= 'α' && c <= 'ω') || (c >= 'ά' && c <= 'ώ');

        private static bool IsValidGreekShape(string w)
        {
            if (w.Length < 3) return false;

            bool hasVowel = w.Any(GreekVowels.Contains);
            bool hasConsonant = w.Any(c => IsGreek(c) && !GreekVowels.Contains(c));
            if (!hasVowel || !hasConsonant) return false;

            // Reject triple-consonant clusters (σχεδόν πάντα σκουπίδι STT)
            int run = 0;
            foreach (var c in w)
            {
                if (!GreekVowels.Contains(c))
                {
                    run++;
                    if (run >= 3) return false;
                }
                else run = 0;
            }

            return true; // Looks like a normal Greek word
        }

        // --- Levenshtein distance (DP, O(m*n)) ---
        private static int Levenshtein(string a, string b)
        {
            if (a == null) a = string.Empty;
            if (b == null) b = string.Empty;
            int m = a.Length, n = b.Length;
            if (m == 0) return n;
            if (n == 0) return m;

            var d = new int[m + 1, n + 1];
            for (int i = 0; i <= m; i++) d[i, 0] = i;
            for (int j = 0; j <= n; j++) d[0, j] = j;

            for (int i = 1; i <= m; i++)
            {
                for (int j = 1; j <= n; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    d[i, j] = Math.Min(
                        Math.Min(d[i - 1, j] + 1,     // deletion
                                 d[i, j - 1] + 1),    // insertion
                        d[i - 1, j - 1] + cost       // substitution
                    );
                }
            }
            return d[m, n];
        }

        private static bool IsNearAnyAlias(string w, IEnumerable<string> aliases, int maxDist)
            => aliases.Any(a => Levenshtein(w, a) <= maxDist);

        private static bool HasContextAround(
            IReadOnlyList<string> tokens, int idx, IEnumerable<string> contextHints, int window = 6)
        {
            int start = Math.Max(0, idx - window);
            int end = Math.Min(tokens.Count - 1, idx + window);

            // simple “contains prefix” match for context stems (e.g., "ελεγχ", "περασει")
            for (int i = start; i <= end; i++)
            {
                var t = tokens[i];
                if (contextHints.Any(h => t.StartsWith(h, StringComparison.Ordinal)))
                    return true;
            }
            return false;
        }

        // ===== Public API =====

        /// <summary>
        /// Legacy/simple API you already used: morphology-only + whitelist + domain, no contextual override.
        /// Call this if you don't need context.
        /// </summary>
        public static List<string> DetectNonsense(string text, HashSet<string> knownDomainWords)
            => DetectNonsense(text, knownDomainWords,
                              domainAnchorAliases: Array.Empty<string>(),
                              contextHints: Array.Empty<string>(),
                              levenshteinThreshold: 2);

        /// <summary>
        /// Full API with contextual override.
        /// - knownDomainWords: canonicalized domain aliases (e.g., includes "κτεο")
        /// - domainAnchorAliases: small set of "anchor" aliases you want to protect (e.g., { "κτεο" })
        /// - contextHints: stems that suggest the anchor meaning (e.g., { "αυτοκινητ", "ελεγχ", "περασει", "τεχνικ" })
        /// - levenshteinThreshold: max distance to consider near an anchor (default 2)
        /// </summary>
        public static List<string> DetectNonsense(
            string text,
            HashSet<string> knownDomainWords,
            IEnumerable<string> domainAnchorAliases,
            IEnumerable<string> contextHints,
            int levenshteinThreshold = 2)
        {
            var tokens = (text ?? string.Empty)
                .Split(new[] { ' ', ',', '.', '!', '?', ':', ';', '«', '»', '"', '\r', '\n', '\t' },
                       StringSplitOptions.RemoveEmptyEntries)
                .Select(w => w.Trim().ToLowerInvariant())
                .Where(w => w.Length > 2)
                .ToList();

            var freq = tokens.GroupBy(w => w).ToDictionary(g => g.Key, g => g.Count());
            var nonsense = new List<string>();

            // Pre-materialize sets for perf
            var domainSet = knownDomainWords ?? new HashSet<string>();
            var anchors = (domainAnchorAliases ?? Enumerable.Empty<string>()).ToArray();
            var ctxHints = (contextHints ?? Enumerable.Empty<string>()).ToArray();

            for (int i = 0; i < tokens.Count; i++)
            {
                var w = tokens[i];

                // 1) Domain vocabulary → never nonsense
                if (domainSet.Contains(w))
                    continue;

                // 2) Whitelisted → never nonsense
                if (NonsenseWhitelist.Contains(w))
                    continue;

                // 3) Multi-occurence → assume normal Greek
                if (freq[w] > 1)
                    continue;

                // 4) Non-Greek chars → nonsense
                if (!w.All(IsGreek))
                {
                    nonsense.Add(w);
                    continue;
                }

                // 5) Looks like a valid Greek word?
                if (IsValidGreekShape(w))
                {
                    // --- Contextual override branch ---
                    // If word is near any anchor alias (Levenshtein) AND we see context hints nearby,
                    // treat it as nonsense so user can map it (e.g., "κρυο" ~ "κτεο").
                    if (anchors.Length > 0 && ctxHints.Length > 0)
                    {
                        bool nearAlias = IsNearAnyAlias(w, anchors, levenshteinThreshold);
                        if (nearAlias && HasContextAround(tokens, i, ctxHints))
                        {
                            nonsense.Add(w);
                            continue;
                        }
                    }

                    // Otherwise, let it pass (valid Greek)
                    //nonsense.Add(w);
                    continue;
                }

                // 6) Greek-looking but failing morphology → nonsense
                nonsense.Add(w);
            }

            // Return unique list, keep singletons
            return nonsense.Distinct().ToList();
        }
    }



    public class SuggestionItem : INotifyPropertyChanged
    {
        private string _text;
        private bool _isSelected;

        public string Text
        {
            get => _text;
            set
            {
                if (_text == value) return;
                _text = value;
                OnPropertyChanged();
            }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }


    public static class NonsenseWhitelist
    {
        private static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ArionSoftware", "CallCRM", "nonsense_whitelist.txt");

        private static HashSet<string> _words = new HashSet<string>();

        static NonsenseWhitelist()
        {
            Load();
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                    File.WriteAllText(FilePath, "");
                }

                var lines = File.ReadAllLines(FilePath)
                    .Where(l => !string.IsNullOrWhiteSpace(l))
                    .Select(l => l.Trim().ToLowerInvariant());

                _words = new HashSet<string>(lines);
            }
            catch { }
        }

        public static void Add(string word)
        {
            word = word?.Trim()?.ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(word)) return;

            if (_words.Add(word))
                File.AppendAllText(FilePath, word + Environment.NewLine);
        }

        public static bool Contains(string word)
        {
            if (word == null) return false;
            return _words.Contains(word.Trim().ToLowerInvariant());
        }
    }



}