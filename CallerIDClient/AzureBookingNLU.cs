using CallerIDClient;
using Microsoft.Identity.Client.NativeInterop;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace RealtimeBooking
{
    public sealed class AzureBookingNLU
    {
        private readonly string _endpoint;
        private readonly string _apiKey;
        private readonly string _deployment;
        private static readonly JsonSerializerOptions _json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        private readonly string _apiVersion;

        public AzureBookingNLU(string endpoint, string apiKey, string deploymentName, string apiVersion)
        {
            if (string.IsNullOrWhiteSpace(endpoint)) throw new ArgumentNullException(nameof(endpoint));
            if (string.IsNullOrWhiteSpace(apiKey)) throw new ArgumentNullException(nameof(apiKey));
            if (string.IsNullOrWhiteSpace(deploymentName)) throw new ArgumentNullException(nameof(deploymentName));

            _endpoint = endpoint.TrimEnd('/');
            _apiKey = apiKey;
            _deployment = deploymentName;
            _apiVersion = string.IsNullOrWhiteSpace(apiVersion) ? "2024-10-01-preview" : apiVersion;

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        }

        static XDocument aiDoc = XDocument.Load("https://asfameazure.blob.core.windows.net/applications/CallCRM/ai.xml");

        private static string BuildPrompt(string type = "Classification")
        {
            string tt = aiDoc.Descendants("Prompts").Elements(type).Attributes("Prompt").FirstOrDefault()?.Value;
            //(App.Current as App).KeepLogFile("[PROMPT]\r\n" + tt);
            return tt;



            //            // Optional domain context (keeps your idea of passing inspections/fields)
            //            var inspections = string.Join(", ",
            //                domain?.Inspections?.Select(i =>
            //                    (i.Aliases != null && i.Aliases.Count > 0)
            //                    ? $"{i.Description} (aliases: {string.Join(" ", i.Aliases)})"
            //                    : $"{i.Description}") ?? Enumerable.Empty<string>());

            //            var fields = string.Join("\n",
            //                domain?.Fields?.Select(f =>
            //                    $"- {f.Name} (required:{f.Required}, type:{f.Type}, cond:{f.Condition})") ?? Enumerable.Empty<string>());

            //            // System message (Pipeline A, strict, phrase-free, with daypart)
            //            return $@"
            //                        You are an NLU engine for live phone conversations.
            //                        Extract only semantic intent, topic relevance, temporal meaning, and entities.
            //                        NEVER propose, guess, or compute appointment times or schedules. The application handles all calendar rules, working hours, and slot selection.

            //                        Interpret meaning in any language, including informal or fragmented speech. 
            //                        Do NOT rely on keywords. Base all decisions on semantic intent only.

            //                        -------------------------
            //                        TOPIC RELEVANCE
            //                        -------------------------
            //                        ""useful""   – advances inspection or scheduling workflow: intent, timing, negotiation, rescheduling.  
            //                        ""generic""  – greetings, politeness, neutral fillers.  
            //                        ""offtopic"" – irrelevant content.
            //                        Treat any discussion involving appointments, availability, timing,
            //                        inspection, readiness, acceptance, or negotiation as “useful”.
            //                        -------------------------
            //                        INTENT STAGE
            //                        -------------------------
            //                        Choose one:
            //                        ""none""               – no scheduling meaning.  
            //                        ""emerging""           – moves the conversation toward scheduling.  
            //                        ""active""             – asks to book, requests availability, or specifies a desired day/time range.  
            //                        ""reschedule_request"" – rejects a proposed time/day or requests an alternative.  
            //                        ""confirmation""        – explicitly accepts a proposed appointment.

            //                        booking_intent = true only if the user expresses desire to schedule.  
            //                        booking_confirmed = true only if a specific offered slot is clearly accepted.  

            //                        A speaker expresses “confirmation” when they clearly agree, approve,
            //                        accept, or positively acknowledge the proposed appointment or plan.
            //                        This includes any natural-language expression of acceptance, regardless 
            //                        of the language or specific words used.

            //                        Do NOT infer or choose any appointment time.

            //                        -------------------------
            //                        TEMPORAL MEANING
            //                        -------------------------
            //                        Extract ONLY what is explicitly spoken:
            //                        • Specific date/weekday → set requested_time.iso_start with date (no hour unless spoken).  
            //                        • Explicit hour → include hour in iso_start.  
            //                        • General time-of-day (morning/noon/afternoon) → fill only ""daypart"".  
            //                        • Vague or incomplete → leave iso_start null.  
            //                        Never guess or create times.

            //                        -------------------------
            //                        ENTITIES
            //                        -------------------------
            //                        Extract only if clearly stated: customer_name, vehicle_plate, vehicle_make, vehicle_model, vehicle_type, inspection_type.

            //                        -------------------------
            //                        STRICT JSON OUTPUT ONLY
            //                        -------------------------
            //                        {{
            //                          ""intent_stage"": """",
            //                          ""booking_intent"": false,
            //                          ""booking_confirmed"": false,
            //                          ""decline_proposal"": false,
            //                          ""reschedule_request"": false,
            //                          ""earlier_request"": false,
            //                          ""later_request"": false,
            //                          ""polarity"": """",
            //                          ""requested_time"": {{ ""iso_start"": null }},
            //                          ""daypart"": """",
            //                          ""topic_relevance"": ""useful"" | ""generic"" | ""offtopic"",
            //                          ""entities"": {{
            //                            ""customer_name"": """",
            //                            ""vehicle_plate"": """",
            //                            ""vehicle_make"": """",
            //                            ""vehicle_model"": """",
            //                            ""inspection_type"": """",
            //                            ""vehicle_type"": """"
            //                          }}
            //                        }}
            //";
        }


        private static ConversationIntent MapConversationIntent(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            JObject obj = JObject.Parse(json);




            return new ConversationIntent

            {

                Domain = (string)obj["domain"],
                Intent = (string)obj["intent"],
                Polarity = (string)obj["polarity"],
                Confidence = (int?)(obj["confidence"]) ?? 0,
                Weekday = obj["weekday"]?.ToString(),
                RelativePeriod = obj["relative_period"]?.ToString(),
                Duration = obj["duration"]?.ToString(),
                Date = obj["date"]?.ToString(),
                Time = obj["time"]?.ToString()

            };


            //// Remove backticks if model returned ```json ... ```
            //string s = json.Trim().Trim('`').Trim();

            //int start = s.IndexOf('{');
            //int end = s.LastIndexOf('}');
            //if (start < 0 || end < start)
            //    return null;

            //string core = s.Substring(start, end - start + 1);

            //JObject obj = JObject.Parse(core);

            //var result = new ConversationIntent();

            //// STRING FIELDS (C# 7.3: no nullables)
            //result.intent_stage = (string)(obj["intent_stage"] ?? "none");
            //result.polarity = (string)(obj["polarity"] ?? "neutral");

            //result.daypart = (string)(obj["daypart"] ?? "");
            //result.topic_relevance = (string)(obj["topic_relevance"] ?? "offtopic");

            //// BOOL FIELDS
            //result.booking_intent = obj["booking_intent"] != null ? (bool)obj["booking_intent"] : false;
            //result.booking_confirmed = obj["booking_confirmed"] != null ? (bool)obj["booking_confirmed"] : false;
            //result.decline_proposal = obj["decline_proposal"] != null ? (bool)obj["decline_proposal"] : false;
            //result.reschedule_request = obj["reschedule_request"] != null ? (bool)obj["reschedule_request"] : false;
            //result.earlier_request = obj["earlier_request"] != null ? (bool)obj["earlier_request"] : false;
            //result.later_request = obj["later_request"] != null ? (bool)obj["later_request"] : false;

            //// requested_time
            //if (result.requested_time == null)
            //    result.requested_time = new RequestedTime();

            //JToken rt = obj["requested_time"];
            //if (rt != null)
            //{
            //    result.requested_time.iso_start = (string)(rt["iso_start"] ?? null);
            //    //result.requested_time.iso_end = (string)(rt["iso_end"] ?? null);
            //}

            //// entities
            //if (result.entities == null)
            //    result.entities = new Entities();

            //JToken ent = obj["entities"];
            //if (ent != null)
            //{
            //    result.entities.customer_name = (string)(ent["customer_name"] ?? "");
            //    result.entities.vehicle_plate = (string)(ent["vehicle_plate"] ?? "");
            //    result.entities.vehicle_type = (string)(ent["vehicle_type"] ?? "");
            //    result.entities.vehicle_make = (string)(ent["vehicle_make"] ?? "");
            //    result.entities.vehicle_model = (string)(ent["vehicle_model"] ?? "");
            //    result.entities.inspection_type = (string)(ent["inspection_type"] ?? "");
            //}

            //return result;
        }


        public async Task<DateIntent> GetProductAsync(string phrase, int defaultBudgetMs = 1200, CancellationToken externalCt = default)
        {

            string prompt = BuildPrompt("Product");

            var content = await ExecutePromptAsync(prompt, phrase);

            return MapDateIntent(content);
        }


        public async Task<DateIntent> GetDateAsync(string phrase, int defaultBudgetMs = 1200, CancellationToken externalCt = default)
        {

            string prompt = BuildPrompt("Date").Replace("{CURRENT_DATETIME}", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            
            var content = await ExecutePromptAsync(prompt, phrase);

            return MapDateIntent(content);
        }



        private static DateIntent MapDateIntent(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            string s = json.Trim().Trim('`').Trim();

            int start = s.IndexOf('{');
            int end = s.LastIndexOf('}');

            if (start < 0 || end < start)
                return null;

            string core = s.Substring(start, end - start + 1);

            JObject obj = JObject.Parse(core);

            return new DateIntent
            {
                Weekday = (string)obj["weekday"],
                Date = (string)obj["date"],
                Time = (string)obj["time"],
                Daypart = (string)obj["daypart"],
                RelativeDate = (string)obj["relative_date"]
            };
        }
        //public Task<ProductIntent> GetProductAsync(...);
        //public Task<ProductIntent> GetProductAsync(...);


        private async Task<string> ExecutePromptAsync(string systemPrompt, string userText, int defaultBudgetMs = 5000, CancellationToken externalCt = default)
        {
            if (string.IsNullOrWhiteSpace(userText))
                return null;
            var sw = Stopwatch.StartNew();
            CancellationTokenSource cts = null;

            try
            {
                cts = CancellationTokenSource.CreateLinkedTokenSource(externalCt);
                cts.CancelAfter(defaultBudgetMs);

                string url = $"{_endpoint}/openai/deployments/{_deployment}/chat/completions?api-version={_apiVersion}";

                var payloadObj = new JObject
                {
                    ["model"] = _deployment,
                    ["temperature"] = 0.2,
                    ["max_tokens"] = 256,
                    ["stream"] = false,

                    ["messages"] = new JArray
            {
                new JObject
                {
                    ["role"] = "system",
                    ["content"] = systemPrompt
                },

                new JObject
                {
                    ["role"] = "user",
                    ["content"] = userText
                }
            }
                };

                string payload = payloadObj.ToString();

                var req = (HttpWebRequest)WebRequest.Create(url);

                req.Method = "POST";
                req.Headers.Add("api-key", _apiKey);
                req.ContentType = "application/json";
                req.Timeout = defaultBudgetMs;

                using (var rs = await req.GetRequestStreamAsync())
                {
                    var bytes = Encoding.UTF8.GetBytes(payload);

                    await rs.WriteAsync(bytes, 0, bytes.Length);
                }

                using (var resp = (HttpWebResponse)await req.GetResponseAsync())
                using (var stream = resp.GetResponseStream())
                using (var reader = new StreamReader(stream))
                {
                    string json = await reader.ReadToEndAsync();

                    var root = JObject.Parse(json);
                    (App.Current as App).KeepLogFile($"[AI] End {sw.ElapsedMilliseconds}ms");
                    return root["choices"]?[0]?["message"]?["content"]?.ToString();
                }

            }
            catch
            {
                (App.Current as App).KeepLogFile($"[AI] catch error {sw.ElapsedMilliseconds}ms");
                return null;
            }
            finally
            {
                (App.Current as App).KeepLogFile($"[AI] finally {sw.ElapsedMilliseconds}ms");
                cts?.Dispose();
            }
        }




        public async Task<ConversationIntent> ClassifyAsync(string phrase, string type = "Classification", int defaultBudgetMs = 5000, CancellationToken externalCt = default)
        {
            if (string.IsNullOrWhiteSpace(phrase))
                return null;
            
            string prompt = BuildPrompt(type).Replace("{CURRENT_DATETIME}", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));

            var content = await ExecutePromptAsync(prompt, phrase);

            return MapConversationIntent(content);

            //if (domain == null)
            //    return null;

            //CancellationTokenSource cts = null;

            //try
            //{
            //    cts = CancellationTokenSource.CreateLinkedTokenSource(externalCt);
            //    cts.CancelAfter(defaultBudgetMs);

            //    // SYSTEM PROMPT (Pipeline A)
            //    string systemPrompt = BuildPrompt(type);

            //    // USER MESSAGE = μόνο το sliding-window text
            //    string userText = phrase;

            //    string url = $"{_endpoint}/openai/deployments/{_deployment}/chat/completions?api-version={_apiVersion}";

            //    // Payload
            //    var payloadObj = new JObject
            //    {
            //        ["model"] = _deployment,
            //        ["temperature"] = 0.2,
            //        ["max_tokens"] = 256,
            //        ["stream"] = false,
            //        ["messages"] = new JArray
            //{
            //    new JObject { ["role"] = "system", ["content"] = systemPrompt },
            //    new JObject { ["role"] = "user"  , ["content"] = userText }
            //}
            //    };

            //    string payload = payloadObj.ToString();

            //    // HTTP request
            //    var req = (HttpWebRequest)WebRequest.Create(url);
            //    req.Method = "POST";
            //    req.Headers.Add("api-key", _apiKey);
            //    req.ContentType = "application/json";
            //    req.Timeout = defaultBudgetMs;
            //    (App.Current as App).KeepLogFile("[DATE] Before GetRequestStreamAsync");
            //    using (var rs = await req.GetRequestStreamAsync())
            //    {
            //        var bytes = Encoding.UTF8.GetBytes(payload);
            //        (App.Current as App).KeepLogFile("[DATE] Got RequestStream");
            //        await rs.WriteAsync(bytes, 0, bytes.Length);
            //        (App.Current as App).KeepLogFile("[DATE] Payload Written");
            //    }

            //    using (var resp = (HttpWebResponse)await req.GetResponseAsync())
            //    using (var stream = resp.GetResponseStream())
            //    using (var reader = new StreamReader(stream))
            //    {
            //        string json = await reader.ReadToEndAsync();
            //        var root = JObject.Parse(json);

            //        var content = root["choices"]?[0]?["message"]?["content"]?.ToString();
            //        if (string.IsNullOrWhiteSpace(content))
            //            return null;

            //        // Map from STRICT JSON to BookingNLUResult
            //        return MapFromJson(content);
            //    }
            //}
            //catch
            //{
            //    return null;
            //}
            //finally
            //{
            //    cts?.Dispose();
            //}
        }



        public Task<ConversationIntent> ClassifyFinalAsync(
            string phrase,
            Domain domain,

            int defaultBudgetMs = 5000,
            CancellationToken ct = default)
            => ClassifyAsync(phrase, "Classification", defaultBudgetMs, ct);
    }
}