using CallerIDClient.Views;
using CallerIDEntities;
using Microsoft.Graph.Models;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using SipPhones;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Data.Entity;
using System.Data.Sql;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Xml.Linq;
using static CallerIDClient.DatabaseConfig;

namespace CallerIDClient
{
    /// <summary>
    /// Interaction logic for SipSettingsWindow.xaml
    /// </summary>
    public partial class SipSettingsWindow : Window, INotifyPropertyChanged
    {
        public SipSettingsWindow()
        {
            InitializeComponent();


            //sipClientSettings = SipClientSettings.Current;
            DataContext = this;

            XDocument promptsDoc = XDocument.Load("https://asfameazure.blob.core.windows.net/applications/CallCRM/prompts.xml");
            List<string> prompts = promptsDoc.Descendants("Prompts").Elements().Select(x => x.Name.LocalName).ToList();
            Prompts = prompts;



            List<MMDevice> audioOutDevices = SpeakerCaptureHelper.GetAudioOutDevices();
            AudioOutDevices = audioOutDevices;


            List<MMDevice> audioInDevices = AudioCaptureHelper.GetAudioInDevices();
            AudioInDevices = audioInDevices;

            sipClientSettings = SipClientSettings.Current;
            AudioInDevice = sipClientSettings.AudioInDevice;
            AudioOutDevice = sipClientSettings.AudioOutDevice;




            LoadCodecs();



            Loaded += SipSettingsWindow_Loaded;
            Loaded += (_, __) =>
            {
                Left = SystemParameters.WorkArea.Right - ActualWidth;
            };

            //List<SQLServerData> sqlServers = SQLInfo();
            //LanServers = sqlServers;    

            LoadCultures();
        }

        public List<string> Prompts { get; private set; }

        private void LoadCultures()
        {

            var cultures = new List<CultureInfo> { new CultureInfo("en"), new CultureInfo("el-GR") };

            if (Cultures == null)
                Cultures = new List<string>();

            foreach (var culture in cultures)
            {
                Cultures.Add(culture.Name);
            }




        }


        private void LoadCodecs()
        {

            XDocument doc = XDocument.Load("https://asfameazure.blob.core.windows.net/callcrm/codecs.xml");
            var codecs = doc.Descendants("codec")
                .Select(c => new Codec()
                {
                    Name = c.Attribute("Name")?.Value,
                    IsEnabled = bool.TryParse(c.Attribute("Enabled")?.Value, out bool enabled) && enabled,
                    Priority = int.TryParse(c.Attribute("Priority")?.Value, out int priority) ? priority : 0,
                    NameType = c.Attribute("type")?.Value
                }).ToList();


            foreach (var codec in codecs)
            {
                codec.SipClientSettings = sipClientSettings;
                if (!Codecs.Any(x => x.NameType == codec.NameType))
                    sipClientSettings.Codecs.Add(codec);

            }


            //    Codecs = new ObservableCollection<Codec>
            //{
            //    new Codec { Name = "G.711", IsEnabled = true, Priority = 1 },
            //    new Codec { Name = "Opus", IsEnabled = true, Priority = 2 },
            //    new Codec { Name = "G.729", IsEnabled = false, Priority = 0 },
            //    new Codec { Name = "G.722", IsEnabled = false, Priority = 0 },
            //    new Codec { Name = "iLBC", IsEnabled = false, Priority = 0 },
            //    new Codec { Name = "Speex", IsEnabled = false, Priority = 0 },
            //};
        }



        public ObservableCollection<Codec> Codecs { get => sipClientSettings.Codecs; }

        private async void SipSettingsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }

            if (SipClientSettings.Current.Calendar == null)
                (System.Windows.Application.Current as App).GetCalendar(this);

            SpeechTime = (await SipClientSettings.GetSpeechRecognitionTime()).ToString();

            CloudExpiryDate = "";
            if (sipClientSettings.CloudExpiryDate.HasValue)
                CloudExpiryDate = Properties.Resource.ExpireText + " " + sipClientSettings.CloudExpiryDate.Value.ToShortDateString();



            //sipClientSettings = null;
            //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(sipClientSettings)));
            //sipClientSettings = SipClientSettings.Current;
            //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(sipClientSettings)));


            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SpeechTime)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HumanSpeechTime)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CloudExpiryDate)));

        }

        public event PropertyChangedEventHandler PropertyChanged;

        void ApplyAudioDevices()
        {

            string inDevice = SipClientSettings.Current.AudioInDevice?.FriendlyName;
            string outDevice = SipClientSettings.Current.AudioOutDevice?.FriendlyName;


            if (!string.IsNullOrEmpty(inDevice) && !string.IsNullOrEmpty(outDevice))
            {
                int result = PjWrapperApi.pj_change_audio_devices(inDevice, outDevice);

                if (result != 0)
                {
                    Debug.WriteLine($"Audio switch failed: {result}");
                }
            }

            return;

            var (inIndex, outIndex) = AudioDeviceManager.ResolveSelectedDeviceIndices(SipClientSettings.Current.AudioInDevice, SipClientSettings.Current.AudioOutDevice);
            if (inIndex < 0 || outIndex < 0)
            {
                NotifyIconViewModel.Current.theSipStatus = CallerIDClient.Properties.Resource.NoAudioDevices;// "No audio devices available";
                NotifyIconViewModel.Current.UpdateIconGreen(false);
                NotifyIconViewModel.Current.ShowBubble(CallerIDClient.Properties.Resource.NoAudioDevices, CallerIDClient.Properties.Resource.NoAudioDevicesText);
            }
            else
                (System.Windows.Application.Current as App).SIPPhone.SetAudioDevices(inIndex, outIndex);
        }

        protected override async void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            int empty_fields = 0;
            if (!string.IsNullOrEmpty(SipClientSettings.Current.DataServer))
                empty_fields++;
            if (!string.IsNullOrEmpty(SipClientSettings.Current.user))
                empty_fields++;
            if (!string.IsNullOrEmpty(SipClientSettings.Current.DatabasePassword))
                empty_fields++;
            if (!string.IsNullOrEmpty(SipClientSettings.Current.DatabaseInstance))
                empty_fields++;

            //MessageBox.Show($"You have {empty_fields} empty fields in the settings. Please fill them before closing the window.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);

            if (_originalInputDevice?.ID != AudioInDevice?.ID || _originalOutputDevice?.ID != AudioOutDevice?.ID)
            {
                // ApplyAudioDevices();
            }


            if ((string.IsNullOrWhiteSpace(SipClientSettings.Current.DataServer) ||
                string.IsNullOrWhiteSpace(SipClientSettings.Current.user) ||
                string.IsNullOrWhiteSpace(SipClientSettings.Current.DatabasePassword) ||
                string.IsNullOrWhiteSpace(SipClientSettings.Current.DatabaseInstance)) && SipClientSettings.Current.DataServer?.ToLower().IndexOf("cloud") == -1)
            {
                //e.Cancel = true;
                //return;
            }
            else
            {
                if (empty_fields > 3 || SipClientSettings.Current.DataServer.ToLower().IndexOf("cloud") != -1)
                {

                    visibleDatabaseText = true;

                    //if (App.database != null)
                    //{
                    //    App.database.Dispose();
                    //    App.database = null;
                    //}

                    if (SipClientSettings.Current.DataServer.ToLower().IndexOf("cloud") == -1)
                    {

                        if (EF6CodeConfig.SQLServer != SipClientSettings.Current.DataServer + @"\" + SipClientSettings.Current.DatabaseInstance ||
                        EF6CodeConfig.SQLServerUserName != SipClientSettings.Current.user ||
                        EF6CodeConfig.SQLServerPassword != SipClientSettings.Current.DatabasePassword)
                        {
                            MessageBox.Show(Properties.Resource.DatabaseSettingsChangedRestartAppMessage, Properties.Resource.Information, MessageBoxButton.OK, MessageBoxImage.Information);

                            System.Diagnostics.Process.Start(System.Windows.Application.ResourceAssembly.Location);
                            System.Windows.Application.Current.Shutdown();
                        }





                        //EF6CodeConfig.SQLServer = SipClientSettings.Current.DataServer + @"\" + SipClientSettings.Current.DatabaseInstance;
                        //EF6CodeConfig.SQLServerUserName = SipClientSettings.Current.user;
                        //EF6CodeConfig.SQLServerPassword = SipClientSettings.Current.DatabasePassword;
                        //EF6CodeConfig.SqlDatabaseName = "callerid";


                        //string connectionString = $"Data Source={SipClientSettings.Current.DataServer}\\{SipClientSettings.Current.DatabaseInstance};" +
                        //                          //$"Initial Catalog=Callerid;" +
                        //                          $"User ID={SipClientSettings.Current.user};" +
                        //                          $"Password={SipClientSettings.Current.DatabasePassword};" +
                        //                          "TrustServerCertificate=True;" +
                        //                          "Persist Security Info=True;" +
                        //                          "Pooling=False;" +
                        //                          "Encrypt=False;";


                        //// Data Source=192.168.2.6\commerce;Persist Security Info=True;User ID=sa;Password=arionsapwd;Pooling=False;MultipleActiveResultSets=False;Encrypt=False;TrustServerCertificate=True;Application Name="SQL Server Management Studio";Command Timeout=0

                        //try
                        //{
                        //    SqlConnection connection = new SqlConnection(connectionString);
                        //    connection.Open();
                        //    connection.Close();


                        //    if (EF6CodeConfig.Instance != null)
                        //        EF6CodeConfig.Instance.SetDefaultConnectionFactoryAgain();
                        //    App.database = new CallerID_DB();

                        //}
                        //catch (Exception error)
                        //{

                        //    MessageBox.Show("Database could not be created");
                        //}

                    }
                    else
                    {
                        var client = new CloudDatabaseApiClient();
#if DEBUG
                        string baseUrl = "https://arionapplicationsstore.azurewebsites.net/api"; // "http://localhost/ArionApplicationsStore/api";
                        string deviceID = SoftwareLock.Locker.GetWebDeviceID(); // "424645424642464630303039303645415047554A4530464D564339424B504D584C393237345A4D44453832335F384641365F424635335F303030315F303031425F343434415F343432325F343145322E";
                        string appID = SoftwareLock.Locker.CurrentAppLocker.AppID; // 400;
#else
                    string baseUrl = "https://arionapplicationsstore.azurewebsites.net/api";
                    string deviceID = SoftwareLock.Locker.GetWebDeviceID();
                    string appID = SoftwareLock.Locker.CurrentAppLocker.AppID;
#endif
                        DatabaseConfig config = await client.GetDatabaseConfigAsync(baseUrl, deviceID, appID.ToString());
                        if (config != null)
                        {
                            Azure_EF6CodeConfig.SQLServer = config.SQLServer;
                            Azure_EF6CodeConfig.SQLServerUserName = config.SQLServerUserName;
                            Azure_EF6CodeConfig.SqlSchemaName = config.SqlSchemaName;
                            //Azure_EF6CodeConfig.SqlSchemaName = config.SqlSchemaName;
                            Azure_EF6CodeConfig.SqlDatabaseName = config.SqlDatabaseName;
                            SipClientSettings.Current.CloudExpiryDate = config.ExpiryDate;

                            App.database = new Azure_CallerID_DB();
                        }

                    }
                    if (App.database != null)
                    {
                        //App.database = new CallerIDEntities.CallerID_DB();
                        try
                        {
                            var tt = App.database.CallingPersonSet.Take(1).FirstOrDefault();
                            visibleDatabaseText = false;
                            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DatabaseVisibleText)));
                        }
                        catch (Exception error)
                        {


                        }
                    }
                }
            }
        }


        bool visibleDatabaseText = false;

        public Visibility DatabaseVisibleText
        {
            get { return visibleDatabaseText ? Visibility.Visible : Visibility.Collapsed; }

            set
            {
                visibleDatabaseText = value == Visibility.Visible;

            }

        }


        private Visibility _bluetoothMicVisibility = Visibility.Collapsed;
        public Visibility BluetoothMicVisibility
        {
            get => _bluetoothMicVisibility;
            private set
            {
                if (_bluetoothMicVisibility != value)
                {
                    _bluetoothMicVisibility = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BluetoothMicVisibility)));
                }
            }
        }


        public string ClientId
        {
            get
            {
                var office_365 = office365.Root?.Element("Office365");
                return office_365?.Attribute("ClientID")?.Value;

                //return this.sipClientSettings.ClientId;
            }
            set
            {
                this.sipClientSettings.ClientId = value;
                App.CreateApplication();
                (System.Windows.Application.Current as App).GetCalendar(this);
            }
        }

        XDocument office365 = XDocument.Load("https://asfameazure.blob.core.windows.net/applications/CallCRM/global.xml");
        public string TenantId
        {
            get
            {
                var office_365 = office365.Root?.Element("Office365");
                return office_365?.Attribute("TenantID")?.Value;
                
                //return this.sipClientSettings.TenantId;
            }
            set
            {
                this.sipClientSettings.TenantId = value;

                (System.Windows.Application.Current as App).GetCalendar(this);
            }
        }

        public List<string> Cultures { get; set; }


        public List<MMDevice> AudioOutDevices { get; set; }
        public List<MMDevice> AudioInDevices { get; set; }
        public string SpeechTime { get; private set; }
        public string HumanSpeechTime
        {
            get
            {
                int.TryParse(SpeechTime, out int seconds);
                var ts = TimeSpan.FromSeconds(seconds);
                //if (ts.TotalDays >= 1)
                //    return $"{(int)ts.TotalDays} {Properties.Resource.DaysText} {ts.Hours} {Properties.Resource.HoursText}";
                if (ts.TotalHours >= 1)
                    return $"{(int)ts.TotalHours} {Properties.Resource.HoursText} {ts.Minutes} {Properties.Resource.MinutesText}";
                return $"{ts.Minutes} {Properties.Resource.MinutesText}";
            }
         
        }
        public string CloudExpiryDate { get; set; }
        //public SipClientSettings sipClientSettings { get; private set; }

        private SipClientSettings _sipClientSettings;

        public SipClientSettings sipClientSettings
        {
            get => _sipClientSettings;
            set
            {
                _sipClientSettings = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(sipClientSettings)));
            }
        }


        MMDevice _originalInputDevice = SipClientSettings.Current.AudioInDevice;

        public MMDevice AudioInDevice
        {
            get
            {

                return AudioInDevices.Where(X => X.ID == sipClientSettings.AudioInDevice?.ID).FirstOrDefault();
            }
            set
            {
                if (value != null)
                {
                    sipClientSettings.AudioInDevice = value;

                    bool isBt = BluetoothMicDetector.IsBluetoothFriendlyName(value.FriendlyName);
                    BluetoothMicVisibility = isBt ? Visibility.Visible : Visibility.Collapsed;

                }
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioInDevice)));
            }

        }
        //public string Prompt
        //{
        //    get
        //    {
        //        return sipClientSettings.Prompt;
        //    }
        //    set
        //    {
        //        sipClientSettings.Prompt = value;
        //    }
        //}
        public string Culture
        {
            get
            {

                return sipClientSettings.Culture;// Cultures.Where(X => X.ID == sipClientSettings.AudioInDevice?.ID).FirstOrDefault();
            }
            set
            {
                sipClientSettings.Culture = value;
            }

        }


        public struct SQLServerData
        {
            public string ServerName;
            public string instanceName;
        }

        public List<SQLServerData> LanServers { get; set; }

        public List<SQLServerData> SQLInfo()
        {

            SqlDataSourceEnumerator instance = SqlDataSourceEnumerator.Instance;
            DataTable table = instance.GetDataSources();
            //table = instance.GetDataSources();
            foreach (DataRow row in table.Rows)
            {

                //                instances.Add(new SQLServerData { ServerName = row["ServerName"] as string, instanceName = row["InstanceName"] as string });

                (App.Current as App).KeepLogFile($"Server: {row["ServerName"]}, Instance: {row["InstanceName"]}");
            }
            return null;
        }

        public string SipServer
        {
            get
            {
                return Properties.Resource.SipServer;
            }
        }

        public string DataServer
        {
            get
            {
                return Properties.Resource.DataServer;
            }
        }



        public string SipAccount
        {
            get
            {
                return Properties.Resource.SipAccount;
            }
        }


        public string SipSettings
        {
            get
            {
                return Properties.Resource.SipSettingsWindow;
            }
        }

        public string SipPassword
        {
            get
            {
                return Properties.Resource.SipPassword;
            }
        }
        public string SipAudioIn
        {
            get
            {
                return Properties.Resource.AudioIn;
            }
        }

        public string SipAudioOut
        {
            get
            {
                return Properties.Resource.AudioOut;
            }
        }

        MMDevice _originalOutputDevice = SipClientSettings.Current.AudioOutDevice;
        public MMDevice AudioOutDevice
        {
            get
            {
                return AudioOutDevices.Where(X => X.ID == sipClientSettings.AudioOutDevice?.ID).FirstOrDefault();
            }
            set
            {
                if (value != null)
                {

                    sipClientSettings.AudioOutDevice = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioOutDevice)));

                }
            }

        }

        private void CheckBox_Checked(object sender, RoutedEventArgs e)
        {

        }

        private void ImportContacts_Click(object sender, RoutedEventArgs e)
        {
            ImportContacts importContacts = new ImportContacts();
            importContacts.Owner = this;
            importContacts.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            importContacts.Show();
        }

        private void SaveCalls_Checked(object sender, RoutedEventArgs e)
        {

        }

        private void DeclareAsServer_Checked(object sender, RoutedEventArgs e)
        {

        }

        private void CreateLogs_Checked(object sender, RoutedEventArgs e)
        {

        }

        private void NotesOnNonAnsweredCall_Checked(object sender, RoutedEventArgs e)
        {

        }




        private async void BuyBtn_Click(object sender, RoutedEventArgs e)
        {
            SpeechRecognitionWindow speechRecognitionWindow = new SpeechRecognitionWindow();
            speechRecognitionWindow.Owner = this;
            speechRecognitionWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            speechRecognitionWindow.ShowDialog();

            SpeechTime = (await SipClientSettings.GetSpeechRecognitionTime()).ToString();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SpeechTime)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HumanSpeechTime)));


        }

        public Visibility pluginVisible
        {
            get
            {
                if (App.CallerIDPlugin != null)
                    return Visibility.Visible;
                else
                    return Visibility.Collapsed;
            }
        }


        private void PluginSettingsBtn_Click(object sender, RoutedEventArgs e)
        {

            sipClientSettings.PluginSettings = App.CallerIDPlugin?.ShowSettings(this, sipClientSettings.PluginSettings);



        }

        private async void BuyCloudDataBaseBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {

                string deviceID = SoftwareLock.Locker.GetWebDeviceID();
                string appID = SoftwareLock.Locker.CurrentAppLocker.AppID;



#if DEBUG
                deviceID = "424645424642464630303041303635332F334B43575242332F434E5753323030313143303253522F334B43575242334E4430434E42303839313337303134334C"; // dinerakis
                string url = $"https://arionapplicationsstore.azurewebsites.net/api/ArionAppActivation/RenewCloudDatabase?deviceID={deviceID}&appID={appID}";
                //url = $"http://localhost/ArionApplicationsStore/api/ArionAppActivation/RenewCloudDatabase?deviceID={deviceID}&appID={appID}";
#else
            string url = $"https://arionapplicationsstore.azurewebsites.net/api/ArionAppActivation/RenewCloudDatabase?deviceID={deviceID}&appID={appID}";
#endif
                 url = $"https://arionapplicationsstore.azurewebsites.net/api/ArionAppActivation/RenewCloudDatabase?deviceID={deviceID}&appID={appID}";


                var client = new HttpClient();
                var request = new HttpRequestMessage(HttpMethod.Get, url);

                var response = await client.SendAsync(request);

                if (response.StatusCode != System.Net.HttpStatusCode.OK)
                {
                    string error = await response.Content.ReadAsStringAsync();
                    System.Windows.MessageBox.Show(string.Format(error));
                    return;
                }
                response.EnsureSuccessStatusCode();

                string PayUrl = await response.Content.ReadAsStringAsync();

                System.Diagnostics.Process.Start(new ProcessStartInfo(PayUrl) { UseShellExecute = true });
            }
            catch (Exception error)
            {


            }
        }

        private void DebugAIInfo_Checked(object sender, RoutedEventArgs e)
        {

        }

        private void STUN_Checked(object sender, RoutedEventArgs e)
        {
            if (SipClientSettings.Current.UseSTUN)
            {
                SipClientSettings.Current.STUNServerDetail = "stun.l.google.com:19302";
            }
            else
            {
                SipClientSettings.Current.STUNServerDetail = "";
            }
            STUNServerDetail.Text = SipClientSettings.Current.STUNServerDetail;
        }
    }
}
