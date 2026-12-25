using System.Collections.Generic;
using System.Xml.Serialization;

namespace CallCRM_Data
{
    [XmlRoot("CallCRMConfiguration")]
    public class CallCRMConfiguration
    {
        [XmlAttribute]
        public string Version { get; set; } = "1.0";

        [XmlElement("Database")]
        public DatabaseConfiguration Database { get; set; } = new();

        [XmlElement("DataImport")]
        public DataImportConfiguration DataImport { get; set; } = new();
    }

    public class DatabaseConfiguration
    {
        [XmlAttribute]
        public string Server { get; set; } = "";

        [XmlAttribute("Database")]
        public string Database { get; set; } = "";

        [XmlAttribute]
        public string Schema { get; set; } = "dbo";

        [XmlAttribute]
        public string User { get; set; } = "";

        [XmlAttribute]
        public string Password { get; set; } = "";

        [XmlAttribute]
        public bool Encrypt { get; set; } = true;

        [XmlAttribute]
        public bool TrustServerCertificate { get; set; } = true;
    }

    public class DataImportConfiguration
    {
        [XmlElement("Configuration")]
        public List<ImportConfiguration> Configurations { get; set; } = new();
    }

    public class ImportConfiguration
    {
        [XmlAttribute]
        public string Type { get; set; } = "";

        [XmlAttribute]
        public string Name { get; set; } = "Default";

        [XmlElement("Mapping")]
        public List<ImportFieldMapping> Mappings { get; set; } = new();
    }

    public class ImportFieldMapping
    {
        [XmlAttribute]
        public string Property { get; set; } = "";

        [XmlAttribute]
        public string Column { get; set; } = "";
    }
}