using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace CallerIDExtensions
{
    /// <MetaDataID>{d9b31200-fa06-457b-958e-f9d8f0053be7}</MetaDataID>
    public interface ICallerIDPlugin
    {

        Task<CallerData> GetCallerID(string phoneNumber);

        string ShowSettings(System.Windows.Window owner, string settingsJson);

        void Initialize(string settingsJson);

        bool CreateEvent(Window ownerWindow, DateTime dateTime, ref string identity, string contactName, CallerData callerData, ref string eventID, ref DateTime actualDate);
        Task<bool> DeleteEvent(int eventID);

        string GetSettingsProperty(string key);


        
    }

    /// <MetaDataID>{21b176fd-ce6f-4710-bb51-e1dd48b572d0}</MetaDataID>
    public class CallerData
    {
        public DataTable CallerDataTable { get; set; }

        public string CallerDataUrl { get; set; }

        public string CallerPhoneNumber { get; set; }
        public string CallerInfoText { get; set; }


        //public Dictionary<string, string> AdditionalData { get; set; } = new Dictionary<string, string>();
        public string Identity { get; set; }
        public string TaskDateText { get; set; }
        public string Description { get; set; }
        public string Type { get; set; }

        public object Tag { get; set; }
    }
}
