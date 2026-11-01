using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json; // Install via NuGet: Newtonsoft.Json


namespace CallerIDClient
{



    public class DatabaseConfig
    {
        public string SQLServer { get; set; }
        public string SQLServerUserName { get; set; }
        public string SQLServerPassword { get; set; }
        public string SqlDatabaseName { get; set; }
        public string SqlSchemaName { get; set; }

        public string WebIp { get; set; }

        public DateTime ExpiryDate { get; set; }

        public class CloudDatabaseApiClient
        {
            private readonly HttpClient _httpClient;

            public CloudDatabaseApiClient(HttpClient httpClient = null)
            {
                _httpClient = httpClient ?? new HttpClient();
            }

            public async Task<DatabaseConfig> GetDatabaseConfigAsync(string baseUrl, string deviceID, string appID)
            {
                // Build the request URL with query parameters
                string url = $"{baseUrl}/ArionAppActivation/CloudDatabaseConfig?deviceID={deviceID}&appID={appID}";

                // Call the API
                HttpResponseMessage response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                // Read JSON
                string json = await response.Content.ReadAsStringAsync();

                // Deserialize into DatabaseConfig
                DatabaseConfig config = JsonConvert.DeserializeObject<DatabaseConfig>(json);

                return config;
            }
        }

    }

}