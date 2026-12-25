using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using System.Xml.Linq;

namespace CallCRM_Data
{
    public class CallCRMConfigurationWriter
    {
        private readonly BlobClient _blob;

        public CallCRMConfigurationWriter(string connectionString)
        {
            _blob = new BlobClient(
                connectionString,
                "callcrm",
                "clients/callcrm_azure_config.xml");
        }

        public async Task SaveImportMappingsAsync(
            string entityType,
            string profileName,
            Dictionary<string, string> mappings)
        {
            if (string.IsNullOrWhiteSpace(entityType))
                throw new ArgumentException(
                    "Entity type is required.");

            if (string.IsNullOrWhiteSpace(profileName))
                throw new ArgumentException(
                    "Profile name is required.");

            // Download the latest XML and its ETag.
            var download = await _blob.DownloadContentAsync();

            var etag = download.Value.Details.ETag;

            using var xmlStream = download.Value.Content.ToStream();

            var xml = XDocument.Load(xmlStream, LoadOptions.PreserveWhitespace);

            var root = xml.Root
                ?? throw new InvalidOperationException(
                    "Invalid configuration XML.");

            // Find or create DataImport.
            var dataImport = root.Element("DataImport");

            if (dataImport == null)
            {
                dataImport = new XElement("DataImport");
                root.Add(dataImport);
            }

            // Find the requested import profile.
            var configuration = dataImport
                .Elements("Configuration")
                .FirstOrDefault(x =>
                    (string?)x.Attribute("Type") == entityType &&
                    (string?)x.Attribute("Name") == profileName);

            if (configuration == null)
            {
                configuration = new XElement(
                    "Configuration",
                    new XAttribute("Type", entityType),
                    new XAttribute("Name", profileName));

                dataImport.Add(configuration);
            }

            // Remove only the old mappings.
            configuration.Elements("Mapping").Remove();

            // Save the mappings selected by the user.
            foreach (var mapping in mappings)
            {
                if (string.IsNullOrWhiteSpace(mapping.Key) ||
                    string.IsNullOrWhiteSpace(mapping.Value))
                    continue;

                configuration.Add(
                    new XElement(
                        "Mapping",
                        new XAttribute("Property", mapping.Key),
                        new XAttribute("Column", mapping.Value)));
            }

            // Upload the modified XML.
            using var stream = new MemoryStream();

            xml.Save(stream);
            stream.Position = 0;

            await _blob.UploadAsync(
                stream,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders
                    {
                        ContentType = "application/xml"
                    },
                    Conditions = new BlobRequestConditions
                    {
                        IfMatch = etag
                    }
                });
        }
    }
}