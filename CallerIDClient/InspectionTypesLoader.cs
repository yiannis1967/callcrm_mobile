using System.IO;
using System.Linq;
using System.Text.Json;

namespace RealtimeBooking
{
    public static class InspectionTypesLoader
    {
        public static string[] LoadFromJson(string path)
        {
            // JSON παράδειγμα: { "inspection_types": ["KTEO","BodyCheck","OilChange"] }
            var json = File.ReadAllText(path);
            using (var doc = JsonDocument.Parse(json))
            {
                var arr = doc.RootElement.GetProperty("inspection_types").EnumerateArray();
                return arr.Select(x => x.GetString()).Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
            }
        }
    }
}
