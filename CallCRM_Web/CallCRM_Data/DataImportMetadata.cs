using System;
using System.Collections.Generic;
using System.Linq;

namespace CallCRM_Data
{
    public class DataImportMetadata
    {
        public string ImportTypeName { get; set; } = string.Empty;

        public string? TypeAssemblyQualifiedName { get; set; }

        public List<PropertyColumnMappingData> TypeProperties
        { get; set; } = new();

        public List<PropertyColumnMappingData> DynamicProperties
        { get; set; } = new();

        public DateTime LastModified { get; set; } = DateTime.UtcNow;

        public List<PropertyColumnMappingData> Properties =>
            TypeProperties
                .Concat(DynamicProperties)
                .ToList();
    }
}