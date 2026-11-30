using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Xml;
using System.Xml.Linq;

public static class KteoXmlSync
{
    /// <summary>
    /// Loads xml from a SAS URL and returns (xml, etag).
    /// SAS must grant Read (r).
    /// </summary>
    public static XDocument LoadWithEtag(Uri sasUri, out ETag etag)
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

        var blob = new BlobClient(sasUri);

        // Download to memory
        using (var ms = new MemoryStream())
        {
            var resp = blob.DownloadTo(ms);
            var props = blob.GetProperties();
            etag = props.Value.ETag;

            ms.Position = 0;
            using (var reader = XmlReader.Create(ms, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore }))
            {
                return XDocument.Load(reader, LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo);
            }
        }
    }

    /// <summary>
    /// Adds/ensures a Normalize entry exists under KTEO/Aliases.
    /// This only modifies the in-memory XDocument.
    /// </summary>
    public static void AddNormalization(XDocument xml, string input, string output)
    {
        if (xml?.Root == null) throw new InvalidOperationException("XML root not found.");
        var aliases = xml.Root.Element("Aliases");
        if (aliases == null)
        {
            aliases = new XElement("Aliases");
            xml.Root.Add(aliases);
        }

        string inKey = CanonKey(input);
        string outKey = CanonKey(output);

        bool exists = aliases.Elements("Normalize")
            .Any(x =>
            {
                var i = ((string)x.Attribute("Input") ?? "").Trim();
                var o = ((string)x.Attribute("Output") ?? "").Trim();
                return string.Equals(CanonKey(i), inKey, StringComparison.Ordinal) &&
                       string.Equals(CanonKey(o), outKey, StringComparison.Ordinal);
            });

        if (!exists)
        {
            aliases.Add(new XElement("Normalize",
                new XAttribute("Input", input?.Trim() ?? ""),
                new XAttribute("Output", output?.Trim() ?? "")));
        }
    }

    /// <summary>
    /// Try uploading with If-Match = original ETag. Returns true if succeeded; false if a 412 occurred.
    /// SAS must grant Write (w) and Create (c).
    /// </summary>
    public static bool TryUploadWithIfMatch(XDocument xml, Uri sasUri, ETag originalEtag)
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        var blob = new BlobClient(sasUri);

        using (var ms = new MemoryStream())
        using (var xw = XmlWriter.Create(ms, new XmlWriterSettings
        {
            Encoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            Indent = true,
            NewLineOnAttributes = false
        }))
        {
            xml.Save(xw);
            xw.Flush();
            ms.Position = 0;

            try
            {
                var opts = new BlobUploadOptions
                {
                    Conditions = new BlobRequestConditions { IfMatch = originalEtag }
                };
                blob.Upload(ms, opts);
                return true;
            }
            catch (RequestFailedException ex) when (ex.Status == 412) // Precondition Failed
            {
                // Someone else changed the blob
                return false;
            }
        }
    }

    /// <summary>
    /// Full upload with optimistic concurrency and merge on conflict.
    /// If 412, reloads latest, merges, and retries up to maxRetries.
    /// Returns the new final ETag from the server.
    /// </summary>
    public static ETag UploadWithMergeLoop(XDocument myEditedXml, Uri sasUri, ETag baseEtag, int maxRetries = 3)
    {
        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            if (TryUploadWithIfMatch(myEditedXml, sasUri, baseEtag))
            {
                // Success: get new ETag
                var props = new BlobClient(sasUri).GetProperties();
                return props.Value.ETag;
            }

            // 412: Reload latest and merge
            var latest = LoadWithEtag(sasUri, out var newEtag);
            var merged = MergeKteo(latest, myEditedXml); // latest-first merge

            // Set for next attempt
            myEditedXml = merged;
            baseEtag = newEtag;
        }

        throw new InvalidOperationException("Failed to upload after merge attempts. Please retry later.");
    }

    /// <summary>
    /// Merge latestXml (server) with myXml (local edits).
    /// Strategy:
    /// - Inspections: union per Inspection by id → merge inner <Aliases>/<Alias> (distinct, case-insensitive)
    /// - Aliases (Normalize): union by (Input, Output), case-insensitive
    /// - Fields/Results/Makes/Types: union by value/ID (conservative; adjust if you prefer latest-wins)
    /// </summary>
    public static XDocument MergeKteo(XDocument latestXml, XDocument myXml)
    {
        if (latestXml?.Root == null || myXml?.Root == null)
            throw new InvalidOperationException("Cannot merge null or invalid XML.");

        // Clone latest → result
        var result = new XDocument(latestXml);

        // --- Merge <Aliases>/<Normalize> ---
        MergeNormalizations(result.Root, myXml.Root);

        // --- Merge <Inspections> (per id) aliases ---
        MergeInspections(result.Root, myXml.Root);

        // --- Merge <Makes> and <Types> (union strings) ---
        MergeValueList(result.Root, myXml.Root, "Makes", "Make");
        MergeValueList(result.Root, myXml.Root, "Types", "Type");

        // --- Merge <Fields> and <Results> conservatively ---
        MergeFields(result.Root, myXml.Root);
        MergeResults(result.Root, myXml.Root);

        return result;
    }

    // ---------- helpers ----------

    private static string CanonKey(string s) => (s ?? "").Trim().ToLowerInvariant();

    private static void MergeNormalizations(XElement latestRoot, XElement myRoot)
    {
        var latestAliases = latestRoot.Element("Aliases");
        if (latestAliases == null)
        {
            latestAliases = new XElement("Aliases");
            latestRoot.Add(latestAliases);
        }

        var mine = myRoot.Element("Aliases");
        if (mine == null) return;

        var set = new HashSet<string>(StringComparer.Ordinal);

        foreach (var n in latestAliases.Elements("Normalize"))
        {
            var k = CanonKey(((string)n.Attribute("Input")) + "=>" + ((string)n.Attribute("Output")));
            set.Add(k);
        }

        foreach (var n in mine.Elements("Normalize"))
        {
            var i = (string)n.Attribute("Input");
            var o = (string)n.Attribute("Output");
            var k = CanonKey(i + "=>" + o);
            if (!set.Contains(k))
            {
                latestAliases.Add(new XElement("Normalize",
                    new XAttribute("Input", i ?? ""),
                    new XAttribute("Output", o ?? "")));
                set.Add(k);
            }
        }
    }

    public static void AddInspectionAlias(XDocument xml, int inspectionId, string aliasText)
    {
        if (xml?.Root == null)
            throw new InvalidOperationException("Invalid XML: missing root element <KTEO>.");

        var inspections = xml.Root.Element("Inspections");
        if (inspections == null)
            throw new InvalidOperationException("Invalid XML: missing <Inspections> section.");

        // Find the inspection node by its id attribute
        var insp = inspections.Elements("Inspection")
            .FirstOrDefault(x => (int?)x.Attribute("id") == inspectionId);

        if (insp == null)
            throw new InvalidOperationException($"Cannot find <Inspection id=\"{inspectionId}\"> in XML.");

        // Ensure <Aliases> exists
        var aliasesNode = insp.Element("Aliases");
        if (aliasesNode == null)
        {
            aliasesNode = new XElement("Aliases");
            insp.Add(aliasesNode);
        }

        // Normalize and dedupe
        string aliasCanon = (aliasText ?? "").Trim().ToLowerInvariant();
        bool exists = aliasesNode.Elements("Alias")
            .Any(a => ((a.Value ?? "").Trim().ToLowerInvariant()) == aliasCanon);

        if (!exists && !string.IsNullOrWhiteSpace(aliasText))
            aliasesNode.Add(new XElement("Alias", aliasText.Trim()));
    }

    private static void MergeInspections(XElement latestRoot, XElement myRoot)
    {
        var latestIns = latestRoot.Element("Inspections");
        if (latestIns == null)
        {
            latestIns = new XElement("Inspections");
            latestRoot.Add(latestIns);
        }

        var myIns = myRoot.Element("Inspections");
        if (myIns == null) return;

        // Index latest by id
        var byId = latestIns.Elements("Inspection")
            .ToDictionary(x => (string)x.Attribute("id") ?? "", x => x);

        foreach (var mine in myIns.Elements("Inspection"))
        {
            var id = (string)mine.Attribute("id") ?? "";
            if (!byId.TryGetValue(id, out var tgt))
            {
                // new inspection: add whole node
                latestIns.Add(new XElement(mine));
                continue;
            }

            // Merge <Aliases>/<Alias> inside the inspection
            var tgtAliases = tgt.Element("Aliases");
            var myAliases = mine.Element("Aliases");

            if (myAliases == null) continue;

            if (tgtAliases == null)
            {
                tgtAliases = new XElement("Aliases");
                tgt.Add(tgtAliases);
            }

            var set = new HashSet<string>(tgtAliases.Elements("Alias").Select(a => CanonKey(a.Value)), StringComparer.Ordinal);

            foreach (var a in myAliases.Elements("Alias"))
            {
                var key = CanonKey(a.Value);
                if (!set.Contains(key))
                {
                    tgtAliases.Add(new XElement("Alias", a.Value));
                    set.Add(key);
                }
            }

            // Optionally, you can also merge attributes like Description if empty on latest etc.
        }
    }

    private static void MergeValueList(XElement latestRoot, XElement myRoot, string listName, string itemName)
    {
        var tgt = latestRoot.Element(listName);
        var src = myRoot.Element(listName);
        if (src == null) return;
        if (tgt == null)
        {
            latestRoot.Add(new XElement(listName, src.Elements(itemName).Select(e => new XElement(itemName, e.Value))));
            return;
        }

        var set = new HashSet<string>(tgt.Elements(itemName).Select(e => CanonKey(e.Value)), StringComparer.Ordinal);
        foreach (var e in src.Elements(itemName))
        {
            var k = CanonKey(e.Value);
            if (!set.Contains(k))
            {
                tgt.Add(new XElement(itemName, e.Value));
                set.Add(k);
            }
        }
    }

    private static void MergeFields(XElement latestRoot, XElement myRoot)
    {
        var tgt = latestRoot.Element("Fields");
        var src = myRoot.Element("Fields");
        if (src == null) return;
        if (tgt == null)
        {
            latestRoot.Add(new XElement("Fields", src.Elements("Field").Select(f => new XElement(f))));
            return;
        }

        // Union by Name; keep latest attributes if exist
        var map = tgt.Elements("Field").ToDictionary(f => CanonKey((string)f.Attribute("Name")), f => f);
        foreach (var f in src.Elements("Field"))
        {
            var name = CanonKey((string)f.Attribute("Name"));
            if (!map.ContainsKey(name))
            {
                tgt.Add(new XElement(f));
            }
        }
    }

    private static void MergeResults(XElement latestRoot, XElement myRoot)
    {
        var tgt = latestRoot.Element("Results");
        var src = myRoot.Element("Results");
        if (src == null) return;
        if (tgt == null)
        {
            latestRoot.Add(new XElement("Results", src.Elements("Result").Select(r => new XElement(r))));
            return;
        }

        // Union by ID
        var map = tgt.Elements("Result").ToDictionary(r => CanonKey((string)r.Attribute("ID")), r => r);
        foreach (var r in src.Elements("Result"))
        {
            var id = CanonKey((string)r.Attribute("ID"));
            if (!map.ContainsKey(id))
            {
                tgt.Add(new XElement(r));
            }
        }
    }
}