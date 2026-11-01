using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace CallerIDClient
{
    public static class KteoDomainLoader
    {
        public static Domain Load(string productsPath, string domainxml = "")
        {
            var productsXML = XDocument.Load(productsPath);





            var domain = new Domain();

            // Load inspections
            foreach (var x in productsXML.Descendants("Product"))
            {
                var aliasString = (string)x.Attribute("Alias") ?? "";
                var aliasList = aliasString
                    .Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => s.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();


                //var prod = new ProductDef();
                //prod.Id = (int)x.Attribute("id");
                //prod.Alias = aliasString;      // keep original if other code uses it
                //prod.Description = (string)x.Attribute("Description");
                //prod.Price = double.TryParse((string)x.Attribute("Price"),out var p)? p: 0;
                //prod.Vat = double.TryParse((string)x.Attribute("Vat"), out var p) ? p : 0;
                //prod.Discount = double.TryParse((string)x.Attribute("Discount"), out var p) ? p : 0;
                //prod.Barcode = (string)x.Attribute("Barcode");

                double p = 0;
                domain.Products.Add(new ProductDef()
                {
                    Id = (int)x.Attribute("id"),
                    Alias = aliasString,          // keep original if other code uses it
                    Description = (string)x.Attribute("Description"),
                    Price = double.TryParse((string)x.Attribute("Price"), out p) ? p : 0,
                    Vat = double.TryParse((string)x.Attribute("Discount"), out p) ? p : 0,
                    Discount = double.TryParse((string)x.Attribute("Discount"), out p) ? p : 0,
                    Barcode = (string)x.Attribute("Barcode")
                });
            }

            if (!string.IsNullOrEmpty(domainxml))
            {
                var domainXML = XDocument.Load(domainxml) ?? null;
                // Load fields
                foreach (var f in domainXML.Descendants("Field"))
                {
                    domain.Fields.Add(new FieldDef()
                    {
                        Name = (string)f.Attribute("Name"),
                        Required = ((string)f.Attribute("Required"))?.ToLower(),
                        Type = (string)f.Attribute("Type"),
                        Condition = (string)f.Attribute("Condition")
                    });
                }

                // Load results
                foreach (var r in domainXML.Descendants("Result"))
                {
                    domain.Results.Add(new ResultDef()
                    {
                        ID = (int)r.Attribute("ID"),
                        Description = (string)r.Attribute("Description"),
                        Alias = (string)r.Attribute("Alias")
                    });
                }

                foreach (var acr in domainXML.Root.Element("Acronyms")?.Elements("Acronym") ?? Enumerable.Empty<XElement>())
                {
                    var entry = new AcronymEntry
                    {
                        Word = (string)acr.Attribute("Word") ?? ""
                    };

                    foreach (var ali in acr.Elements("Alias"))
                        entry.Aliases.Add((string)ali);

                    domain.Acronyms.Add(entry);
                }



                // Load Normalizations (Aliases/Normalize)
                var normSection = domainXML.Root.Element("Aliases");
                if (normSection != null)
                {
                    domain.Normalizations = normSection
                        .Elements("Normalize")
                        .Where(x => x.Attribute("Input") != null && x.Attribute("Output") != null)
                        .ToDictionary(
                            x => GreekText.Normalize((string)x.Attribute("Input")),
                            x => ((string)x.Attribute("Output"))?.Trim() ?? string.Empty,
                            StringComparer.OrdinalIgnoreCase
                        );
                }
                else
                {
                    domain.Normalizations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }

                // Load StopWords (optional XML section)
                var stopWordsElement = domainXML.Root.Element("StopWords");
                if (stopWordsElement != null)
                {
                    domain.StopWords = stopWordsElement
                        .Elements("Word")
                        .Select(x => GreekText.Normalize(((string)x).Trim()))
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                }
                else
                {
                    domain.StopWords = new List<string>();
                }

            }

            return domain;
        }




        //public static bool AddAlias(string xmlPath, int inspectionId, string alias)
        //{
        //    if (string.IsNullOrWhiteSpace(xmlPath)) return false;
        //    if (string.IsNullOrWhiteSpace(alias)) return false;

        //    // Normalize the incoming alias
        //    var normalized = alias.Trim();

        //    // Load XML
        //    var xml = XDocument.Load(xmlPath);

        //    var inspections = xml.Root?.Element("Inspections");
        //    if (inspections == null) return false;

        //    var node = inspections.Elements("Inspection")
        //                          .FirstOrDefault(x => (int?)x.Attribute("id") == inspectionId);
        //    if (node == null) return false;

        //    // Get current aliases (pipe-delimited)
        //    var current = (string)node.Attribute("Alias") ?? string.Empty;
        //    var list = SplitAliases(current);

        //    // Check if it already exists (case-insensitive)
        //    if (list.Any(a => string.Equals(a, normalized, StringComparison.OrdinalIgnoreCase)))
        //        return false;

        //    list.Add(normalized);

        //    // Write back, pipe-delimited, preserving a clean, trimmed order (optional: sort)
        //    var updated = MergeAliases(list);
        //    node.SetAttributeValue("Alias", updated);

        //    // Save
        //    xml.Save(xmlPath);
        //    return true;
        //}

        /// <summary>
        /// (Optional) Add multiple aliases in one call; returns how many were added.
        /// </summary>
        //public static int AddAliases(string xmlPath, int inspectionId, IEnumerable<string> aliases)
        //{
        //    if (aliases == null) return 0;
        //    int added = 0;
        //    foreach (var a in aliases)
        //    {
        //        if (AddAlias(xmlPath, inspectionId, a))
        //            added++;
        //    }
        //    return added;
        //}

        /// <summary>
        /// Re-loads the domain from the xml (handy right after AddAlias).
        /// </summary>
        public static Domain Reload(string productsPath, string domainPath) => Load(productsPath, domainPath);

        // ===== helpers =====

        //private static List<string> SplitAliases(string aliasPipeDelimited)
        //{
        //    if (string.IsNullOrWhiteSpace(aliasPipeDelimited)) return new List<string>();
        //    return aliasPipeDelimited
        //        .Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)
        //        .Select(a => (a ?? string.Empty).Trim())
        //        .Where(a => a.Length > 0)
        //        .Distinct(StringComparer.OrdinalIgnoreCase)
        //        .ToList();
        //}

        //private static string MergeAliases(IEnumerable<string> aliases)
        //{
        //    return string.Join("|",
        //        (aliases ?? Enumerable.Empty<string>())
        //            .Select(a => (a ?? string.Empty).Trim())
        //            .Where(a => a.Length > 0)
        //            .Distinct(StringComparer.OrdinalIgnoreCase));
        //}

        private static List<string> SplitAliases(string aliasDelimited)
        {
            if (string.IsNullOrWhiteSpace(aliasDelimited)) return new List<string>();
            return aliasDelimited
                .Split(new[] { '\n', '|', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(a => (a ?? string.Empty).Trim())
                .Where(a => a.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string MergeAliases(IEnumerable<string> aliases)
        {
            // keep stored form as newline-delimited for readability
            return string.Join("\n",
                (aliases ?? Enumerable.Empty<string>())
                .Select(a => (a ?? string.Empty).Trim())
                .Where(a => a.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase));
        }


    }
}
