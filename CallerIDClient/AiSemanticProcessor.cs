using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace CallerIDClient
{
    public static class AiSemanticProcessor
    {
        private static readonly HttpClient _http = new HttpClient();

        private static XDocument GeneralDoc = XDocument.Load("https://asfameazure.blob.core.windows.net/applications/CallCRM/KTEO/kteo_general.xml");

        /// <summary>
        /// Produces canonical suggestions for an unknown (nonsense) word
        /// based on Azure OpenAI semantic reasoning + the domain XML.
        /// The UI dialog will show these suggestions to the agent.
        /// </summary>
        /// 
        public static async Task<string[]> GetCanonicalSuggestionsAsync(string unknownWord, string contextSentence, Domain domain)
        {
            try
            {
                // Build domain summary to help the AI reason
                var domainJson = new
                {
                    inspections = domain.Inspections?.ConvertAll(i => new
                    {
                        id = i.Id,
                        description = i.Description,
                        aliases = i.Aliases
                    }),
                    normalizations = domain.Normalizations,     // input→output map
                    acronyms = domain.Acronyms                  // word→aliases
                };

                var sysPrompt = GeneralDoc.Root?.Element("NonsenseWords").Attribute("Prompt").Value;

       

                var userPrompt = new
                {
                    unknown = unknownWord,
                    context = contextSentence,
                    domain = domainJson
                };

                var payload = new
                {
                    messages = new object[]
                    {
                        new { role = "system", content = sysPrompt },
                        new { role = "user", content = JsonConvert.SerializeObject(userPrompt) }
                    },
                    max_tokens = 128,
                    temperature = 0.2

                };

                // Azure OpenAI endpoint
                string url = $"{AzureAIConfig.Endpoint}openai/deployments/{AzureAIConfig.DeploymentName}/chat/completions?api-version={AzureAIConfig.ApiVersion}";

                var req = new HttpRequestMessage(HttpMethod.Post, url);
                req.Headers.Add("api-key", AzureAIConfig.ApiKey);
                req.Content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");

                var res = await _http.SendAsync(req).ConfigureAwait(false);
                var json = await res.Content.ReadAsStringAsync().ConfigureAwait(false);

                dynamic parsed = JsonConvert.DeserializeObject(json);
                string content = parsed?.choices?[0]?.message?.content;
                if (string.IsNullOrWhiteSpace(content))
                    return new string[0];

                // Strip code fences if present
                content = content.Trim().Trim('`').Trim();

                var obj = JObject.Parse(content);
                var arr = obj["suggestions"] as JArray;
                if (arr == null) return new string[0];

                // Collect raw suggestions
                var rawList = new System.Collections.Generic.List<string>();
                foreach (var item in arr)
                {
                    var s = (item?.ToString() ?? "").Trim();
                    if (s.Length > 0) rawList.Add(s);
                }

                // Deduplicate (case-insensitive), preserve order
                var finalList = rawList
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                // In case the AI returned nothing valid
                if (finalList.Count == 0)
                    finalList.Add(unknownWord);

                // Return final deduped list
                return finalList.ToArray();
            }
            catch
            {
                // In failure: fallback – return unknown word so UI still works
                return new[] { unknownWord };
            }
        }

        private static int? TryGetInt(JObject obj, string name)
        {
            var t = obj[name];
            if (t != null && t.Type == JTokenType.Integer)
                return t.ToObject<int>();
            return null;
        }


        // Add this helper inside AiSemanticProcessor (top-level of the class)
        private static bool TryExtractStrictJson(string content, out string json)
        {
            json = null;
            if (string.IsNullOrWhiteSpace(content)) return false;

            // remove common fence artifacts
            var s = content.Trim().Trim('`').Trim();
            int start = s.IndexOf('{');
            int end = s.LastIndexOf('}');
            if (start < 0 || end < start) return false;

            json = s.Substring(start, end - start + 1);
            return true;
        }



    }





}