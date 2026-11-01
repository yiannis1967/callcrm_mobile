using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Recognizers.Text.DateTime;

public class CallDataExtractor
{
    // Regex for structured data
    private readonly Regex plateRegex = new Regex(@"\b([A-Z]{2,3}\s?\d{4})\b", RegexOptions.IgnoreCase);

    // State
    public string ExtractedDate { get; private set; }
    public string ExtractedTime { get; private set; }
    public string ExtractedPlate { get; private set; }
    public string ExtractedInspectionType { get; private set; }

    private HashSet<string> allowedInspectionTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public bool IsComplete =>
        !string.IsNullOrEmpty(ExtractedDate) &&
        !string.IsNullOrEmpty(ExtractedPlate) &&
        !string.IsNullOrEmpty(ExtractedInspectionType);

    public void LoadInspectionTypes(string xmlPath)
    {
        var doc = XDocument.Load(xmlPath);
        allowedInspectionTypes = doc.Descendants("Inspection")
                                    .Select(x => x.Value.Trim())
                                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public void ProcessSentence(string sentence, string culture = "el-GR")
    {
        if (string.IsNullOrWhiteSpace(sentence)) return;

        // Plate
        if (ExtractedPlate == null)
        {
            var plateMatch = plateRegex.Match(sentence);
            if (plateMatch.Success)
                ExtractedPlate = plateMatch.Value.ToUpper();
        }

        // Inspection type
        if (ExtractedInspectionType == null)
        {
            foreach (var type in allowedInspectionTypes)
            {
                if (sentence.IndexOf(type, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ExtractedInspectionType = type;
                    break;
                }
            }
        }

        // Date/Time using Microsoft Recognizers
        var results = DateTimeRecognizer.RecognizeDateTime(sentence, culture);
        if (results.Count > 0)
        {
            var resolution = results[0].Resolution;
            if (resolution.ContainsKey("values"))
            {
                var values = resolution["values"] as List<Dictionary<string, string>>;
                if (values.Count > 0)
                {
                    if (ExtractedDate == null && values[0].ContainsKey("value"))
                        ExtractedDate = values[0]["value"]; // ISO date
                    if (ExtractedTime == null && values[0].ContainsKey("time"))
                        ExtractedTime = values[0]["time"];
                }
            }
        }
    }

    public string GetSummary()
    {
        return $"Date: {ExtractedDate} {ExtractedTime}, Plate: {ExtractedPlate}, Inspection: {ExtractedInspectionType}";
    }

    // Add this method to the CallDataExtractor class
    public string[] GetAllowedInspectionTypes()
    {
        // If allowedInspectionTypes is a HashSet<string> as in the signatures, return its contents as an array.
        return allowedInspectionTypes?.ToArray() ?? Array.Empty<string>();
    }
}