


using CallCRM_Maui;
//#if WINDOWS
//using NAudio.CoreAudioApi;
//#endif
using SipPhones;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Xml.Linq;
using SipPhones.Interop;


namespace CallCRM_Maui
{
    /// <MetaDataID>{dc1174d1-ff28-45e8-b26b-a45c8f2c6377}</MetaDataID>
    public class SipClientSettings : ISipSettings
    {


        static SipClientSettings _Current;
        public static SipClientSettings Current
        {
            get
            {
                if (_Current == null)
                    _Current = new SipClientSettings();
                return _Current;
            }
        }




        public ObservableCollection<Microsoft.Graph.Models.Calendar> Calendars { get; set; } = new ObservableCollection<Microsoft.Graph.Models.Calendar>();






        public SipClientSettings()
        {

            Codec = new Codec();
            
            

            var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
            if (appRegkey != null)
            {
                string json = appRegkey.GetValue("Codecs") as string;

                if (!string.IsNullOrWhiteSpace(json))
                {
                    //List<Codec> listco = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Codec>>(json);

                    Codecs = new ObservableCollection<Codec>(Newtonsoft.Json.JsonConvert.DeserializeObject<List<Codec>>(json));
                    foreach (var codec in Codecs)
                        codec.SipClientSettings = this;

                }
            }



        }




        //Microsoft.Graph.Models.Calendar _Calendar;
        public Microsoft.Graph.Models.Calendar Calendar
        {
            get
            {
                return Calendars.FirstOrDefault(x => x.Id == CalendarID);
                //try
                //{
                //    var calendar = Calendars.Where(x => x.Id == CalendarID).FirstOrDefault();

                //    Console.WriteLine(Object.ReferenceEquals(_Calendar, calendar));

                //    if (_Calendar != calendar)
                //    {
                //        _Calendar = calendar;

                //    }


                //}
                //catch (Exception error)
                //{


                //}
                //return _Calendar;
            }
            set
            {
                App.KeepLogFile($"Calendar setter: {(value == null ? "NULL" : value.Name)}");
                if (string.IsNullOrEmpty(value?.Id))
                    return;
                CalendarID = value?.Id;
            }
        }


        public string CalendarID
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("CalendarID") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("CalendarID", value);
            }
        }

        public string PluginSettings
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("PluginSettings") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("PluginSettings", value);
            }
        }



        public string TCPPort
        {
            get
            {
                string port = "";
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    port = "";
                else
                    port = appRegkey.GetValue("TCPPort") as string;
                if (string.IsNullOrWhiteSpace(port))
                    port = "5018";
                return port;

            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("TCPPort", value);
            }
        }





        public string GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            var ip = host.AddressList.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
            return ip?.ToString() ?? "No IPv4 address found.";
        }


        string _IPLocalServerForCalls = null;
        public string IPLocalServerForCalls
        {
            get
            {
                //MessageBox.Show("IPLocalServerForCalls getter called");

                if (ItIsServer)
                {
                    lock (this)
                    {

                        //MessageBox.Show("It is server 1");

                        if (_IPLocalServerForCalls == null)
                        {
                            //MessageBox.Show("It is server 2");
                            _IPLocalServerForCalls = "http://" + GetLocalIPAddress() + ":" + TCPPort + "/";

                        }
                    }
                    //MessageBox.Show($"_IPLocalServerForCalls = {_IPLocalServerForCalls}");
                    if (!_IPLocalServerForCalls.Contains("http://"))
                    {
                        _IPLocalServerForCalls = "http://" + _IPLocalServerForCalls + ":" + TCPPort + "/";
                    }
                    return _IPLocalServerForCalls;
                }
                //MessageBox.Show("It is server 4");
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                //MessageBox.Show("It is server 5");
                if (appRegkey == null)
                {
                    //MessageBox.Show("It is server 6");
                    _IPLocalServerForCalls = $"http://localhost:{TCPPort}/";
                }
                else
                {
                    //MessageBox.Show("It is server 7");
                    _IPLocalServerForCalls = appRegkey.GetValue("IPLocalServerForCalls") as string;
                    if (_IPLocalServerForCalls != null)
                    {
                        if (!_IPLocalServerForCalls.Contains("http://"))
                        {
                            //MessageBox.Show("It is server 7.5");
                            _IPLocalServerForCalls = "http://" + _IPLocalServerForCalls + ":" + TCPPort + "/";
                        }
                    }
                }
                //MessageBox.Show("It is server 8");
                return _IPLocalServerForCalls ?? $"http://localhost:{TCPPort}/";
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                lock (this)
                    _IPLocalServerForCalls = value;
                appRegkey.SetValue("IPLocalServerForCalls", value);
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IPLocalServerForCalls)));
            }
        }


        public string AuthneticationID
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("AuthneticationID") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("AuthneticationID", value);
            }
        }


        public bool PJSipPhone
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return false;
                else
                {
                    object ret = appRegkey.GetValue("PJSipPhone");
                    if (ret?.ToString() == true.ToString())
                        return true;
                    //else
                    //    return false;
                }
                return true;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("PJSipPhone", value.ToString());
            }
        }

        public string SipUsername
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("SipUsername") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("SipUsername", value);
            }
        }



        public int pbxListeningPort
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return 0;
                else
                {
                    var portValue = appRegkey.GetValue("pbxListeningPort");
                    if (portValue == null)
                        return 0;
                    int port = (int)portValue;
                    if ((int)portValue != 0)
                        return (int)portValue;
                    else
                        return 0;
                    //return appRegkey.GetValue("pbxListeningPort") as uint;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("pbxListeningPort", value);
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(pbxListeningPort)));
            }
        }



        public string Password
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("Password") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("Password", value);
            }
        }



        public string CallerIDServer
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return string.Format($"http://{IPLocalServerForCalls}:{TCPPort}/");
                else
                {
                    var server = appRegkey.GetValue("CallerIDServer") as string;

                    if (string.IsNullOrWhiteSpace(server))
                        return string.Format($"http://localhost:{TCPPort}/");
                    else
                        return server;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("CallerIDServer", value);
            }
        }

        public string SipServer
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("SipServer") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("SipServer", value);
            }
        }


        Dictionary<string, DataImportMetadata> _DataImportMetadata;

        public DataImportMetadata GetDataImportMetadata(string name)
        {
            if (_DataImportMetadata == null)
            {

                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    _DataImportMetadata = new Dictionary<string, DataImportMetadata>();
                else
                {
                    string json = appRegkey.GetValue("DataImportMetadata") as string;

                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        _DataImportMetadata = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, DataImportMetadata>>(json);
                    }
                    else
                        _DataImportMetadata = new Dictionary<string, DataImportMetadata>();
                }
                DataImportMetadata dataImportMetadata = null;
                _DataImportMetadata.TryGetValue(name, out dataImportMetadata);
                return dataImportMetadata;
            }

            //'_DataImportMetadata = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, DataImportMetadata>>(json)'
            //threw an exception of type 'Newtonsoft.Json.JsonSerializationException'


            if (_DataImportMetadata.ContainsKey(name))
                return _DataImportMetadata[name];
            else
                return null;

        }
        public void SetDataImportMetadata(string name, DataImportMetadata dataImportMetadata)
        {
            string json = null;
            AppRegistryKey appRegkey = null;
            if (_DataImportMetadata == null)
            {

                appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    _DataImportMetadata = new Dictionary<string, DataImportMetadata>();
                else
                {
                    json = appRegkey.GetValue("DataImportMetadata") as string;
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        _DataImportMetadata = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, DataImportMetadata>>(json);
                    }
                    else
                        _DataImportMetadata = new Dictionary<string, DataImportMetadata>();
                }
            }
            _DataImportMetadata[name] = dataImportMetadata;

            json = Newtonsoft.Json.JsonConvert.SerializeObject(_DataImportMetadata);
            try
            {
                var tmp = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, DataImportMetadata>>(json);
            }
            catch (Exception error)
            {

            }

            appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
            if (appRegkey == null)
                appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
            appRegkey.SetValue("DataImportMetadata", json);
        }



        public string STUNServerDetail
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("STUNServerDetail") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("STUNServerDetail", value);
            }
        }





        public string DatabaseInstance
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("DatabaseInstance") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("DatabaseInstance", value);
            }
        }


        public string user
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("user") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("user", value);

            }
        }
        public event PropertyChangedEventHandler PropertyChanged;
        public bool _KeepPopupOpen = false;
        public bool KeepPopupOpen
        {
            //get; set;
            get
            {

                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return _KeepPopupOpen;
                else
                {
                    object ret = appRegkey.GetValue("KeepPopupOpen");
                    if (ret is bool)
                    {

                        _KeepPopupOpen = (bool)ret;
                        return _KeepPopupOpen;
                    }
                    return _KeepPopupOpen;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("KeepPopupOpen", value);
                _KeepPopupOpen = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(KeepPopupOpen)));
            }
        }





        public bool _ItIsServer = false;
        public bool ItIsServer
        {
            //get; set;
            get
            {

                //MessageBox.Show("ItIsServer getter called");

                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");

                //MessageBox.Show($"appregkey = {appRegkey}");
                if (appRegkey == null)
                {
                    //  MessageBox.Show("ItIsServer appRegkey is null");
                    return _ItIsServer;
                }
                else
                {
                    // MessageBox.Show("ItIsServer appRegkey is not null");
                    object ret = appRegkey.GetValue("ItIsServer");
                    if (ret == null)
                        ret = false;
                    if (ret is bool)
                    {
                        //   MessageBox.Show("ItIsServer ret is bool");
                        _ItIsServer = (bool)ret;
                        return _ItIsServer;
                    }
                    //MessageBox.Show("ItIsServer ret is not bool");
                    return _ItIsServer;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("ItIsServer", value);
                _ItIsServer = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ItIsServer)));
            }
        }



        public bool _NotesOnNonAnsweredCall = false;
        public bool NotesOnNonAnsweredCall
        {
            //get; set;
            get
            {

                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return _NotesOnNonAnsweredCall;
                else
                {
                    object ret = appRegkey.GetValue("NotesOnNonAnsweredCall");
                    if (ret is bool)
                    {

                        _NotesOnNonAnsweredCall = (bool)ret;
                        return _NotesOnNonAnsweredCall;
                    }
                    return _NotesOnNonAnsweredCall;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("NotesOnNonAnsweredCall", value);
                _NotesOnNonAnsweredCall = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(NotesOnNonAnsweredCall)));
            }
        }







        public bool _SaveAllCalls = false;
        public bool SaveAllCalls
        {
            //get; set;
            get
            {

                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return _SaveAllCalls;
                else
                {
                    object ret = appRegkey.GetValue("SaveAllCalls");
                    if (ret is bool)
                    {

                        _SaveAllCalls = (bool)ret;
                        return _SaveAllCalls;
                    }
                    return _SaveAllCalls;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("SaveAllCalls", value);
                _SaveAllCalls = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SaveAllCalls)));
            }
        }



        public bool _DebugAIInfo = false;
        public bool DebugAIInfo
        {
            //get; set;
            get
            {

                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return _DebugAIInfo;
                else
                {
                    object ret = appRegkey.GetValue("DebugAIInfo");
                    if (ret is bool)
                    {

                        _DebugAIInfo = (bool)ret;
                        return _DebugAIInfo;
                    }
                    return _DebugAIInfo;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("DebugAIInfo", value);
                _DebugAIInfo = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DebugAIInfo)));
            }
        }








        public bool _SummaryOfCalls = false;
        public bool SummaryOfCalls
        {
            //get; set;
            get
            {

                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return _SummaryOfCalls;
                else
                {
                    object ret = appRegkey.GetValue("SummaryOfCalls");
                    if (ret is bool)
                    {

                        _SummaryOfCalls = (bool)ret;
                        return _SummaryOfCalls;
                    }
                    return _SummaryOfCalls;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("SummaryOfCalls", value);
                _SummaryOfCalls = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SummaryOfCalls)));
            }
        }

        public bool _UseICE = false;
        public bool UseICE
        {
            //get; set;
            get
            {

                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return _UseICE;
                else
                {
                    object ret = appRegkey.GetValue("UseICE");
                    if (ret is bool)
                    {

                        _UseICE = (bool)ret;
                        return _UseICE;
                    }
                    return _UseICE;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("UseICE", value);
                _UseICE = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UseICE)));
            }
        }


        public bool _UseSTUN = false;
        public bool UseSTUN
        {
            //get; set;
            get
            {

                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return _UseSTUN;
                else
                {
                    object ret = appRegkey.GetValue("UseSTUN");
                    if (ret is bool)
                    {

                        _UseSTUN = (bool)ret;
                        return _UseSTUN;
                    }
                    return _UseSTUN;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("UseSTUN", value);
                _UseSTUN = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UseSTUN)));
            }
        }


        public bool _CreateLogs = false;
        public bool CreateLogs
        {
            //get; set;
            get
            {

                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return _CreateLogs;
                else
                {
                    object ret = appRegkey.GetValue("CreateLogs");
                    if (ret is bool)
                    {

                        _CreateLogs = (bool)ret;
                        return _CreateLogs;
                    }
                    return _CreateLogs;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("CreateLogs", value);
                _CreateLogs = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CreateLogs)));
            }
        }









        public string DatabasePassword
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("DatabasePassword") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("DatabasePassword", value);
            }
        }

        public string DigitToOmmit
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("DigitToOmmit") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("DigitToOmmit", value);
            }
        }

        public string Database
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("Database") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("Database", value);
            }
        }



        public string ProductsXmlSasUrl
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("ProductsXmlSasUrl") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("ProductsXmlSasUrl", value);
            }
        }

        public string DomainSasUrl
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("DomainSasUrl") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("DomainSasUrl", value);
            }
        }
        public string InitiateAI
        {
            get
            {
                string initiateAI = "";
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                {
                    initiateAI = appRegkey.GetValue("InitiateAI") as string;
                    XDocument promptsDoc = XDocument.Load("https://asfameazure.blob.core.windows.net/applications/CallCRM/prompts.xml");
                    initiateAI = promptsDoc.Root?.Element("Prompts")?.Element(Prompt)?.Element("Summary")?.Attribute("Initiate")?.Value;
                    //initiateAI = initiatePrompt?.Element("Summary")?.Attribute("Initiate")?.Value;

                }
                return initiateAI;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("InitiateAI", value);
            }
        }


        public string SummaryAI
        {
            get
            {
                string summaryPrompt = "";
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                {
                    XDocument aiDoc = XDocument.Load("https://asfameazure.blob.core.windows.net/applications/CallCRM/ai.xml");
                    summaryPrompt = aiDoc.Descendants("Prompts").Elements("Summary").Attributes("Prompt").FirstOrDefault()?.Value;
                }
                else
                {
                    summaryPrompt = appRegkey.GetValue("SummaryAI") as string;

                    XDocument promptsDoc = XDocument.Load("https://asfameazure.blob.core.windows.net/applications/CallCRM/prompts.xml");
                    summaryPrompt = promptsDoc.Root?.Element("Prompts")?.Element(Prompt)?.Element("Summary")?.Attribute("Prompt")?.Value;



                }
                return summaryPrompt;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("SummaryAI", value);
            }
        }

        public string DateNormUrl
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("DateNormUrl") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("DateNormUrl", value);
            }
        }



        public string DataServer
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("DataServer") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("DataServer", value);
            }
        }


        public string WorkingHours
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "8";
                else
                    return appRegkey.GetValue("WorkingHours") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("WorkingHours", value);
            }
        }


        public string ConcurrentBookingLimit
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "8";
                else
                    return appRegkey.GetValue("ConcurrentBookingLimit") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("ConcurrentBookingLimit", value);
            }
        }


        public string TimeSlot
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "15";
                else
                    return appRegkey.GetValue("TimeSlot") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("TimeSlot", value);
            }
        }



        public string BusinessAddress
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("BusinessAddress") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("BusinessAddress", value);
            }
        }



        public string SipDnsServer
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("SipDnsServer") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("SipDnsServer", value);
            }
        }

        public string Transport
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("Transport") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("Transport", value);
            }
        }
        XDocument transportsDoc = XDocument.Load("https://asfameazure.blob.core.windows.net/callcrm/transports.xml");
        public List<string> _Transports = null;
        public List<string> Transports
        {
            get
            {
                if (_Transports == null)
                {
                    _Transports = transportsDoc.Descendants("transport").Select(t => t.Attribute("Name")?.Value).ToList();
                }
                return _Transports;
            }
        }
        public int TransportProtocol
        {
            get
            {
                string ret = transportsDoc.Descendants("transport").Where(t => t.Attribute("Name")?.Value == Transport).Select(t => t.Attribute("Id")?.Value).FirstOrDefault();
                return int.TryParse(ret, out int result) ? result : 1;
            }
        }




        public string Prompt
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                {
                    return "";
                }
                else
                {
                    string prompt = appRegkey.GetValue("Prompt") as string;
                    return prompt;

                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("Prompt", value.ToString());
            }
        }

        public int AudioInDeviceIndex => AudioInDevice?.index ?? -1;

        public int AudioOutDeviceIndex => AudioOutDevice?.index ?? -1;

        //public int AudioInDeviceIndex
        //{
        //    get
        //    {
        //        if (AudioInDevice == null)
        //            return -1;

        //        List<MMDevice> audioInDevices = AudioCaptureHelper.GetAudioInDevices();

        //        var audioInDevice = audioInDevices
        //            .Where(x => x.ID == AudioInDevice.ID)
        //            .FirstOrDefault();

        //        if (audioInDevice == null)
        //            return -1;

        //        return audioInDevices.IndexOf(audioInDevice);
        //    }
        //}
        //public int AudioOutDeviceIndex
        //{
        //    get
        //    {

        //        if (AudioOutDevice == null)
        //            return -1;
        //        List<MMDevice> audioOutDevices = SpeakerCaptureHelper.GetAudioOutDevices();

        //        var audioOutDevice = audioOutDevices.Where(x => x.ID == AudioOutDevice.ID).FirstOrDefault();
        //        if (audioOutDevice == null)
        //            return -1;

        //        return audioOutDevices.IndexOf(audioOutDevice);

        //    }
        //}


        //PjAudioDevice? _AudioOutDevice;

        //public PjAudioDevice? AudioOutDevice
        //{
        //    get
        //    {
        //        if (_AudioOutDevice != null)
        //            return _AudioOutDevice;
        //        var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
        //        if (appRegkey == null)
        //            return null;

        //        object value = appRegkey.GetValue("AudioOutDevice");

        //        if (value == null)
        //            return null;

        //        //int savedId = Convert.ToInt32(value);

        //        if (!int.TryParse(value.ToString(), out int savedId))
        //            return null;

        //        if (savedId < 0)
        //            return null;
        //        _AudioOutDevice = PjWrapperApi.GetAudioDevices(STUNServerDetail, UseICE, CreateLogs)
        //            .FirstOrDefault(x => x.index == savedId);

        //        return _AudioOutDevice;
        //    }
        //    set
        //    {
        //        var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true)
        //                     ?? AppRegistry.CreateSubKey(@"Software\ArionSoftware");

        //        appRegkey.SetValue("AudioOutDevice", value?.index ?? -1);
        //        _AudioOutDevice = value;
        //    }
        //}

        //public MMDevice AudioOutDevice
        //{
        //    get
        //    {
        //        var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
        //        if (appRegkey == null)
        //            return null;

        //        string id = appRegkey.GetValue("AudioOutDevice") as string;
        //        if (string.IsNullOrEmpty(id))
        //            return null;

        //        return SpeakerCaptureHelper.GetAudioOutDevices().FirstOrDefault(x => x.ID == id);


        //    }
        //    set
        //    {
        //        var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
        //        if (appRegkey == null)
        //            appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
        //        if (value == null)
        //            appRegkey.SetValue("AudioOutDevice", "");
        //        else
        //        {
        //            appRegkey.SetValue("AudioOutDevice", value.ID);
        //            //Microsoft.Win32.RegistryKey reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM", true);
        //            //if (reg == null)
        //            //    reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM", true);
        //            //reg.SetValue("AudioOutDevice", value.FriendlyName);

        //        }
        //    }
        //}

        //PjAudioDevice? _AudioInDevice;
        //public PjAudioDevice? AudioInDevice
        //{
        //    get
        //    {
        //        if (_AudioInDevice != null)
        //            return _AudioInDevice;
        //        var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
        //        if (appRegkey == null)
        //            return null;

        //        object value = appRegkey.GetValue("AudioInDevice");

        //        if (value == null)
        //            return null;

        //        //int savedId = Convert.ToInt32(value);

        //        if (!int.TryParse(value.ToString(), out int savedId))
        //            return null;
        //        if (savedId == -1)
        //            return null;
        //        _AudioInDevice = PjWrapperApi.GetAudioDevices(STUNServerDetail, UseICE, CreateLogs)
        //            .FirstOrDefault(x => x.index == savedId);
        //        return _AudioInDevice;
        //    }
        //    set
        //    {
        //        var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true)
        //                     ?? AppRegistry.CreateSubKey(@"Software\ArionSoftware");

        //        appRegkey.SetValue("AudioInDevice", value?.index ?? -1);
        //        _AudioInDevice = value;
        //    }
        //}

        //public MMDevice AudioInDevice
        //{
        //    get
        //    {
        //        var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
        //        if (appRegkey == null)
        //            return null;
        //        string id = appRegkey.GetValue("AudioInDevice") as string;
        //        if (string.IsNullOrEmpty(id))
        //            return null;

        //        return AudioCaptureHelper.GetAudioInDevices().FirstOrDefault(x => x.ID == id);

        //    }
        //    set
        //    {
        //        var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
        //        if (appRegkey == null)
        //            appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
        //        if (value == null)
        //            appRegkey.SetValue("AudioInDevice", "");
        //        else
        //        {
        //            appRegkey.SetValue("AudioInDevice", value.ID);
        //            //Microsoft.Win32.RegistryKey reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM", true);
        //            //if (reg == null)
        //            //    reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM", true);
        //            //reg.SetValue("AudioInDevice", value.FriendlyName);

        //        }
        //    }
        //}


        private List<PjAudioDevice> _audioDevices;

        public List<PjAudioDevice> AudioDevices =>
            _audioDevices ?? new List<PjAudioDevice>();

        public void InitializeAudioDevices()
        {
            if (_audioDevices != null)
                return;

            var devices = PjWrapperApi.GetAudioDevices(
                STUNServerDetail,
                UseICE,
                CreateLogs);

            if (devices == null)
                return;

            _audioDevices = devices.ToList();

            var appRegkey = AppRegistry.OpenSubKey(
                @"Software\ArionSoftware");

            int inputId = -1;
            int outputId = -1;

            if (appRegkey != null)
            {
                int.TryParse(
                    appRegkey.GetValue("AudioInDevice")?.ToString(),
                    out inputId);

                int.TryParse(
                    appRegkey.GetValue("AudioOutDevice")?.ToString(),
                    out outputId);
            }

            var inputDevices = _audioDevices
                .Where(x => x.has_input != 0)
                .ToList();

            var outputDevices = _audioDevices
                .Where(x => x.has_output != 0)
                .ToList();

            _AudioInDevice = inputDevices
                .Where(x => x.index == inputId)
                .Select(x => (PjAudioDevice?)x)
                .FirstOrDefault()
                ?? inputDevices
                    .Select(x => (PjAudioDevice?)x)
                    .FirstOrDefault();

            _AudioOutDevice = outputDevices
                .Where(x => x.index == outputId)
                .Select(x => (PjAudioDevice?)x)
                .FirstOrDefault()
                ?? outputDevices
                    .Select(x => (PjAudioDevice?)x)
                    .FirstOrDefault();
        }
        private PjAudioDevice? _AudioInDevice;

        public PjAudioDevice? AudioInDevice
        {
            get => _AudioInDevice;

            set
            {
                if (_AudioInDevice?.index == value?.index)
                    return;

                _AudioInDevice = value;

                var appRegkey = AppRegistry.OpenSubKey(
                    @"Software\ArionSoftware", true)
                    ?? AppRegistry.CreateSubKey(
                        @"Software\ArionSoftware");

                appRegkey.SetValue(
                    "AudioInDevice",
                    value?.index ?? -1);
            }
        }

        private PjAudioDevice? _AudioOutDevice;

        public PjAudioDevice? AudioOutDevice
        {
            get => _AudioOutDevice;

            set
            {
                if (_AudioOutDevice?.index == value?.index)
                    return;

                _AudioOutDevice = value;

                var appRegkey = AppRegistry.OpenSubKey(
                    @"Software\ArionSoftware", true)
                    ?? AppRegistry.CreateSubKey(
                        @"Software\ArionSoftware");

                appRegkey.SetValue(
                    "AudioOutDevice",
                    value?.index ?? -1);
            }
        }

        //PjAudioDevice? _AudioOutDevice;
        //public PjAudioDevice? AudioOutDevice
        //{
        //    get
        //    {
        //        if (_AudioOutDevice != null)
        //            return _AudioOutDevice;

        //        // Initialize PJSUA and retrieve available devices.
        //        var devices = PjWrapperApi.GetAudioDevices(
        //            STUNServerDetail,
        //            UseICE,
        //            CreateLogs);

        //        if (devices == null || devices.Count == 0)
        //            return null;

        //        var outputDevices = devices
        //            .Where(x => x.has_output != 0)
        //            .ToList();

        //        if (outputDevices.Count == 0)
        //            return null;

        //        var appRegkey = AppRegistry.OpenSubKey(
        //            @"Software\ArionSoftware");

        //        int savedId = -1;

        //        if (appRegkey != null)
        //        {
        //            object value = appRegkey.GetValue("AudioOutDevice");

        //            if (value != null &&
        //                int.TryParse(value.ToString(), out int id))
        //            {
        //                savedId = id;
        //            }
        //        }

        //        // Use configured device when available.
        //        if (savedId >= 0)
        //        {
        //            //_AudioOutDevice = outputDevices
        //            //    .FirstOrDefault(x => x.index == savedId);
        //            _AudioOutDevice = outputDevices.Where(x => x.index == savedId).Select(x => (PjAudioDevice?)x).FirstOrDefault();
        //        }

        //        // Fallback to first available speaker.
        //        //_AudioOutDevice ??= outputDevices.FirstOrDefault();
        //        _AudioOutDevice ??= outputDevices
        //                .Where(x => x.has_output != 0 && x.has_input == 0)
        //                .Select(x => (PjAudioDevice?)x)
        //                .FirstOrDefault()
        //                ?? outputDevices
        //                    .Select(x => (PjAudioDevice?)x)
        //                    .FirstOrDefault();

        //        return _AudioOutDevice;
        //    }

        //    set
        //    {
        //        var appRegkey = AppRegistry.OpenSubKey(
        //            @"Software\ArionSoftware", true)
        //            ?? AppRegistry.CreateSubKey(
        //                @"Software\ArionSoftware");

        //        appRegkey.SetValue("AudioOutDevice", value?.index ?? -1);

        //        _AudioOutDevice = value;
        //    }
        //}

        //PjAudioDevice? _AudioInDevice;
        //public PjAudioDevice? AudioInDevice
        //{
        //    get
        //    {
        //        if (_AudioInDevice != null)
        //            return _AudioInDevice;

        //        // Initialize PJSUA and retrieve available devices.
        //        var devices = PjWrapperApi.GetAudioDevices(
        //            STUNServerDetail,
        //            UseICE,
        //            CreateLogs);

        //        if (devices == null || devices.Count == 0)
        //            return null;

        //        var inputDevices = devices
        //            .Where(x => x.has_input != 0)
        //            .ToList();

        //        if (inputDevices.Count == 0)
        //            return null;

        //        var appRegkey = AppRegistry.OpenSubKey(
        //            @"Software\ArionSoftware");

        //        int savedId = -1;

        //        if (appRegkey != null)
        //        {
        //            object value = appRegkey.GetValue("AudioInDevice");

        //            if (value != null &&
        //                int.TryParse(value.ToString(), out int id))
        //            {
        //                savedId = id;
        //            }
        //        }

        //        // Use configured device when available.
        //        if (savedId >= 0)
        //        {
        //            //_AudioInDevice = inputDevices
        //            //    .FirstOrDefault(x => x.index == savedId);
        //            _AudioInDevice = inputDevices.Where(x => x.index == savedId).Select(x => (PjAudioDevice?)x).FirstOrDefault();
        //        }

        //        // Fallback to first available microphone.
        //        // _AudioInDevice ??= inputDevices.FirstOrDefault();
        //        _AudioInDevice ??= inputDevices
        //                    .Where(x => x.has_output == 0 && x.has_input != 0)
        //                    .Select(x => (PjAudioDevice?)x)
        //                    .FirstOrDefault()
        //                    ?? inputDevices
        //                        .Select(x => (PjAudioDevice?)x)
        //                        .FirstOrDefault();

        //        return _AudioInDevice;
        //    }

        //    set
        //    {
        //        var appRegkey = AppRegistry.OpenSubKey(
        //            @"Software\ArionSoftware", true)
        //            ?? AppRegistry.CreateSubKey(
        //                @"Software\ArionSoftware");

        //        appRegkey.SetValue("AudioInDevice", value?.index ?? -1);

        //        _AudioInDevice = value;
        //    }
        //}


        public string Culture
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                {

                    return "";
                }
                else
                {
                    string culture = appRegkey.GetValue("Culture") as string;
                    return culture;

                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("Culture", value.ToString());
            }
        }












        public int PositionX
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                {

                    return -1;
                }
                else
                {
                    string posValue = appRegkey.GetValue("PositionX") as string;
                    int positionX = -1;
                    if (int.TryParse(posValue, out positionX))
                        return positionX;
                    else
                        return -1;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("PositionX", value.ToString());
            }
        }


        public int PositionY
        {
            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                {
                    return -1;
                }
                else
                {
                    string posValue = appRegkey.GetValue("PositionY") as string;
                    int positionY = -1;
                    if (int.TryParse(posValue, out positionY))
                        return positionY;
                    else
                        return -1;
                }
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("PositionY", value.ToString());
            }
        }

        public string ClientId
        {

            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("ClientId") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("ClientId", value);
            }
        }
        public string TenantId
        {

            get
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("TenantId") as string;
            }
            set
            {
                var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("TenantId", value);
            }
        }

        public Codec Codec { get; }
        public ObservableCollection<Codec> Codecs { get; internal set; } = new ObservableCollection<Codec>();
        public int SpeechTime
        {
            get
            {
                if (_SpeechTime == null)
                    return 0;
                return _SpeechTime.Value;
            }
        }

        public DateTime? CloudExpiryDate { get; internal set; }

        int? _SpeechTime;
        public async Task<int> GetSpeechTime()
        {
            if (_SpeechTime == null)
            {
                _SpeechTime = await GetSpeechRecognitionTime();
            }
            if (_SpeechTime == null)
                return 0;
            return _SpeechTime.Value;

        }
        public void SetSpeechTime(int seconds)
        {
            _SpeechTime = seconds;
        }



        public static async Task<int> GetSpeechRecognitionTime()
        {
            try
            {
                string deviceID = SoftwareLockNet.Locker.GetWebDeviceID();
                string appID = SoftwareLockNet.Locker.CurrentAppLocker.AppID;

                //MessageBox.Show($"DeviceID: {deviceID}\nAppID: {appID} {SoftwareLock.Locker.CurrentAppLocker.UnLockKey}");



#if DEBUG
                deviceID = "424645424642464630303041303635332F334B43575242332F434E5753323030313143303253522F334B43575242334E4430434E42303839313337303134334C"; // dinerakis
                string url = $"http://localhost/ArionApplicationsStore/api/ArionAppActivation/SpeechRecognitionRemainTime?deviceID={deviceID}&appID={appID}";

#else
                string url = $"https://arionapplicationsstore.azurewebsites.net/api/ArionAppActivation/SpeechRecognitionRemainTime?deviceID={deviceID}&appID={appID}";
#endif
                url = $"https://arionapplicationsstore.azurewebsites.net/api/ArionAppActivation/SpeechRecognitionRemainTime?deviceID={deviceID}&appID={appID}";


                var client = new HttpClient();
                var request = new HttpRequestMessage(HttpMethod.Get, url);

                var response = await client.SendAsync(request);
                response.EnsureSuccessStatusCode();

                string time = await response.Content.ReadAsStringAsync();
                int.TryParse(time, out int seconds);

                return seconds;
            }
            catch (Exception error)
            {


            }
            return 0;
        }

        public string[] GetEnabledCodecsOrdered()
        {
            if (Codecs == null || Codecs.Count == 0)
                return Array.Empty<string>();

            return Codecs
                .Where(c => c.IsEnabled && !string.IsNullOrWhiteSpace(c.NameType))
                .OrderByDescending(c => c.Priority)
                .Select(c => c.NameType)
                .ToArray();
        }

        internal void SaveContecs()
        {

            var appRegkey = AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
            if (appRegkey == null)
                appRegkey = AppRegistry.CreateSubKey(@"Software\ArionSoftware");

            string json = Newtonsoft.Json.JsonConvert.SerializeObject(Codecs.ToList());

            appRegkey.SetValue("Codecs", json);


        }

        public string GetPropertyValue(string propertyName)
        {
            if (propertyName == "SummaryAI")
                return SummaryAI;
            if (propertyName == "SummaryOfCalls")
                return SummaryOfCalls.ToString();
            if (propertyName == "InitiateAI")
                return InitiateAI;
            return "";


        }
    }


    public class Codec : ICodec
    {
        [JsonIgnore]
        internal SipClientSettings SipClientSettings;
        //public Codec(SipClientSettings sipClientSettings)
        //{
        //    SipClientSettings = sipClientSettings;
        //}
        public Codec()
        {

        }
        public string Name { get; set; }

        bool _IsEnabled;
        public bool IsEnabled
        {
            get => _IsEnabled; set
            {

                _IsEnabled = value;
                if (SipClientSettings != null)
                    SipClientSettings.SaveContecs();
            }
        }

        int _Priority;
        public int Priority
        {
            get => _Priority;
            set
            {
                _Priority = value;
                if (SipClientSettings != null)
                    SipClientSettings.SaveContecs();
            }
        }

        string _NameType;
        public string NameType
        {
            get => _NameType;
            set
            {
                _NameType = value;
                if (SipClientSettings != null)
                    SipClientSettings.SaveContecs();
            }
        }


    }





}
