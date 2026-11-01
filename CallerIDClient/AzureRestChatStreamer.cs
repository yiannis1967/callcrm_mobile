using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

public sealed class AzureRestChatStreamer : ILlmStreamer
{
    private readonly string _endpoint;
    private readonly string _apiKey;
    private readonly string _deployment;
    private readonly string _apiVersion;

    public AzureRestChatStreamer(string endpoint, string apiKey, string deployment, string apiVersion)
    {
        _endpoint = endpoint?.TrimEnd('/') ?? throw new ArgumentNullException(nameof(endpoint));
        _apiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));
        _deployment = deployment ?? throw new ArgumentNullException(nameof(deployment));
        _apiVersion = string.IsNullOrWhiteSpace(apiVersion) ? "2024-10-01-preview" : apiVersion;
    }

    public async Task StreamAsync(string userText, Action<string> onDelta, CancellationToken ct)
    {
        var url = $"{_endpoint}/openai/deployments/{_deployment}/chat/completions?api-version={_apiVersion}";

        // JSON payload για Chat Completions + streaming (SSE)
        var payload = new JObject
        {
            ["stream"] = true,
            ["temperature"] = 0.3,
            ["messages"] = new JArray
            {
                new JObject { ["role"] = "system", ["content"] = "Απαντάς σύντομα/ευγενικά στα Ελληνικά." },
                new JObject { ["role"] = "user",   ["content"] = userText ?? string.Empty }
            }
        }.ToString();

        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Method = "POST";
        req.Headers.Add("api-key", _apiKey);
        req.ContentType = "application/json";
        req.Timeout = 100000; // προσαρμόσιμο

        // Προτείνω TLS 1.2+
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

        // Στέλνουμε το payload
        using (var requestStream = await req.GetRequestStreamAsync())
        {
            var bytes = Encoding.UTF8.GetBytes(payload);
            await requestStream.WriteAsync(bytes, 0, bytes.Length);
        }

        // Παίρνουμε response και κάνουμε SSE parsing
        using (var resp = (HttpWebResponse)await req.GetResponseAsync())
        using (var stream = resp.GetResponseStream())
        using (var reader = new StreamReader(stream, Encoding.UTF8))
        {
            while (!reader.EndOfStream && !ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync();
                if (line == null) continue;

                // Μόνο οι γραμμές που αρχίζουν με "data: " έχουν payload
                if (!line.StartsWith("data: ")) continue;

                var jsonText = line.Substring("data: ".Length).Trim();

                if (jsonText == "[DONE]") break;

                try
                {
                    // Παράδειγμα event (σύμφωνα με OpenAI/Azure SSE schema):
                    // { "choices":[{"delta":{"content":"..."}}], ... }
                    var obj = JObject.Parse(jsonText);
                    var delta = obj["choices"]?[0]?["delta"]?["content"]?.ToString();

                    if (!string.IsNullOrEmpty(delta))
                        onDelta?.Invoke(delta);
                }
                catch
                {
                    // Αγνόησε κακοσχηματισμένα κομμάτια χωρίς να σπάει το stream
                }
            }
        }
    }

    // Helper factory για ανάγνωση από App.config
    public static AzureRestChatStreamer FromConfig()
    {
        string Get(string key) => System.Configuration.ConfigurationManager.AppSettings[key];
        return new AzureRestChatStreamer(
            Get("AzureOpenAI:Endpoint"),
            Get("AzureOpenAI:ApiKey"),
            Get("AzureOpenAI:Deployment"),
            Get("AzureOpenAI:ApiVersion")
        );
    }
}