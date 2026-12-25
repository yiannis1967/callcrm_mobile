using System.Xml.Serialization;

namespace CallCRM_Data
{
    public class CallCRMConfigurationService
    {
        private readonly HttpClient _httpClient;

        public CallCRMConfigurationService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<CallCRMConfiguration> LoadAsync(string url, CancellationToken cancellationToken = default)
        {
            using var stream = await _httpClient.GetStreamAsync(url, cancellationToken);

            var serializer = new XmlSerializer(typeof(CallCRMConfiguration));
            var configuration = serializer.Deserialize(stream) as CallCRMConfiguration;

            if (configuration == null)
                throw new InvalidOperationException("Invalid CallCRM XML configuration.");

            if (string.IsNullOrWhiteSpace(configuration.Database.Server) || string.IsNullOrWhiteSpace(configuration.Database.Database))
            {
                throw new InvalidOperationException("Database configuration is incomplete.");
            }

            return configuration;
        }
    }
}