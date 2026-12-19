using CallCRM_Maui;

using CallerIDEntities;
using Microsoft.Graph.Models;
using SipPhones;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Data.Entity;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using static CallCRM_Maui.DatabaseConfig;
using Process = System.Diagnostics.Process;
using SipPhones.Interop;
using Application = Microsoft.Maui.Controls.Application;
using SoftwareLockNet;

namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for SipSettingsWindow.xaml
    /// </summary>
    public partial class SipSettingsWindow : ContentPage, INotifyPropertyChanged
    {
        public SipClientSettings sipClientSettings => SipClientSettings.Current;

        private List<PjAudioDevice> _audioOutDevices = new();
        private List<PjAudioDevice> _audioInDevices = new();

        public List<PjAudioDevice> AudioOutDevices
        {
            get => _audioOutDevices;
            set
            {
                if (ReferenceEquals(_audioOutDevices, value))
                    return;

                _audioOutDevices = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioOutDevices)));
            }
        }

        public List<PjAudioDevice> AudioInDevices
        {
            get => _audioInDevices;
            set
            {
                if (ReferenceEquals(_audioInDevices, value))
                    return;
                _audioInDevices = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioInDevices)));
            }
        }
        public SipSettingsWindow()
        {
            InitializeComponent();


            //sipClientSettings = SipClientSettings.Current;
            //DataContext = this;
            

            XDocument promptsDoc = XDocument.Load("https://asfameazure.blob.core.windows.net/applications/CallCRM/prompts.xml");
            List<string> prompts = promptsDoc.Descendants("Prompts").Elements().Select(x => x.Name.LocalName).ToList();
            Prompts = prompts;


            //sipClientSettings = SipClientSettings.Current;







            //AudioInDevice = SipClientSettings.Current.AudioInDevice;
            //AudioOutDevice = SipClientSettings.Current.AudioOutDevice;

            string path = Path.Combine(AppContext.BaseDirectory, "pjwrapper.dll");

            App.KeepLogFile(path);
            App.KeepLogFile(File.Exists(path).ToString());

            try
            {
                //var devices = PjWrapperApi.GetAudioDevices(SipClientSettings.Current.STUNServerDetail, SipClientSettings.Current.UseICE, SipClientSettings.Current.CreateLogs);
                var devices = SipClientSettings.Current.AudioDevices;
                // Default microphone
                var defaultInput = new PjAudioDevice
                {
                    index = -1,
                    name = "System Default",
                    has_input = 1,
                    has_output = 0
                };

                // Default speakers
                var defaultOutput = new PjAudioDevice
                {
                    index = -1,
                    name = "System Default",
                    has_input = 0,
                    has_output = 1
                };

                AudioInDevices = devices
                    .Where(d => d.has_input != 0)
                    .ToList();

                AudioOutDevices = devices
                    .Where(d => d.has_output != 0)
                    .ToList();

                // Default is always the first option.
                AudioInDevices.Insert(0, defaultInput);
                AudioOutDevices.Insert(0, defaultOutput);

                // Preserve configured microphone even if disconnected.
                var savedInput = SipClientSettings.Current.AudioInDevice;

                if (savedInput.HasValue &&
                    !AudioInDevices.Any(d =>
                        d.name == savedInput.Value.name))
                {
                    var missing = savedInput.Value;
                    missing.name += " (Unavailable)";
                    AudioInDevices.Add(missing);
                }

                // Preserve configured speakers even if disconnected.
                var savedOutput = SipClientSettings.Current.AudioOutDevice;

                if (savedOutput.HasValue &&
                    !AudioOutDevices.Any(d =>
                        d.name == savedOutput.Value.name))
                {
                    var missing = savedOutput.Value;
                    missing.name += " (Unavailable)";
                    AudioOutDevices.Add(missing);
                }

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioInDevices)));

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioOutDevices)));

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioInDevice)));

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioOutDevice)));
            }
            catch (Exception err)
            {
                Debug.WriteLine(err.ToString());
            }
            //try
            //{
            //    var devices = PjWrapperApi.GetAudioDevices();

            //    AudioOutDevices = devices
            //        .Where(d => d.has_output != 0)
            //            .ToList();

            //    AudioInDevices = devices
            //        .Where(d => d.has_input != 0)
            //            .ToList();


            //    int a = AudioOutDevices.Count;
            //    int b = AudioInDevices.Count;

            //}
            //catch (Exception err)
            //{


            //}

            BindingContext = this;

            LoadCodecs();



            //Loaded += SipSettingsWindow_Loaded;
            //Loaded += (_, __) =>
            //{
            //    Left = SystemParameters.WorkArea.Right - ActualWidth;
            //};


            LoadCultures();

        }

        //public List<PjAudioDevice> AudioOutDevices { get; set; }
        //public List<PjAudioDevice> AudioInDevices { get; set; }
        protected override async void OnAppearing()
        {
            base.OnAppearing();

            await LoadData();
        }



        private readonly TaskCompletionSource<bool> _tcs = new();

        public Task<bool> ResultTask => _tcs.Task;

        private async void Save_Clicked(object sender, EventArgs e)
        {
            _tcs.TrySetResult(true);
            await Navigation.PopModalAsync();
        }

        private async void Cancel_Clicked(object sender, EventArgs e)
        {
            _tcs.TrySetResult(false);
            await Navigation.PopModalAsync();
        }





        public string CloudDatabaseButtonText
        {
            get
            {

                App.Current.Resources.TryGetValue("EnableCloudDataBaseText", out var expireText);


                return $"{expireText} {CloudExpiryDate}";
            }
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
                codec.SipClientSettings = SipClientSettings.Current;
                if (!Codecs.Any(x => x.NameType == codec.NameType))
                    SipClientSettings.Current.Codecs.Add(codec);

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



        public ObservableCollection<Codec> Codecs { get => SipClientSettings.Current.Codecs; }

        //private async void SipSettingsWindow_Loaded(object sender, EventArgs e)
        private async Task LoadData()
        {
            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }

            if (SipClientSettings.Current.Calendar == null)
                (App.Current as App).GetCalendar();

            SpeechTime = (await SipClientSettings.GetSpeechRecognitionTime()).ToString();

            CloudExpiryDate = "";
            if (SipClientSettings.Current.CloudExpiryDate.HasValue)
                CloudExpiryDate = Properties.Resource.ExpireText + " " + SipClientSettings.Current.CloudExpiryDate.Value.ToShortDateString();



            //sipClientSettings = null;
            //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(sipClientSettings)));
            //sipClientSettings = SipClientSettings.Current;
            //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(sipClientSettings)));


            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SpeechTime)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HumanSpeechTime)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CloudExpiryDate)));

        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void ApplyAudioDevices()
        {
            int inDevice =
                SipClientSettings.Current.AudioInDevice?.index ?? -1;

            int outDevice =
                SipClientSettings.Current.AudioOutDevice?.index ?? -1;

            if (inDevice >= 0 && outDevice >= 0)
            {
                PjWrapperApi.pj_set_audio_devices(
                    inDevice,
                    outDevice);
            }
        }

        //#if WINDOWS
        //        void ApplyAudioDevices()
        //        {

        //            string inDevice = SipClientSettings.Current.AudioInDevice?.FriendlyName;
        //            string outDevice = SipClientSettings.Current.AudioOutDevice?.FriendlyName;


        //            if (!string.IsNullOrEmpty(inDevice) && !string.IsNullOrEmpty(outDevice))
        //            {
        //                int result = PjWrapperApi.pj_change_audio_devices(inDevice, outDevice);

        //                if (result != 0)
        //                {
        //                    Debug.WriteLine($"Audio switch failed: {result}");
        //                }
        //            }

        //            return;

        //            //var (inIndex, outIndex) = AudioDeviceManager.ResolveSelectedDeviceIndices(SipClientSettings.Current.AudioInDevice, SipClientSettings.Current.AudioOutDevice);
        //            //if (inIndex < 0 || outIndex < 0)
        //            //{
        //            //    NotifyIconViewModel.Current.theSipStatus = CallerIDClient.Properties.Resource.NoAudioDevices;// "No audio devices available";
        //            //    NotifyIconViewModel.Current.UpdateIconGreen(false);
        //            //    NotifyIconViewModel.Current.ShowBubble(CallerIDClient.Properties.Resource.NoAudioDevices, CallerIDClient.Properties.Resource.NoAudioDevicesText);
        //            //}
        //            //else
        //            //    (System.Windows.Application.Current as App).SIPPhone.SetAudioDevices(inIndex, outIndex);
        //        }
        //#endif
        //protected override async void OnClosing(CancelEventArgs e)
        //{
        //    base.OnClosing(e);
        protected override async void OnDisappearing()
        {
            base.OnDisappearing();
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


            //#if WINDOWS
            //            if (_originalInputDevice?.ID != AudioInDevice?.ID || _originalOutputDevice?.ID != AudioOutDevice?.ID)
            //            {
            //                // ApplyAudioDevices();
            //            }
            //#endif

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
                            //MessageBox.Show(Properties.Resource.DatabaseSettingsChangedRestartAppMessage, Properties.Resource.Information, MessageBoxButton.OK, MessageBoxImage.Information);
                            DisplayAlert("Information", Properties.Resource.DatabaseSettingsChangedRestartAppMessage, "OK");

                            //System.Diagnostics.Process.Start(Microsoft.Maui.Controls.Application.ResourceAssembly.Location);
                            //System.Diagnostics.Process.Start(typeof(App).Assembly.Location);
                            //   Microsoft.Maui.Controls.Application.Current.Shutdown();
                            var exe = Environment.ProcessPath;

                            if (!string.IsNullOrEmpty(exe))
                            {
                                Process.Start(new ProcessStartInfo
                                {
                                    FileName = exe,
                                    UseShellExecute = true
                                });
                            }


                            Environment.Exit(0);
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
                        string deviceID = Locker.GetWebDeviceID(); // "424645424642464630303039303645415047554A4530464D564339424B504D584C393237345A4D44453832335F384641365F424635335F303030315F303031425F343434415F343432325F343145322E";
                        string appID = Locker.CurrentAppLocker.AppID; // 400;
#else
                    string baseUrl = "https://arionapplicationsstore.azurewebsites.net/api";
                    string deviceID = Locker.GetWebDeviceID();
                    string appID = Locker.CurrentAppLocker.AppID;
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

        //public Visibility DatabaseVisibleText
        //{
        //    get { return visibleDatabaseText ? Visibility.Visible : Visibility.Collapsed; }

        //    set
        //    {
        //        visibleDatabaseText = value == Visibility.Visible;

        //    }

        //}
        public bool DatabaseVisibleText
        {
            get => visibleDatabaseText;
            set
            {
                visibleDatabaseText = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(DatabaseVisibleText)));
            }
        }

        private bool _bluetoothMicVisibility;
        public bool BluetoothMicVisibility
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
                SipClientSettings.Current.ClientId = value;
                App.CreateApplication();
                (App.Current as App).GetCalendar();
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
                SipClientSettings.Current.TenantId = value;

                (App.Current as App).GetCalendar();
            }
        }

        public List<string> Cultures { get; set; }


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

        //private SipClientSettings _sipClientSettings;

        //public SipClientSettings sipClientSettings
        //{
        //    get => _sipClientSettings;
        //    set
        //    {
        //        _sipClientSettings = value;
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(sipClientSettings)));
        //    }
        //}



        public string Culture
        {
            get
            {

                return SipClientSettings.Current.Culture;// Cultures.Where(X => X.ID == SipClientSettings.Current.AudioInDevice?.ID).FirstOrDefault();
            }
            set
            {
                SipClientSettings.Current.Culture = value;
            }

        }


        public struct SQLServerData
        {
            public string ServerName;
            public string instanceName;
        }

        public List<SQLServerData> LanServers { get; set; }

        //public List<SQLServerData> SQLInfo()
        //{

        //    SqlDataSourceEnumerator instance = SqlDataSourceEnumerator.Instance;
        //    DataTable table = instance.GetDataSources();
        //    //table = instance.GetDataSources();
        //    foreach (DataRow row in table.Rows)
        //    {

        //        //                instances.Add(new SQLServerData { ServerName = row["ServerName"] as string, instanceName = row["InstanceName"] as string });

        //        (App.Current as App).KeepLogFile($"Server: {row["ServerName"]}, Instance: {row["InstanceName"]}");
        //    }
        //    return null;
        //}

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

        //PjAudioDevice? _originalOutputDevice = SipClientSettings.Current.AudioOutDevice;

        //PjAudioDevice? _originalInputDevice = SipClientSettings.Current.AudioInDevice;


        public PjAudioDevice? AudioOutDevice
        {
            get => SipClientSettings.Current.AudioOutDevice;
            set
            {
                var current = SipClientSettings.Current.AudioOutDevice;

                if (current?.index == value?.index)
                    return;
                SipClientSettings.Current.AudioOutDevice = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioOutDevice)));
            }
        }

        public PjAudioDevice? AudioInDevice
        {
            get => SipClientSettings.Current.AudioInDevice;

            set
            {
                var current = SipClientSettings.Current.AudioInDevice;

                if (current?.index == value?.index)
                    return;
                SipClientSettings.Current.AudioInDevice = value;
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(AudioInDevice)));
            }
        }


        //#if WINDOWS
        //        MMDevice _originalOutputDevice = SipClientSettings.Current.AudioOutDevice;
        //        public MMDevice AudioOutDevice
        //        {
        //            get
        //            {
        //                return AudioOutDevices.Where(X => X.ID == sipClientSettings.AudioOutDevice?.ID).FirstOrDefault();
        //            }
        //            set
        //            {
        //                if (value != null)
        //                {

        //                    sipClientSettings.AudioOutDevice = value;
        //                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioOutDevice)));

        //                }
        //            }

        //        }

        //        MMDevice _originalInputDevice = SipClientSettings.Current.AudioInDevice;

        //        public MMDevice AudioInDevice
        //        {
        //            get
        //            {

        //                return AudioInDevices.Where(X => X.ID == sipClientSettings.AudioInDevice?.ID).FirstOrDefault();
        //            }
        //            set
        //            {
        //                if (value != null)
        //                {
        //                    sipClientSettings.AudioInDevice = value;

        //                    //bool isBt = BluetoothMicDetector.IsBluetoothFriendlyName(value.FriendlyName);
        //                    //BluetoothMicVisibility = isBt;

        //                }
        //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioInDevice)));
        //            }

        //        }

        //#endif
        private void CheckBox_Checked(object sender, EventArgs e)
        {

        }

        private async void ImportContacts_Click(object sender, EventArgs e)
        {
            //ImportContacts importContacts = new ImportContacts();
            //importContacts.Owner = this;
            //importContacts.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            //importContacts.Show();

            //await Shell.Current.Navigation.PushAsync(new ImportContacts());
            Shell.Current.GoToAsync(nameof(ImportContacts));

        }

        private void SaveCalls_Checked(object sender, EventArgs e)
        {

        }

        private void DeclareAsServer_Checked(object sender, EventArgs e)
        {

        }

        private void CreateLogs_Checked(object sender, EventArgs e)
        {

        }

        private void NotesOnNonAnsweredCall_Checked(object sender, EventArgs e)
        {

        }




        private async void BuyBtn_Click(object sender, EventArgs e)
        {
            //SpeechRecognitionWindow speechRecognitionWindow = new SpeechRecognitionWindow();
            //speechRecognitionWindow.Owner = this;
            //speechRecognitionWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            //speechRecognitionWindow.ShowDialog();

            //await Navigation.PushAsync(new SpeechRecognitionWindow());

            Shell.Current.GoToAsync(nameof(SpeechRecognitionWindow));

            SpeechTime = (await SipClientSettings.GetSpeechRecognitionTime()).ToString();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SpeechTime)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HumanSpeechTime)));


        }

        public bool pluginVisible
        {
            get => App.CallerIDPlugin != null;
            //get
            //{
            //    if (App.CallerIDPlugin != null)
            //        return Visibility.Visible;
            //    else
            //        return Visibility.Collapsed;
            //}
        }


        private void PluginSettingsBtn_Click(object sender, EventArgs e)
        {

            //SipClientSettings.Current.PluginSettings = App.CallerIDPlugin?.ShowSettings(this, SipClientSettings.Current.PluginSettings);



        }

        private async void BuyCloudDataBaseBtn_Click(object sender, EventArgs e)
        {
            try
            {

                string deviceID = Locker.GetWebDeviceID();
                string appID = Locker.CurrentAppLocker.AppID;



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
                    await DisplayAlert("Error", error, "OK");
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

        private void DebugAIInfo_Checked(object sender, EventArgs e)
        {

        }

        private void STUN_Checked(object sender, EventArgs e)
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
