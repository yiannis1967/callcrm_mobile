using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDClient
{
    public class Domain
    {
        public List<InspectionDef> Inspections { get; set; } = new List<InspectionDef>();
        public List<FieldDef> Fields { get; set; } = new List<FieldDef>();
        public List<ResultDef> Results { get; set; } = new List<ResultDef>();
        public List<AcronymEntry> Acronyms { get; set; } = new List<AcronymEntry>();
        public Dictionary<string, string> Normalizations { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<string> StopWords { get; set; } = new List<string>();
        public List<ProductDef> Products { get; set; } = new List<ProductDef>();

    }

    public class ProductDef
    {
        public int Id { get; set; }
        public string Alias { get; set; }
        public string Description { get; set; }

        public double? Price { get; set; }
        public double? Vat { get; set; }
        public double? Discount { get; set; }
        public string Barcode { get; set; }
    }

    public class InspectionDef
    {
        public int Id { get; set; }
        public string Alias { get; set; }
        public List<string> Aliases { get; set; } = new List<string>();
        public string Description { get; set; }
    }

    public class FieldDef
    {
        public string Name { get; set; }
        public string Required { get; set; }  // "true", "false", "conditional"
        public string Condition { get; set; } // e.g. "Result=2"
        public string Type { get; set; } // text, date, time, choice
    }

    public class ResultDef
    {
        public int ID { get; set; }
        public string Description { get; set; }
        public string Alias { get; set; }
    }

    public class AcronymEntry
    {
        public string Word { get; set; }
        public List<string> Aliases { get; set; } = new List<string>();
    }
}
