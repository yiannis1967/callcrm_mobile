using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public interface ILlmStreamer
{
    Task StreamAsync(string userText, Action<string> onDelta, CancellationToken ct);
}

public sealed class AzureOpenAiStreamer : ILlmStreamer
{
    private readonly string _endpoint;
    private readonly string _apiKey;
    private readonly string _deployment;

    public AzureOpenAiStreamer(string endpoint, string apiKey, string deployment)
    {
        _endpoint = endpoint.TrimEnd('/');
        _apiKey = apiKey;
        _deployment = deployment;
    }

    public async Task StreamAsync(string userText, Action<string> onDelta, CancellationToken ct)
    {
        var url =
            $"{_endpoint}/openai/deployments/{_deployment}/chat/completions?api-version=2024-10-01-preview";

        var payload =
            "{ \"stream\": true, \"messages\": [" +
            "{ \"role\": \"system\", \"content\": \"Απαντάς σύντομα/ευγενικά στα Ελληνικά.\" }," +
            "{ \"role\": \"user\", \"content\": \"" + Escape(userText) + "\" }" +
            "]}";

        var request = (HttpWebRequest)WebRequest.Create(url);
        request.Method = "POST";
        request.Headers.Add("api-key", _apiKey);
        request.ContentType = "application/json";
        request.Timeout = 100000;

        using (var reqStream = await request.GetRequestStreamAsync())
        {
            var bytes = Encoding.UTF8.GetBytes(payload);
            await reqStream.WriteAsync(bytes, 0, bytes.Length, ct);
        }

        using (var response = (HttpWebResponse)await request.GetResponseAsync())
        using (var stream = response.GetResponseStream())
        using (var reader = new StreamReader(stream))
        {
            while (!reader.EndOfStream && !ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync();

                // Streaming SSE line format: "data: {JSON}"
                if (line != null && line.StartsWith("data: "))
                {
                    var json = line.Substring(6);

                    if (json == "[DONE]")
                        break;

                    // Very simple JSON extraction for delta tokens
                    var idx = json.IndexOf("\"content\":");
                    if (idx > 0)
                    {
                        var start = json.IndexOf('"', idx + 10) + 1;
                        var end = json.IndexOf('"', start);
                        if (end > start)
                        {
                            var delta = json.Substring(start, end - start);
                            onDelta(delta);
                        }
                    }
                }
            }
        }
    }

    private static string Escape(string s)
    {
        return s?.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}