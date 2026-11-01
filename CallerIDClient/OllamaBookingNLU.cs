using CallerIDClient;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace RealtimeBooking
{
    public sealed class OllamaBookingNLU
    {
        private static readonly JsonSerializerOptions _jsonOpts =  new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        private readonly HttpClient _http;
        private readonly string _endpoint;

        // Live vs final models
        public string Model { get; set; } = "qwen2.5:3b-instruct"; // fast live
        public string FinalModel { get; set; } = "qwen2.5:7b";       // optional heavier final

        // Live throttling & cancelation
        private CancellationTokenSource _inflightCts = new CancellationTokenSource();
        private readonly object _lock = new object();
        private string _lastSent = string.Empty;
        private readonly int _maxContextChars = 120;

        // Use infinite client timeout; we control per-call time via CTS to avoid global task cancellations.
        public OllamaBookingNLU(string endpoint = "http://localhost:11434/api/generate", HttpClient http = null)
        {
            _endpoint = endpoint;
            _http = http ?? new HttpClient
            {
                Timeout = Timeout.InfiniteTimeSpan
            };
            // Keep-alive & pooling
            _http.DefaultRequestHeaders.ConnectionClose = true;
        }

        //private static string BuildPrompt(string[] allowedInspectionTypes, DateTime now, string tz)
        //{
        //    var allowed = string.Join(", ", allowedInspectionTypes.Select(s => $"\"{s}\""));
        //    return $@"You are a field extractor for car inspection bookings.
        //            Extract ONLY this JSON object, nothing else:

        //            {{
        //              ""inspection_type"": """",
        //              ""vehicle_plate"": """",
        //              ""vehicle_type"": """",
        //              ""customer_name"": """",
        //              ""appointment_date"": """",
        //              ""appointment_time"": """",
        //              ""vehicle_make"": """"
        //            }}

        //            Rules:
        //            - Never answer with text outside JSON.
        //            - Never suggest anything.
        //            - Never ask questions.
        //            - Leave fields blank if unknown.
        //            - Appointment date format = YYYY-MM-DD.
        //            - Appointment time format = HH:MM.
        //            - Vehicle plate must be uppercase, letters+digits only, no spaces.
        //            - Inspection types allowed: ΚΤΕΟ, επανέλεγχος, καυσαέρια, προέλεγχος.
        //            Input: <<SPEECH>>
        //            ";
        //}


        // updated and this kept for reference; the new prompt is more complex but also more informative for the model, and we can iterate on it without changing code
        //private static string BuildPrompt(string[] allowedInspectionTypes, DateTime now, string tz)
        //{
        //    var allowed = allowedInspectionTypes != null && allowedInspectionTypes.Length > 0
        //        ? string.Join(", ", allowedInspectionTypes.Select(s => $"\"{s}\""))
        //        : "\"ΚΤΕΟ\",\"επανέλεγχος\",\"καυσαέρια\",\"προέλεγχος\"";

        //    return $@"
        //            Return ONLY a single JSON object that matches EXACTLY this C# schema:

        //            {{
        //              ""intent_stage"": ""none|emerging|active|confirmation|decline|reschedule_request"",
        //              ""confidence"": 0.0,
        //              ""requested_time"": {{
        //                ""iso_start"": """",        // e.g. 2026-02-09T10:30:00{tz}
        //                ""iso_end"": """",
        //                ""granularity"": ""exact|day|part_of_day|unknown"",
        //                ""constraints"": []
        //              }},
        //              ""entities"": {{
        //                ""vehicle_plate"": """",
        //                ""vehicle_type"": """",
        //                ""vehicle_make"": """",
        //                ""customer_name"": """",
        //                ""inspection_type"": """"     // one of: {allowed}
        //              }},
        //              ""recommended_ui_action"": ""none|show_first_available_slot|show_alternatives|ask_clarifying_question"",
        //              ""rationale"": """",
        //              ""language"": ""el""
        //            }}

        //            Rules:
        //            - Output ONLY JSON. No prose. No markdown.
        //            - If date/time said in Greek (e.g., ""την Παρασκευή στις 10:30""), convert to ISO in local time ({tz}).
        //            - If missing info, leave fields empty or use granularity=unknown.
        //            - Vehicle plate: uppercase letters+digits, no spaces.
        //            Input phrase: <<SPEECH>>
        //            ";
        //}


        private static string BuildPrompt(CallerIDClient.Domain domain)
        {
            //var inspections = string.Join(", ",
            //    domain.Inspections.Select(i =>
            //        $"{i.Description} ({i.Alias})"));

            var inspections = string.Join(", ",domain.Inspections.Select(i =>(i.Aliases != null && i.Aliases.Count > 0)
                            ? $"{i.Description} (aliases: {string.Join(" | ", i.Aliases)})"
                            : $"{i.Description}"));

            var fields = string.Join("\n",
                domain.Fields.Select(f =>
                    $"- {f.Name} (required: {f.Required}, type: {f.Type}, cond: {f.Condition})"));

            return $@"
                        You are an AI agent for a KTEO call center.

                        Extract ONLY the following fields:
                        {fields}

                        Allowed inspection types:
                        {inspections}

                        Rules:
                        - Output ONLY JSON.
                        - Never output text outside JSON.
                        - inspection_type must match one of the above, semantically.
                        - If result_intent='ραντεβού', booking fields become REQUIRED.
                        - If result_intent!='ραντεβού', booking fields must stay empty.
                        - Normalize Greek.
                        - Leave unknown fields as empty strings.

                        JSON FORMAT:
                        {{
                          ""customer_name"": """",
                          ""vehicle_plate"": """",
                          ""vehicle_make"": """",
                          ""vehicle_model"": """",
                          ""inspection_type"": """",
                          ""booking_date"": """",
                          ""booking_time"": """",
                          ""result_intent"": """"
                        }}

                        USER SAID:
                        ";
        }


        // Fast helper: ignore trivial/duplicate phrases; trim to last _maxContextChars
        private bool ShouldSkip(string phrase)
        {
            if (string.IsNullOrWhiteSpace(phrase)) return true;
            var trimmed = phrase.Trim();

            // Accept even 1–2 chars; Recognizing often sends very short Greek substrings.
            if (trimmed.All(ch => char.IsPunctuation(ch) || char.IsWhiteSpace(ch)))
                return true;

            // Keep a duplicate guard only for *identical* full phrases coming back to back.
            return string.Equals(trimmed, _lastSent, StringComparison.Ordinal);
        }
        //private bool ShouldSkip(string phrase)
        //{
        //    if (string.IsNullOrWhiteSpace(phrase)) return true;
        //    var trimmed = phrase.Trim();

        //    // Too short or only punctuation
        //    if (trimmed.Length < 1 || trimmed.All(ch => char.IsPunctuation(ch) || char.IsWhiteSpace(ch)))
        //        return true;

        //    // Duplicate of last
        //    // if (string.Equals(trimmed, _lastSent, StringComparison.Ordinal))
        //    if (trimmed == _lastSent) return true; // KEEP but combine with Fix 3
        //    //return true;

        //    return false;
        //}

        private Task _inflightTask = Task.CompletedTask;

        private string SliceTail(string s, int keep) =>
            s.Length <= keep ? s : s.Substring(s.Length - keep, keep);



        //    private async Task<BookingNLUResult> ExecutePostAsync(
        //string context,
        //string[] allowedInspectionTypes,
        //string tz,
        //CancellationTokenSource localCts)
        //    {
        //        try
        //        {
        //            var prompt = BuildPrompt(allowedInspectionTypes, DateTime.Now, tz)
        //                       + $" \nPhrase: \"{context}\"";

        //            var payload = new
        //            {
        //                model = Model,
        //                prompt,
        //                options = new
        //                {
        //                    temperature = 0.15,
        //                    top_p = 0.9,
        //                    num_predict = 160,
        //                    seed = 42,
        //                    keep_alive = "10m"
        //                },
        //                format = "json",
        //                stream = false
        //            };

        //            var json = JsonSerializer.Serialize(payload);

        //            using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
        //            //using (var res = await _http.PostAsync(_endpoint, content, localCts.Token))
        //            using (var res = await _http.PostAsync(_endpoint, content))
        //            {
        //                res.EnsureSuccessStatusCode();

        //                var responseBody = await res.Content.ReadAsStringAsync();

        //                using (var doc = JsonDocument.Parse(responseBody))
        //                {
        //                    if (!doc.RootElement.TryGetProperty("response", out var respProp))
        //                        return null;

        //                    var responseStr = respProp.GetString();
        //                    if (string.IsNullOrWhiteSpace(responseStr))
        //                        return null;

        //                    var cleaned = responseStr.Trim().Trim('`', '\n', '\r', ' ');

        //                    try
        //                    {
        //                        return JsonSerializer.Deserialize<BookingNLUResult>(cleaned, _jsonOpts);
        //                    }
        //                    catch
        //                    {
        //                        return null;
        //                    }
        //                }
        //            }
        //        }
        //        catch (OperationCanceledException)
        //        {
        //            return null; // expected, safe
        //        }
        //        catch (WebException)
        //        {
        //            return null; // swallowed safely
        //        }
        //        catch
        //        {
        //            return null;
        //        }
        //    }

        //    private async Task<BookingNLUResult> ExecutePostAsync(
        //string context,
        //string[] allowedInspectionTypes,
        //string tz,
        //int budgetMs)
        //    {
        //        try
        //        {
        //            var prompt = BuildPrompt(allowedInspectionTypes, DateTime.Now, tz)
        //                       + $" \nPhrase: \"{context}\"";

        //            var payload = new
        //            {
        //                model = Model,
        //                prompt,
        //                options = new
        //                {
        //                    temperature = 0.15,
        //                    top_p = 0.9,
        //                    num_predict = 160,
        //                    seed = 42,
        //                    keep_alive = "10m"
        //                },
        //                format = "json",
        //                stream = false
        //            };

        //            var json = JsonSerializer.Serialize(payload);

        //            using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
        //            {
        //                // 🚫 IMPORTANT: DO NOT PASS ANY CANCELLATION TOKEN HERE
        //                var sendTask = _http.PostAsync(_endpoint, content);

        //                // Soft timeout — avoids HttpWebRequest abort logic and CT races
        //                var timeoutTask = Task.Delay(budgetMs);

        //                var winner = await Task.WhenAny(sendTask, timeoutTask).ConfigureAwait(false);

        //                // Late response => ignore (live UX should stay responsive)
        //                if (winner == timeoutTask)
        //                    return null;

        //                using (var res = await sendTask.ConfigureAwait(false))
        //                {
        //                    res.EnsureSuccessStatusCode();

        //                    var responseBody = await res.Content.ReadAsStringAsync().ConfigureAwait(false);

        //                    using (var doc = JsonDocument.Parse(responseBody))
        //                    {
        //                        if (!doc.RootElement.TryGetProperty("response", out var respProp))
        //                            return null;

        //                        var responseStr = respProp.GetString();
        //                        if (string.IsNullOrWhiteSpace(responseStr))
        //                            return null;

        //                        var cleaned = responseStr.Trim().Trim('`', '\n', '\r', ' ');

        //                        try
        //                        {
        //                            return JsonSerializer.Deserialize<BookingNLUResult>(cleaned, _jsonOpts);
        //                        }
        //                        catch
        //                        {
        //                            return null;
        //                        }
        //                    }
        //                }
        //            }
        //        }
        //        catch
        //        {
        //            // Any HTTP, JSON, or transport exceptions are swallowed for live use
        //            return null;
        //        }
        //    }



        private async Task<BookingNLUResult> ExecutePostAsync(string context, CallerIDClient.Domain domain, string tz, int budgetMs)
        {
            try
            {
                var prompt = BuildPrompt(domain)
                           + $" \nPhrase: \"{context}\"";
                // update to more safe according to copilot
                // --- Payload for /api/generate ---
                //var genPayload = new
                //{
                //    model = Model,
                //    prompt,
                //    options = new
                //    {
                //        temperature = 0.15,
                //        top_p = 0.9,
                //        num_predict = 160,
                //        seed = 42,
                //        keep_alive = "10m"
                //    },
                //    format = "json",
                //    stream = false
                //};

                var genPayload = new
                {
                    model = Model,
                    prompt = prompt,
                    options = new { temperature = 0.1, top_p = 0.9, num_predict = 200 },
                    stream = false
                };

                // --- Build endpoint robustly (accept base or full path) ---
                var genEndpoint = BuildEndpoint(_endpoint, chat: false);

                // --- Send with soft timeout (no CT → avoids HttpWebRequest abort path) ---
                var genJson = JsonSerializer.Serialize(genPayload);
                var genContent = new StringContent(genJson, Encoding.UTF8, "application/json");
                try
                {
                    System.Diagnostics. Debug.WriteLine($"[NLU] Olama POST {genEndpoint}");
                    var sendTask = _http.PostAsync(genEndpoint, genContent);
                    var timeoutTask = Task.Delay(budgetMs);
                    var winner = await Task.WhenAny(sendTask, timeoutTask).ConfigureAwait(false);

                    if (winner == timeoutTask)
                        return null; // too slow for live UX

                    using (var res = await sendTask.ConfigureAwait(false))
                    {
                        var body = await res.Content.ReadAsStringAsync().ConfigureAwait(false);

                        System.Diagnostics. Debug.WriteLine($"[NLU] Olama {genEndpoint} → {(int)res.StatusCode} {res.ReasonPhrase}");
                        if (!res.IsSuccessStatusCode)
                        {
                            System.Diagnostics. Debug.WriteLine($"[NLU] Olama Response body (generate): {body}");

                            // ---- One-time fallback: try /api/chat if we hit 404 on generate ----
                            if (res.StatusCode == HttpStatusCode.NotFound)
                            {
                                var chatEndpoint = BuildEndpoint(_endpoint, chat: true);
                                System.Diagnostics. Debug.WriteLine($"[NLU] Olama Fallback POST {chatEndpoint}");

                                var chatPayload = new
                                {
                                    model = Model,
                                    messages = new object[]
                                    {
                        new { role = "system", content = "Return ONLY JSON (no prose, no markdown)." },
                        new { role = "user", content = prompt }
                            },
                                    options = new
                                    {
                                        temperature = 0.15,
                                        top_p = 0.9,
                                        num_predict = 160,
                                        seed = 42,
                                        keep_alive = "10m"
                                    },
                                    stream = false
                                };

                                var chatJson = JsonSerializer.Serialize(chatPayload);
                                var chatContent = new StringContent(chatJson, Encoding.UTF8, "application/json");
                                try
                                {
                                    var chatSend = _http.PostAsync(chatEndpoint, chatContent);
                                    var chatWinner = await Task.WhenAny(chatSend, Task.Delay(budgetMs)).ConfigureAwait(false);
                                    if (chatWinner != chatSend)
                                        return null;

                                    using (var chatRes = await chatSend.ConfigureAwait(false))
                                    {
                                        var chatBody = await chatRes.Content.ReadAsStringAsync().ConfigureAwait(false);
                                        (App.Current as App).KeepLogFile($"[NLU] Olama {chatEndpoint} → {(int)chatRes.StatusCode} {chatRes.ReasonPhrase}");
                                        if (!chatRes.IsSuccessStatusCode)
                                        {

                                            (App.Current as App).KeepLogFile($"[NLU] Olama Response body (chat): {chatBody}");
                                            return null;
                                        }

                                        return ParseOllamaBody(chatBody);
                                    }
                                }
                                finally
                                {
                                    chatContent.Dispose();
                                }
                            }

                            // Non-404 failure: return null (keeps UI responsive)
                            return null;
                        }

                        // Success path for /api/generate
                        return ParseOllamaBody(body);
                    }
                }
                finally
                {
                    genContent.Dispose();
                }
            }
            catch
            {
                // For live UX, swallow and surface as null
                return null;
            }
        }


        private BookingNLUResult ParseOllamaBody(string responseBody)
        {
            
            using (var doc = JsonDocument.Parse(responseBody))
            {
                // 1️⃣ Find content for /generate OR /chat
                string responseString = null;

                if (doc.RootElement.TryGetProperty("response", out var resp))
                    responseString = resp.GetString();

                if (responseString == null &&
                    doc.RootElement.TryGetProperty("message", out var msg) &&
                    msg.TryGetProperty("content", out var contentNode))
                    responseString = contentNode.GetString();

                if (String.IsNullOrWhiteSpace(responseString))
                    return null;

                // 2️⃣ Clean raw output
                var cleaned = responseString.Trim().Trim('`', '\n', '\r', ' ');

                // 3️⃣ Convert JSON → dictionary
                Dictionary<string, string> dict;
                try
                {
                    dict = JsonSerializer.Deserialize<Dictionary<string, string>>(cleaned);
                }
                catch
                {
                    return null;
                }

                // 4️⃣ Map dictionary → BookingNLUResult
                var result = new BookingNLUResult();

                // ENTITIES
                result.entities.customer_name = dict.ContainsKey("customer_name") ? dict["customer_name"] : "";
                result.entities.vehicle_plate = dict.ContainsKey("vehicle_plate") ? dict["vehicle_plate"] : "";
                result.entities.vehicle_make = dict.ContainsKey("vehicle_make") ? dict["vehicle_make"] : "";
                result.entities.vehicle_model = dict.ContainsKey("vehicle_model") ? dict["vehicle_model"] : "";
                result.entities.inspection_type = dict.ContainsKey("inspection_type") ? dict["inspection_type"] : "";
                result.entities.vehicle_type = "";  // optional, leave blank unless XML defines it

                // INTENT
                result.entities.result_intent = dict.ContainsKey("result_intent") ? dict["result_intent"] : "" ;

                // BOOKING DATE/TIME → requested_time
                string bd = dict.ContainsKey("booking_date") ? dict["booking_date"] : "";
                string bt = dict.ContainsKey("booking_time") ? dict["booking_time"] : "" ;

                if (!string.IsNullOrWhiteSpace(bd) || !string.IsNullOrWhiteSpace(bt))
                    result.requested_time.iso_start = $"{bd}T{bt}";

                return result;
            }
        }

        // keep the parser for reference
        // Small parser helper (keeps ExecutePostAsync tidy)
        //private BookingNLUResult ParseOllamaBody(string responseBody)
        //{
        //    using (var doc = JsonDocument.Parse(responseBody))
        //    {
        //        if (!doc.RootElement.TryGetProperty("response", out var respProp))
        //            return null;

        //        var responseStr = respProp.GetString();
        //        if (string.IsNullOrWhiteSpace(responseStr))
        //            return null;
        //        var cleaned = responseStr.Trim().Trim('`', '\n', '\r', ' ');

        //        Dictionary<string, string> dict;

        //        try
        //        {
        //            dict = JsonSerializer.Deserialize<Dictionary<string, string>>(cleaned);
        //        }
        //        catch
        //        {
        //            return null;
        //        }

        //        return new BookingNLUResult
        //        {
        //            CustomerName = dict.GetValueOrDefault("customer_name", ""),
        //            VehiclePlate = dict.GetValueOrDefault("vehicle_plate", ""),
        //            VehicleMake = dict.GetValueOrDefault("vehicle_make", ""),
        //            VehicleModel = dict.GetValueOrDefault("vehicle_model", ""),
        //            InspectionType = dict.GetValueOrDefault("inspection_type", ""),
        //            AppointmentDate = dict.GetValueOrDefault("booking_date", ""),
        //            AppointmentTime = dict.GetValueOrDefault("booking_time", ""),
        //            Intent = dict.GetValueOrDefault("result_intent", "")
        //        };
        //        //var cleaned = responseStr.Trim().Trim('`', '\n', '\r', ' ');
        //        //try
        //        //{
        //        //    return JsonSerializer.Deserialize<BookingNLUResult>(cleaned, _jsonOpts);
        //        //}
        //        //catch
        //        //{
        //        //    return null;
        //        //}
        //    }
        //}





        public async Task<BookingNLUResult> ClassifyAsync(string phrase, CallerIDClient.Domain domain, int defaultBudgetMs = 1200, CancellationToken externalCt = default)
        {
            if (ShouldSkip(phrase))
                return null;

            string context = phrase;
            _lastSent = context;

            // ====== Swap CTS safely ======
            CancellationTokenSource localCts;
            CancellationTokenSource prevCts = null;

            lock (_lock)
            {
                prevCts = _inflightCts;

                var newCts = CancellationTokenSource.CreateLinkedTokenSource(externalCt);
                newCts.CancelAfter(TimeSpan.FromMilliseconds(defaultBudgetMs));

                _inflightCts = newCts;
                localCts = newCts;
            }

            // Cancel previous
            prevCts?.Cancel();

            // SAFELY swallow the previous task’s cancellation / WebException
            var previousTask = _inflightTask;
            _ = previousTask.ContinueWith(t =>
            {
                var _ = t.Exception; // swallow
            }, TaskContinuationOptions.OnlyOnFaulted);

            // Build the prompt & start a NEW in-flight task
            _inflightTask = ExecutePostAsync(context, domain, "", defaultBudgetMs);

            // Return the new task’s result
            return await (_inflightTask as Task<BookingNLUResult>).ConfigureAwait(false);
        }






        private string BuildEndpoint(string baseOrFull, bool chat = false)
        {
            // Accept either a base like "http://localhost:11434" or a full path like ".../api/generate"
            var s = (baseOrFull ?? "").Trim();
            if (string.IsNullOrEmpty(s))
                s = "http://localhost:11434";

            // If caller already passed a full path, honor it
            if (s.Contains("/api/"))
                return s;

            // Otherwise, append the correct path
            var root = s.TrimEnd('/');
            return root + (chat ? "/api/chat" : "/api/generate");
        }


        public Task<BookingNLUResult> ClassifyFinalAsync(
            string phrase,
            CallerIDClient.Domain domain,
            string tz = "+02:00",
            int defaultBudgetMs = 2200,
            CancellationToken ct = default)
        {
            var prevModel = Model;
            Model = FinalModel;
            try
            {
                return ClassifyAsync(phrase, domain,  defaultBudgetMs, ct);
            }
            finally
            {
                Model = prevModel;
            }
        }
    }
}
