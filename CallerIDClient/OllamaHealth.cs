using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDClient
{
    using System;
    using System.Net.Http;
    using System.Threading.Tasks;

        public static class OllamaHealth
        {
            private static readonly Uri Root = new Uri("http://127.0.0.1:11434/");
            public static async Task<bool> IsAliveAsync(int timeoutSeconds = 2)
            {
                try
                {
                    using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(timeoutSeconds) })
                    using (var resp = await http.GetAsync(Root).ConfigureAwait(false))
                    {
                        var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        return resp.IsSuccessStatusCode &&
                               body.IndexOf("ollama is running", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
                catch
                {
                    return false;
                }
            }
        }
}
