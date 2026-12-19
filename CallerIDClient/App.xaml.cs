using CallerIDClient.ArionCommunication;
using CallerIDClient.Controllers;
using CallerIDEntities;
using CommerceSuite;
using Microsoft.Graph;
using Microsoft.Identity.Client;

using Microsoft.Identity.Client.Broker;

using Microsoft.Identity.Client.Extensions.Msal;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;

using Microsoft.Owin.Hosting;
using Microsoft.Win32;
using NAudio.CoreAudioApi;
using NotifyIconWpf;
using Org.BouncyCastle.Ocsp;
using Owin;

using Serilog;
using SipPhones;

using SoftwareLock;
using Swashbuckle.Application;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.ServiceModel;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using System.Windows;
using System.Windows.Interop;
using static CallerIDClient.DatabaseConfig;

namespace CallerIDClient
{


    public delegate void SoftPhoneMessageHandele(Dictionary<string, string> messageDictionary);
    public delegate void SignedInUserChangedHandle(SignedInUserData user);
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    /// <MetaDataID>{36e309a6-0a56-4e05-b65e-0a52cf505d1b}</MetaDataID>
    public partial class App : Application
    {


        public static event SoftPhoneMessageHandele SoftPhoneMessage;

        // Below are the clientId (Application Id) of your app registration and the tenant information. 
        // You have to replace:
        // - the content of ClientID with the Application Id for your app registration
        // - The content of Tenant by the information about the accounts allowed to sign-in in your application:
        //   - For Work or School account in your org, use your tenant ID, or domain
        //   - for any Work or School accounts, use organizations
        //   - for any Work or School accounts, or Microsoft personal account, use organizations
        //   - for Microsoft Personal account, use consumers
        private static string ClientId = "45a97e4b-12ee-4b04-9354-65075e272acb";
        //Tenant f603ac00-72d5-400a-b4bb-2934ee14f0f7
        // Note: Tenant is important for the quickstart.
        private static string Tenant = "organizations";

        private static string Instance = "https://login.microsoftonline.com/";
        private static IPublicClientApplication _clientApp;

        public static IPublicClientApplication PublicClientApp
        {
            get
            {
                if (_clientApp == null)
                    CreateApplication();

                return _clientApp;
            }
        }


        public System.Windows.Forms.NotifyIcon BubbleIcon;
        protected override void OnExit(ExitEventArgs e)
        {
            Log.CloseAndFlush();

            base.OnExit(e);

            if (App.SoftPhoneProcess != null)
                App.SoftPhoneProcess.Kill();

        }

        bool AudioReady = false;

        private TaskbarIcon notifyIcon;

        //internal static Tapi2CallerID Tapi2CallerID;
        internal static string ServicBusID;

        public static ICallerIDContext database = null;

        private void LogException(string source, Exception ex)
        {
            if (!_loggingEnabled)
                return;
            Log.Error(ex, source);
        }

        //private IntiatializePopUp _initPopup;
        public static CallerIDExtensions.ICallerIDPlugin CallerIDPlugin = null;

        private async Task InitializeDatabase()
        {
            if (SipClientSettings.Current.DataServer.ToLower().IndexOf("cloud") == -1)
            {

                EF6CodeConfig.SQLServer = SipClientSettings.Current.DataServer + @"\" + SipClientSettings.Current.DatabaseInstance;
                //EF6CodeConfig.SQLServer= SipClientSettings.Current.DataServer;
                EF6CodeConfig.SQLServerUserName = SipClientSettings.Current.user;
                EF6CodeConfig.SQLServerPassword = SipClientSettings.Current.DatabasePassword;
                EF6CodeConfig.SqlDatabaseName = "callerid";

                database = new CallerID_DB();

                //var sdsd= database.CallSet.Take(1).FirstOrDefault();


            }
            else
            {


                var client = new CloudDatabaseApiClient();
#if DEBUG

                string baseUrl = "https://arionapplicationsstore.azurewebsites.net/api"; // "http://localhost/ArionApplicationsStore/api";
                                                                                         //baseUrl = "http://localhost/ArionApplicationsStore/api";
                string deviceID = Locker.GetDeviceID();
                string appID = Locker.CurrentAppLocker.AppID;
                //deviceID = "424645424642464630303039303645415047554A4530464D564339424B504D584C393237345A4D44453832335F384641365F424635335F303030315F303031425F343434415F343432325F343145322E";
                //appID = "400";
#else
                string baseUrl = "https://arionapplicationsstore.azurewebsites.net/api";
                string deviceID = Locker.GetDeviceID();
                string appID = Locker.CurrentAppLocker.AppID;
#endif

                DatabaseConfig config = await client.GetDatabaseConfigAsync(baseUrl, deviceID, appID);
                if (config != null)
                {
                    Azure_EF6CodeConfig.SQLServer = config.SQLServer;
                    Azure_EF6CodeConfig.SQLServerUserName = config.SQLServerUserName;
                    Azure_EF6CodeConfig.SqlSchemaName = config.SqlSchemaName;
                    //Azure_EF6CodeConfig.SqlSchemaName = config.SqlSchemaName;

                    //Azure_EF6CodeConfig.SQLServer = config.SQLServer;
                    //Azure_EF6CodeConfig.SQLServerUserName = config.SQLServerUserName;
                    //Azure_EF6CodeConfig.SQLServerPassword = config.SQLServerPassword;
                    Azure_EF6CodeConfig.SqlDatabaseName = config.SqlDatabaseName;

                    SipClientSettings.Current.CloudExpiryDate = config.ExpiryDate;

                    database = new Azure_CallerID_DB();
                }
            }

        }
        private static bool _loggingEnabled;

        private bool IsLoggingEnabled()
        {
            try
            {
                bool ret_val = false;
                using (var reg_value = Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM", true))
                {
                    if (reg_value == null)
                    {
                        MessageBox.Show("Registry key for logging settings not found. Logging will be disabled. Please contact support to enable logging.");
                        Microsoft.Win32.RegistryKey reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM", true);
                        if (reg != null)
                        {
                            MessageBox.Show("reg is not null ");
                            reg.SetValue("LogFileName", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt");
                            reg.SetValue("CreateLogs", 0);
                        }
                        else
                            MessageBox.Show("reg = null");

                        return false;
                    }
                    else
                    {
                        var value = reg_value.GetValue("CreateLogs");
                        if (value == null)
                        {
                            reg_value.SetValue("LogFileName", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt");
                            reg_value.SetValue("CreateLogs", 0);
                        }
                        ret_val = value != null;
                    }


                    return ret_val;
                }
            }
            catch
            {
                MessageBox.Show("Error reading registry for logging settings. Logging will be disabled.");
                return false;
            }
        }
        protected async override void OnStartup(StartupEventArgs e)
        {

            //        MessageBox.Show(
            //$"Location={System.Reflection.Assembly.GetExecutingAssembly().Location}\n\n" +
            //$"CurrentDirectory={Environment.CurrentDirectory}");





            try
            {
                SipPhonesHelper.InitializeLogging();
            }
            catch (Exception sdfsdfs)
            {

                MessageBox.Show(sdfsdfs.Message + Environment.NewLine + sdfsdfs.StackTrace);
            }

            _loggingEnabled = IsLoggingEnabled();
            if (_loggingEnabled)
            {
                string logFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "arionsoftware", "callcrm");

                Directory.CreateDirectory(logFolder);

                string logFile = Path.Combine(logFolder, "call_status.txt");

                Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Async(a => a.File(
                    logFile,
                    shared: true,
                    outputTemplate:
                        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}"))
                .CreateLogger();
            }

            try
            {
                SipPhonesHelper.InitializeLogging();
            }
            catch (Exception sdfsdfs)
            {

                MessageBox.Show(sdfsdfs.Message + Environment.NewLine + sdfsdfs.StackTrace);
            }

            AppDomain.CurrentDomain.UnhandledException += (s, ex) =>
            {
                try
                {
                    var err = ex.ExceptionObject as Exception;

                    Log.Fatal(err,
                        @"UNHANDLED EXCEPTION IsTerminating: {IsTerminating}
                            Message: {Message}
                            Source: {Source}
                            TargetSite: {TargetSite}
                            StackTrace:
                            {StackTrace}
                            InnerException:
                            {InnerException}",
                        ex.IsTerminating,
                        err?.Message,
                        err?.Source,
                        err?.TargetSite,
                        err?.StackTrace,
                        err?.InnerException);
                    if (err != null)
                    {
                        LogException(err?.ToString(), err);
                    }
                }
                catch
                {
                }

                Log.CloseAndFlush();
            };

            //AppDomain.CurrentDomain.UnhandledException += (s, ex) =>
            //{
            //    LogException($"AppDomain with error {(ex.ExceptionObject as Exception).Message} Stack trace {(ex.ExceptionObject as Exception).StackTrace}", ex.ExceptionObject as Exception);
            //    Log.CloseAndFlush();
            //};

            DispatcherUnhandledException += (s, ex) =>
            {
                LogException("Dispatcher", ex.Exception);
                ex.Handled = true;
            };

            TaskScheduler.UnobservedTaskException += (s, ex) =>
            {
                LogException("TaskScheduler", ex.Exception);
                ex.SetObserved();
            };



            string fileStart = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\startup.txt";



            const string keyPath = @"SOFTWARE\ArionSoftware\CallCRM";
            string assemblyQualifiedName = null;
#if _DEBUG
                await Task.Delay(8000);
#endif

            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(keyPath))
            {
                if (key != null)
                {
                    object value = key.GetValue("CallCRMPlugin");
                    assemblyQualifiedName = value?.ToString() ?? null;
                }

            }
            //http://localhost/ArionApplicationsStore/api/ArionAppActivation/CloudDatabaseConfig?deviceID=424645424642464630303039303645415047554A4530464D564339424B504D584C393237345A4D44453832335F384641365F424635335F303030315F303031425F343434415F343432325F343145322E&appID=400


            //string assemblyQualifiedName = "AutovisionExtension.AutovisionPlugin, AutovisionExtension, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";


            //var sss = Type.GetType("AutovisionExtension.AutovisionPlugin, AutovisionExtension, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null");
            bool createdNew;
            mutex = new System.Threading.Mutex(true, "MyUniqueAppName_Mutex", out createdNew);

            if (!createdNew)
            {
                MessageBox.Show("The application is already running.", "Single Instance", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }

            base.OnStartup(e);



            // 1) Καθάρισε οτιδήποτε «κουβαλήθηκε»
            Debug.Listeners.Clear();

            // 2) Βάλε μόνο έναν default listener
            Debug.Listeners.Add(new DefaultTraceListener { Name = "Default" });

            // 3) (Προαιρετικό) Αν θες αρχείο log
            // Debug.Listeners.Add(new TextWriterTraceListener("callcrm.log") { Name = "File" });
            // Debug.AutoFlush = true;


            KeepLogFile("[Boot] Debug listeners = " + Debug.Listeners.Count);




            //System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("el-GR");


            // To start the server (e.g. in OnStartup or Main):


            if (!StartApplication(e))
            {
                //MessageBox.Show("Start application should exit cause it is ");
                Shutdown();

                return;
            }
            //MessageBox.Show("Starting CallerID Client...");

            //CallerIDClient.Properties.Resource.Culture= System.Globalization.CultureInfo.GetCultureInfo("el-GR");

            this.DispatcherUnhandledException += App_DispatcherUnhandledException;

            AppRegistry.ApplicationName = "CallerID";
            //Guid productGuid = new Guid("{BC860FC6-91D8-4A86-BB28-72B2E61E33FC}");
            Guid productGuid = new Guid("{D32AA321-93EC-4D01-80B3-EB596A26C947}");
            SoftwareLock.Locker.LoadAppsLocks(productGuid);
            WinFormUserIterface.UserInterfaceTranslator.ApplicationName = "CallerID";
            WinFormUserIterface.UserInterfaceTranslator.ProductGuid = productGuid;
            string baseAddress = "";

#if _DEBUG
                baseAddress = $"http://+:{SipClientSettings.Current.TCPPort}/";
#else

            baseAddress = $"http://{SipClientSettings.Current.IPLocalServerForCalls}:{SipClientSettings.Current.TCPPort}/";
            baseAddress = $"http://+:{SipClientSettings.Current.TCPPort}/";
#endif
            //MessageBox.Show($"Starting CallerID Server at {baseAddress}");
            try
            {
                WebApp.Start<Startup>(url: baseAddress);
            }
            catch (Exception eorror)
            {

                MessageBox.Show($"{CallerIDClient.Properties.Resource.InitializeWebAppTextError}{Environment.NewLine}baseAddress = {baseAddress}");
                MessageBox.Show(eorror.Message + Environment.NewLine + eorror.StackTrace);
                string file = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\error.log";
                MessageBox.Show($"Error file = {file}");
                KeepLogFile(eorror.ToString());
            }

            //MessageBox.Show("Start 1145");


            await InitializeDatabase();
            if (!await EnsureAppReady())
            {
                Shutdown();
                return;
            }

            //await InitializeDatabase();

            BubbleIcon = new System.Windows.Forms.NotifyIcon();
            BubbleIcon.Visible = false; // IMPORTANT: user does NOT see it


            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }

            //MessageBox.Show("Start 1");

            //int.TryParse(SipClientSettings.Current.TimeSlot, out int timeSlot);
            //var dialog = new BookingConfirmDialog(DateTime.Now, timeSlot);
            //if (dialog.ShowDialog() == true)
            //{
            //    DateTime selectedDateTime = dialog.SelectedDateTime;
            //    // Use the selected date and time as needed
            //}





            //if (!string.IsNullOrWhiteSpace(SipClientSettings.Current.ClientId))
            ClientId = SipClientSettings.Current.ClientId;

            //if (!string.IsNullOrWhiteSpace(SipClientSettings.Current.TenantId))
            Tenant = SipClientSettings.Current.TenantId;
            //MessageBox.Show($"ClientId={ClientId} Tenant={Tenant}");    
            try
            {
                CreateApplication();
            }
            catch (Exception error)
            {
            }


            //            App.InitDatabaseTask = Task.Run(async () =>
            //              {
            //                  {
            //                      if (SipClientSettings.Current.DataServer.ToLower().IndexOf("cloud") == -1)
            //                      {

            //                          EF6CodeConfig.SQLServer = SipClientSettings.Current.DataServer + @"\" + SipClientSettings.Current.DatabaseInstance;
            //                          //EF6CodeConfig.SQLServer= SipClientSettings.Current.DataServer;
            //                          EF6CodeConfig.SQLServerUserName = SipClientSettings.Current.user;
            //                          EF6CodeConfig.SQLServerPassword = SipClientSettings.Current.DatabasePassword;
            //                          EF6CodeConfig.SqlDatabaseName = "callerid";

            //                          database = new CallerID_DB();

            //                          //var sdsd= database.CallSet.Take(1).FirstOrDefault();


            //                      }
            //                      else
            //                      {


            //                          var client = new CloudDatabaseApiClient();
            //#if DEBUG

            //                          string baseUrl = "https://arionapplicationsstore.azurewebsites.net/api"; // "http://localhost/ArionApplicationsStore/api";
            //                                                                                                   //baseUrl = "http://localhost/ArionApplicationsStore/api";
            //                          string deviceID = Locker.GetDeviceID();
            //                          string appID = Locker.CurrentAppLocker.AppID;
            //                          //deviceID = "424645424642464630303039303645415047554A4530464D564339424B504D584C393237345A4D44453832335F384641365F424635335F303030315F303031425F343434415F343432325F343145322E";
            //                          //appID = "400";
            //#else
            //                          string baseUrl = "https://arionapplicationsstore.azurewebsites.net/api";
            //                          string deviceID = Locker.GetDeviceID();
            //                          string appID = Locker.CurrentAppLocker.AppID;
            //#endif

            //                          DatabaseConfig config = await client.GetDatabaseConfigAsync(baseUrl, deviceID, appID);
            //                          if (config != null)
            //                          {
            //                              Azure_EF6CodeConfig.SQLServer = config.SQLServer;
            //                              Azure_EF6CodeConfig.SQLServerUserName = config.SQLServerUserName;
            //                              Azure_EF6CodeConfig.SqlSchemaName = config.SqlSchemaName;
            //                              //Azure_EF6CodeConfig.SqlSchemaName = config.SqlSchemaName;

            //                              //Azure_EF6CodeConfig.SQLServer = config.SQLServer;
            //                              //Azure_EF6CodeConfig.SQLServerUserName = config.SQLServerUserName;
            //                              //Azure_EF6CodeConfig.SQLServerPassword = config.SQLServerPassword;
            //                              Azure_EF6CodeConfig.SqlDatabaseName = config.SqlDatabaseName;

            //                              SipClientSettings.Current.CloudExpiryDate = config.ExpiryDate;

            //                              database = new Azure_CallerID_DB();
            //                          }
            //                      }
            //                  }

            //              });


            if (!string.IsNullOrWhiteSpace(SipClientSettings.Current.DataServer))

                if (SoftwareLock.Locker.CurrentAppLocker.IsLocked())
                {
                    //#if DEBUG
                    SoftwareLock.AppLicense appLicense = new SoftwareLock.AppLicense();

                    System.Globalization.RegionInfo getRegionInfo = new System.Globalization.RegionInfo(System.Globalization.CultureInfo.CurrentCulture.LCID);
                    appLicense.ISORegionName = getRegionInfo.ThreeLetterISORegionName;
                    appLicense.ShowDialog();
                    if (SoftwareLock.Locker.CurrentAppLocker.IsLocked())
                        return;
                    //#endif
                }

            //if (!SipClientSettings.Current.PJSipPhone)
            //    StartSipSorcerySipPhone();



            ServicBusID = ServiceBusManager.GetAssignedServiceBusID(Locker.CurrentAppLocker.GetLockCode(), Locker.GetDeviceID(), Locker.CurrentAppLocker.AppID);
#if _DEBUG
                ServicBusID = "b2d47631-1341-4fd0-9d65-bed0d5b04040";
                //ServicBusID = "dc25c035-9138-4790-890a-dd24aece53c8";//Καλυτερος
                //ServicBusID = "a0895fda-b39b-4357-9234-0a9a4a8e9f0b"; // Colosseo
#endif

            AzureAIConfig.Load("https://asfameazure.blob.core.windows.net/applications/CallCRM/ai.xml");

            //await SipClientSettings.Current.GetSpeechTime();

            _ = Task.Run(async () =>
            {
                try
                {
                    await SipClientSettings.Current.GetSpeechTime();
                }
                catch { }
            });

            //string initiateAi = SipClientSettings.Current.InitiateAI;
            //string SummaryAI = SipClientSettings.Current.SummaryAI;

            //extractor.LoadInspectionTypes("https://asfameazure.blob.core.windows.net/applications/CallCRM/KTEO/inspections.xml");

            //MessageBox.Show($"start 12");
            //MessageBox.Show("11");
            //create the notifyicon (it's a resource declared in NotifyIconResources.xaml
            notifyIcon = (TaskbarIcon)FindResource("NotifyIcon");
            var popup = new IntiatializePopUp();

            // ✅ assign BEFORE showing
            this.MainWindow = popup;

            popup.Show();

            // ✅ NOW SignIn will work

            try
            {

                _kteoDomain = KteoDomainLoader.Load(SipClientSettings.Current.ProductsXmlSasUrl, SipClientSettings.Current.DomainSasUrl);

                //BuildAcronymMapFromDomain(_kteoDomain);

            }
            catch (Exception error)
            {
                (Application.Current as App).KeepLogFile($"[SoftPhone] Error loading KTEO domain: {error}");

            }


            await SignInUser();
            try
            {
                //CallerIDClient.IntiatializePopUp intiatializePopUp = new IntiatializePopUp();
                //intiatializePopUp.ShowDialog();

                //Dispatcher.BeginInvoke(new Action(() =>
                //{
                //    _initPopup = new IntiatializePopUp();
                //    _initPopup.Show();
                //}));


                //bool sipPhoneOnline = false;
                if (string.IsNullOrEmpty(SipClientSettings.Current.SipServer))
                {
                    NotifyIconViewModel.Current.theSipStatus = CallerIDClient.Properties.Resource.SipNoConfigMessage;
                    NotifyIconViewModel.Current.UpdateIconGreen(false);

                    return;
                }
                if (!string.IsNullOrWhiteSpace(SipClientSettings.Current.SipUsername))
                {
                    // NEW PJSIP ENGINE =====================================
                    SIPPhone = PjSipPhone.Instance;

                    SIPPhone.DispatchToUI = action => System.Windows.Application.Current.Dispatcher.BeginInvoke(action);


                    // Hook events
                    SIPPhone.IncomingCall += SIPPhone_IncomingCall;
                    //SIPPhone.CallAnswered += SIPPhone_AnswerCall;
                    SIPPhone.CallEnded += SIPPhone_EndOfCall;

                    if (SipClientSettings.Current.CreateLogs)
                    {

                        string dir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm";

                        if (!Directory.Exists(dir))
                            Directory.CreateDirectory(dir);
                        PjWrapperApi.pj_enable_file_logging(Path.Combine(dir, $"pjsip_log_{DateTime.Now.ToString("yyyyMMdd_HHmmss")}.txt"));
                    }

                    //      PjWrapperApi.pj_probe_audio_devices();

                    //      var (inIndex, outIndex) = AudioDeviceManager.ResolveSelectedDeviceIndices(SipClientSettings.Current.AudioInDevice, SipClientSettings.Current.AudioOutDevice);

                    //    PjWrapperApi.pj_wrapper_shutdown();

                    //     this.SIPPhone.SetAudioDevices(inIndex, outIndex);


                    MMDevice inDev = SipClientSettings.Current.AudioInDevice;
                    MMDevice outDev = SipClientSettings.Current.AudioOutDevice;

                    string inDevice = SipClientSettings.Current.AudioInDevice != null ? SipClientSettings.Current.AudioInDevice.FriendlyName : null;
                    string outDevice = SipClientSettings.Current.AudioOutDevice != null ? SipClientSettings.Current.AudioOutDevice.FriendlyName : null;

                    if (string.IsNullOrEmpty(inDevice) || string.IsNullOrEmpty(outDevice))
                    {
                        NotifyIconViewModel.Current.theSipStatus = CallerIDClient.Properties.Resource.NoAudioDevices;// "No audio devices available";
                        NotifyIconViewModel.Current.UpdateIconGreen(false);
                        NotifyIconViewModel.Current.ShowBubble(CallerIDClient.Properties.Resource.NoAudioDevices, CallerIDClient.Properties.Resource.NoAudioDevicesText);
                        return;
                    }

                    // Start PJSIP
                    SIPPhone.Start(
                        SipClientSettings.Current.TransportProtocol,
                        inDevice,
                        outDevice,
                        SipClientSettings.Current.SipUsername,
                        SipClientSettings.Current.AuthneticationID,
                        SipClientSettings.Current.Password,
                        SipClientSettings.Current.SipServer,
                        SipClientSettings.Current.pbxListeningPort,
                        SipClientSettings.Current.CreateLogs,
                        SipClientSettings.Current.GetEnabledCodecsOrdered(),
                        SipClientSettings.Current.STUNServerDetail,
                        SipClientSettings.Current.UseICE
                    );

                    if (SIPPhone.Online)
                    {
                        NotifyIconViewModel.Current.theSipStatus = CallerIDClient.Properties.Resource.SipOnlineMessage;// "SIP: Online";
                        NotifyIconViewModel.Current.UpdateIconGreen(true);
                        AudioReady = true;

                    }

                    else
                    {
                        NotifyIconViewModel.Current.theSipStatus = CallerIDClient.Properties.Resource.SipOfflineMessage;// "SIP: Offline – Unable to connect";
                        NotifyIconViewModel.Current.UpdateIconGreen(false);
                        NotifyIconViewModel.Current.ShowBubble(CallerIDClient.Properties.Resource.SipOfflineMessage, CallerIDClient.Properties.Resource.SipOfflineBody);

                    }




                    //var (inIndex, outIndex) = AudioDeviceManager.ResolveSelectedDeviceIndices(SipClientSettings.Current.AudioInDevice, SipClientSettings.Current.AudioOutDevice);
                    //if (inIndex < 0 || outIndex < 0)
                    //{
                    //    NotifyIconViewModel.Current.theSipStatus = CallerIDClient.Properties.Resource.NoAudioDevices;// "No audio devices available";
                    //    NotifyIconViewModel.Current.UpdateIconGreen(false);
                    //    NotifyIconViewModel.Current.ShowBubble(CallerIDClient.Properties.Resource.NoAudioDevices, CallerIDClient.Properties.Resource.NoAudioDevicesText);
                    //}
                    //else
                    //{
                    //this.SIPPhone.SetAudioDevices(inIndex, outIndex);
                    //    AudioReady = true;
                    //}
                }

                //await SignInUser();

                Task.Run(async () =>
                {
                    while (true)
                    {
                        System.Threading.Thread.Sleep(200);

                        if (!AudioReady)
                        {
                            System.Threading.Thread.Sleep(200);
                            continue;
                        }

                        if (await IsOnline())
                        {


                            //ReadyToUse = SIPPhone.Online;

                            //if (ReadyToUse)
                            //{
                            _ = Dispatcher.BeginInvoke(new Action(() =>
                            {
                                //this.SignInUser();
                            }));

                            //}

                            break;
                        }
                        else
                            System.Threading.Thread.Sleep(5000);
                    }

                });

                //MessageBox.Show("Start 3");


                //TapiCallerID is deprecated from us;
                //if (Tapi2CallerID == null)
                //    Tapi2CallerID = new Tapi2CallerID();


                CallerIDServerProxy.Start();
                // CallerIDServerProxy.SendCallData("2104171901");



                //MessageBox.Show("12");
                //Tapi2CallerID = new Tapi2CallerID();
                //Tapi2CallerID.IncomingCall += Tapi2CallerID_IncomingCall;

                //MessageBox.Show("13");

            }
            catch (Exception error)
            {
                if (error.InnerException != null)
                    MessageBox.Show("error here = " + error.InnerException.Message + Environment.NewLine + error.InnerException.StackTrace);
                else

                    MessageBox.Show("error there = " + error.Message + Environment.NewLine + error.StackTrace);

            }

            if (!string.IsNullOrEmpty(assemblyQualifiedName))
            {
                string plugindll = (assemblyQualifiedName.Split(',')[1] + ".dll").Trim();
                if (File.Exists(AppDomain.CurrentDomain.BaseDirectory + plugindll))
                {
                    try
                    {

                        string fullName = assemblyQualifiedName.Split(',')[0];

                        var assembly = Assembly.LoadFrom(AppDomain.CurrentDomain.BaseDirectory + plugindll);

                        var type = assembly.GetType(fullName);

                        CallerIDPlugin = Activator.CreateInstance(type) as CallerIDExtensions.ICallerIDPlugin;

                        CallerIDPlugin.Initialize(SipClientSettings.Current.PluginSettings);
                        //var table = await CallerIDPlugin.GetCallerID("1212");
                    }
                    catch (Exception error)
                    {
                        MessageBox.Show(error.Message + Environment.NewLine + error.StackTrace);
                    }

                    try
                    {

                    }
                    catch (Exception error)
                    {


                    }
                }
            }

            //MicrosoftGraph.GraphHelper.InitializeGraphForUserAuth(SipClientSettings.Current, (info, cancel) =>
            //{
            //    // Display the device code message to
            //    // the user. This tells them
            //    // where to go to sign in and provides the
            //    // code to use.
            //    Console.WriteLine(info.Message);
            //    return Task.FromResult(0);
            //});



        }





        public static void CreateApplication()
        {
            BrokerOptions brokerOptions = new BrokerOptions(BrokerOptions.OperatingSystems.Windows);
            Tenant = "organizations";

            ClientId = SipClientSettings.Current.ClientId;

            if (string.IsNullOrEmpty(ClientId))
                return;

            _clientApp = PublicClientApplicationBuilder.Create(ClientId)
                .WithAuthority($"{Instance}{Tenant}")
                .WithDefaultRedirectUri()
                .WithBroker(brokerOptions)
                .Build();

            MsalCacheHelper cacheHelper = CreateCacheHelperAsync().GetAwaiter().GetResult();

            // Let the cache helper handle MSAL's cache, otherwise the user will be prompted to sign-in every time.
            cacheHelper.RegisterCache(_clientApp.UserTokenCache);

        }

        //public static CallDataExtractor extractor = new CallDataExtractor();


        private async Task<bool> EnsureAppReady()
        {
            while (true)
            {
                if (!IsDatabaseConfigured())
                {
                    // ✅ IMPORTANT
                    var settings = new SipSettingsWindow()
                    {
                        //IsWizardMode = true
                    };

                    if (settings.ShowDialog() != true)
                        return false;
                }

                if (await TestDatabaseConnection())
                    break;

                MessageBox.Show("Cannot connect to database. Please fix settings.");
            }

            return true;
        }
        private bool IsDatabaseConfigured()
        {
            return !string.IsNullOrWhiteSpace(SipClientSettings.Current.DataServer);
        }

        private async Task<bool> TestDatabaseConnection()
        {
            try
            {
                var conn = new SqlConnection();
                if (SipClientSettings.Current.DataServer.IndexOf("cloud") == -1)
                {
                    conn.ConnectionString =
                        $"Server={SipClientSettings.Current.DataServer}\\{SipClientSettings.Current.DatabaseInstance};" +
                        $"User Id={SipClientSettings.Current.user};Password={SipClientSettings.Current.DatabasePassword};";
                }
                else
                {
                    conn.ConnectionString = $"Data Source={Azure_EF6CodeConfig.SQLServer};Initial Catalog={Azure_EF6CodeConfig.SqlDatabaseName};User ID={Azure_EF6CodeConfig.SQLServerUserName};Password={Azure_EF6CodeConfig.SQLServerPassword};";
                }
                await conn.OpenAsync();
                return true;
            }
            catch
            {
                return false;
            }

        }

        string[] scopes = new string[] { "User.Read", "MailboxSettings.Read", "Calendars.ReadWrite" };

        public Domain _kteoDomain;
        public async Task<Microsoft.Graph.Models.Calendar> GetCalendar(Window window)
        {
            //MessageBox.Show("STEP 1");

            AuthenticationResult authResult = null;
            //var app = App.PublicClientApp;

            // if the user signed-in before, remember the account info from the cache
            if (App.PublicClientApp == null)
                return null;

            var accounts = (await App.PublicClientApp.GetAccountsAsync()).ToList();

            OfficeAccount = accounts.FirstOrDefault();

            //var acounts = await (App.PublicClientApp).GetAccountsAsync();
            //MessageBox.Show("STEP 2");
            //OfficeAccount = (await App.PublicClientApp.GetAccountsAsync()).FirstOrDefault();
            //MessageBox.Show("STEP 3");
            //var accounts = (await App.PublicClientApp.GetAccountsAsync()).ToArray();
            //MessageBox.Show("STEP 4");
            //if (OfficeAccount != null)
            //{
            //    await App.PublicClientApp.RemoveAsync(OfficeAccount);

            //    var result = await app.AcquireTokenInteractive(scopes)
            //            .WithParentActivityOrWindow(new WindowInteropHelper(window).Handle) // WPF example
            //            .ExecuteAsync();

            //    //var result = await app.AcquireTokenInteractive(scopes)
            //    //      .WithPrompt(Prompt.SelectAccount)
            //    //      .ExecuteAsync();
            //}

            //GetUsers(window);

            // otherwise, try with the Windows account
            //            if (OfficeAccount == null)
            //            {
            //                MessageBox.Show("Office account = NULL");
            //                try
            //                {
            //                    // Open the sign-in window
            //                    var result = await App.PublicClientApp.AcquireTokenInteractive(scopes)
            //                        .WithParentActivityOrWindow(new WindowInteropHelper(window).Handle) // WPF example
            //                        .ExecuteAsync();
            //                    // result is of type AuthenticationResult
            //                    OfficeAccount = result.Account;




            //                }
            //                catch (MsalException ex)
            //                {

            //                }

            //                if (OfficeAccount == null)
            //                {
            //                    // If no account is found, use the OS account
            //                    OfficeAccount = PublicClientApplication.OperatingSystemAccount;
            //                }
            //            }
            //            MessageBox.Show("Step 5");
            //            try
            //            {
            //                //authResult = await app.AcquireTokenInteractive(scopes).WithAccount(firstAccount).ExecuteAsync();

            //                authResult = await App.PublicClientApp.AcquireTokenSilent(scopes, OfficeAccount)
            //                    .ExecuteAsync();
            //                MessageBox.Show("Step 6");

            //                if (authResult.ExpiresOn <= DateTimeOffset.UtcNow.AddMinutes(15))
            //                {
            //                    MessageBox.Show("Step 7");
            //                    // Token is about to expire — reacquire it
            //                    authResult = await App.PublicClientApp.AcquireTokenSilent(scopes, OfficeAccount).WithForceRefresh(true).ExecuteAsync();
            //                }
            //                MessageBox.Show("Step 8");
            //            }
            //            catch (MsalUiRequiredException ex)
            //            {
            //#if DEBUG
            //                Console.WriteLine($"MsalUiRequiredException: {ex.Message}");
            //#endif

            //                authResult = await App.PublicClientApp
            //                    .AcquireTokenInteractive(scopes)
            //                    .WithPrompt(Prompt.SelectAccount)
            //                    .WithParentActivityOrWindow(
            //                        new WindowInteropHelper(window).Handle)
            //                    .ExecuteAsync();

            //                OfficeAccount = authResult.Account;

            //            //try
            //            //{
            //            //    //    authResult = await app.AcquireTokenInteractive(scopes)
            //            //    //        .WithAccount(firstAccount)
            //            //    //        .WithParentActivityOrWindow(new WindowInteropHelper(this.MainWindow).Handle)
            //            //    //        .WithPrompt(Prompt.SelectAccount)
            //            //    //        .ExecuteAsync();
            //            //    //}
            //            //    //catch (MsalException msalex)
            //            //    //{
            //            //    //    ResultText.Text = $"Error Acquiring Token:{System.Environment.NewLine}{msalex}";
            //            //    //}
            //            //}
            //            //catch (Exception ex)
            //            //{
            //            //    //ResultText.Text = $"Error Acquiring Token Silently:{System.Environment.NewLine}{ex}";
            //            //    return;
            //            //}





            //        }
            if (OfficeAccount == null)
            {
                //authResult = await App.PublicClientApp
                //    .AcquireTokenInteractive(scopes)
                //    .WithPrompt(Prompt.SelectAccount)
                //    .WithParentActivityOrWindow(
                //        new WindowInteropHelper(window).Handle)
                //    .ExecuteAsync();
                authResult = await GetTokenAsync(scopes, new WindowInteropHelper(window).Handle);
                OfficeAccount = authResult.Account;
            }
            else
            {
                try
                {
                    authResult = await App.PublicClientApp
                        .AcquireTokenSilent(scopes, OfficeAccount)
                        .ExecuteAsync();
                }
                catch (MsalUiRequiredException)
                {
                    //authResult = await App.PublicClientApp
                    //    .AcquireTokenInteractive(scopes)
                    //    .WithPrompt(Prompt.SelectAccount)
                    //    .WithParentActivityOrWindow(
                    //        new WindowInteropHelper(window).Handle)
                    //    .ExecuteAsync();
                    authResult = await GetTokenAsync(scopes, new WindowInteropHelper(window).Handle);
                    OfficeAccount = authResult.Account;
                }
            }
            //MessageBox.Show("Step 9");
            if (authResult != null)
            {

                //MessageBox.Show("Step 10");
                var authProvider = new GraphAuthProvider(authResult.AccessToken);


                try
                {
                    SetGraphClient(new GraphServiceClient(authProvider), authResult);
                    //string userID = OfficeAccount.Username;
                    //MessageBox.Show("Step 11");


                    var httpClient = new HttpClient();
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authResult.AccessToken);

                    //var mailboxSettings = await GraphClient.Users[userID].MailboxSettings.GetAsync();
                    var mailboxSettings = await GraphClient.Me.MailboxSettings.GetAsync();

                    if (mailboxSettings?.WorkingHours != null)
                        WorkingHours = mailboxSettings.WorkingHours;

                    var sdsd = WorkingHours.DaysOfWeek?.ToArray();

                    //var response = await httpClient.GetAsync($"https://graph.microsoft.com/v1.0/users/{userID}/mailboxSettings");
                    //var content = await response.Content.ReadAsStringAsync();

                    //Console.WriteLine(content);
                }
                catch (Exception error)
                {
                    MessageBox.Show(error.Message + Environment.NewLine + error.StackTrace);

                }
                //MessageBox.Show("Step 12");

                //try
                //{
                //    //var usersResponse = await GraphClient.Users
                //    //.GetAsync(requestConfiguration =>
                //    //{
                //    //    requestConfiguration.QueryParameters.Top = 999; // max page size
                //    //    requestConfiguration.Headers.Add("ConsistencyLevel", "eventual");
                //    //    requestConfiguration.QueryParameters.Count = true;
                //    //});

                //    MessageBox.Show("Step 121");

                //    List<Microsoft.Graph.Models.User> allUsers = new List<Microsoft.Graph.Models.User>();
                //    MessageBox.Show("Step 122");
                //    if (usersResponse?.Value != null)
                //    {
                //        usersResponse?.Value.ForEach(user =>
                //        {
                //            if (user != null && user.UserPrincipalName != null)
                //            {
                //                // Filter out users with no UserPrincipalName
                //                allUsers.Add(user);
                //            }
                //        });

                //    }


                //}
                //catch (Exception error)
                //{
                //    MessageBox.Show("Error getting users: " + error.Message + Environment.NewLine + error.StackTrace);

                //}


                var calendars = (await GraphClient.Me.Calendars.GetAsync())?.Value;

                //MessageBox.Show("Step 13");
                KeepLogFile($"UI Thread? {Application.Current.Dispatcher.CheckAccess()}");


                //SipClientSettings.Current.Calendars.Clear();
                //if (calendars != null)
                //{
                //    foreach (var calendar in calendars)
                //    {
                //        var name = calendar.Name;
                //        SipClientSettings.Current.Calendars.Add(calendar);


                //    }
                //}
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    KeepLogFile($"Thread={Thread.CurrentThread.ManagedThreadId}");

                    SipClientSettings.Current.Calendars.Clear();

                    if (calendars != null)
                    {
                        foreach (var calendar in calendars)
                        {
                            SipClientSettings.Current.Calendars.Add(calendar);
                        }
                    }
                });
                return SipClientSettings.Current.Calendar;


            }
            //MessageBox.Show("Step 14");
            return null;
        }

        private void SetGraphClient(GraphServiceClient graphServiceClient, AuthenticationResult authResult)
        {
            _GraphClient = graphServiceClient;
            AuthResult = authResult;

        }

        //private void GetUsers(Window window)
        //{
        //    BrokerOptions brokerOptions = new BrokerOptions(BrokerOptions.OperatingSystems.Windows);

        //    var app = PublicClientApplicationBuilder.Create(ClientId)
        //    .WithAuthority($"{Instance}{Tenant}")
        //    .WithDefaultRedirectUri()
        //    .WithBroker(brokerOptions)
        //    .WithParentActivityOrWindow(() => Process.GetCurrentProcess().MainWindowHandle)
        //    .Build();


        //    ;
        //    //            
        //    //.WithDefaultRedirectUri()
        //    //.WithBroker(true)
        //    //.WithParentActivityOrWindow(() => Process.GetCurrentProcess().MainWindowHandle)
        //    //.Build();

        //    Task.Run(async () =>
        //    {

        //        try
        //        {
        //            string[] scopes = new[] { "User.Read.All" };

        //            AuthenticationResult authResult = await app
        //                .AcquireTokenInteractive(scopes)
        //                .ExecuteAsync();

        //            string accessToken = authResult.AccessToken;




        //            var httpClient = new HttpClient();
        //            httpClient.DefaultRequestHeaders.Authorization =
        //                new AuthenticationHeaderValue("Bearer", accessToken);

        //            var response = await httpClient.GetAsync("https://graph.microsoft.com/v1.0/users/{user-id}/mailboxSettings");
        //            var content = await response.Content.ReadAsStringAsync();

        //            Console.WriteLine(content);
        //        }
        //        catch (Exception error)
        //        {
        //        }
        //    });
        //}

        private static async Task<MsalCacheHelper> CreateCacheHelperAsync()
        {
            // Since this is a WPF application, only Windows storage is configured
            var storageProperties = new StorageCreationPropertiesBuilder(
                              System.Reflection.Assembly.GetExecutingAssembly().GetName().Name + ".msalcache.bin",
                              MsalCacheHelper.UserRootDirectory)
                                .Build();

            MsalCacheHelper cacheHelper = await MsalCacheHelper.CreateAsync(
                        storageProperties,
                        new TraceSource("MSAL.CacheTrace"))
                     .ConfigureAwait(false);

            return cacheHelper;
        }


        //private void SIPPhone_SipPhoneStartedSuccessful(SIPSorcery.SIP.SIPURI obj)
        //{
        //    throw new NotImplementedException();
        //}

        public event SignedInUserChangedHandle SignedInUserChanged;
        public SignedInUserData SignedInUser { get; set; }

        //private async void InitializeGraph()
        //{
        //    var scopes = new[] { "User.Read" };

        //    // Multi-tenant apps can use "common",
        //    // single-tenant apps must use the tenant ID from the Azure portal
        //    var tenantId = "common";

        //    // Value from app registration
        //    var clientId = Guid.NewGuid().ToString();
        //    var clientSecret = "Patrikiadis1967";

        //    // using Azure.Identity;
        //    var options = new TokenCredentialOptions
        //    {
        //        AuthorityHost = AzureAuthorityHosts.AzurePublicCloud,
        //    };
        //    var clientSecretCredential = new ClientSecretCredential(tenantId, clientId, clientSecret, options);

        //    // https://learn.microsoft.com/dotnet/api/azure.identity.devicecodecredential
        //    //var deviceCodeCredential = new DeviceCodeCredential(options);

        //    var GraphClient = new GraphServiceClient(clientSecretCredential, scopes);

        //    //var result = await GraphClient.Users["{user id}"].Presence.GetAsync();

        //    var resul = GraphClient.Me.GetAsync();






        //    var requestBody = new Microsoft.Graph.Models.Application
        //    {
        //        DisplayName = "CallerID"

        //    };

        //    // To initialize your GraphClient, see https://learn.microsoft.com/en-us/graph/sdks/create-client?from=snippets&tabs=csharp
        //    var result1 = GraphClient.Applications.PostAsync(requestBody);

        //    var res = GraphClient.Me.GetAsync();


        //}



        private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            KeepLogFile($"App_DispatcherUnhandledException Exception =  {e.Exception.Message.ToString()} {Environment.NewLine} {e.Exception.InnerException?.Message}");
        }

        //private void SIPPhone_SipPhoneStartedSuccessful(SIPSorcery.SIP.SIPURI obj)
        //{
        //    Application.Current.Dispatcher.BeginInvoke(new Action(() => { /*MessageBox.Show("1111"); */}));
        //}

        private void SIPPhone_AnswerCall(ICall arg)
        {

            KeepLogFile($"[TRACE] CallAnswered event received. CallID={arg.CallID}");

            _ = Dispatcher.BeginInvoke(new Action(() =>
           {
               KeepLogFile($"[TRACE] MainWindow={Application.Current.MainWindow?.GetType().Name}");
               if (Application.Current.MainWindow is CallerIDClient.SoftPhone)
                   (Application.Current.MainWindow as CallerIDClient.SoftPhone).CallAnswered(arg);

           }));


            //return true;
        }


        private static System.Threading.Mutex mutex;




        private void SIPPhone_EndOfCall(ICall arg)
        {
            KeepLogFile($"[TRACE] EndOfCall callId={arg.CallID}");

            if (ActiveCalls.Remove(arg.CallID.ToString()))
            {
                KeepLogFile($"[TRACE] Removed call {arg.CallID} from ActiveCalls");
            }
            else
            {
                KeepLogFile($"[TRACE] Call {arg.CallID} NOT found in ActiveCalls");
            }
            //_ = Dispatcher.BeginInvoke(new Action(() =>
            //{ /* Your code here */

            //    //if (!SipClientSettings.Current.KeepPopupOpen)
            //    //{
            //    if (Application.Current.MainWindow != null)
            //    {
            //        if (Application.Current.MainWindow == CloseWindowOnHungUp)
            //        {
            //            if (CloseWindowOnHungUp?.IncommingCall?.Αnswered == false)
            //            {

            //                Application.Current.MainWindow.Close();
            //                Application.Current.MainWindow = null;
            //                CloseWindowOnHungUp = null;
            //            }
            //        }
            //        if (Application.Current.MainWindow is CallerIDClient.SoftPhone)
            //        {



            //            (Application.Current.MainWindow as CallerIDClient.SoftPhone).CallEnded(arg);
            //            //(App.Current as App).CurrentSoftPhone = null;
            //            //OpenNextQueuedCall();
            //        }
            //    }
            //    //}
            //}));
            //return true;

        }



        //string FormatPhoneNumber(string phone)
        //{
        //    if (!string.IsNullOrEmpty(SipClientSettings.Current.DigitToOmmit))
        //        return phone.Replace(SipClientSettings.Current.DigitToOmmit, "").Trim();
        //    return phone;
        //}
        public ICall _activeCall;
        private void SIPPhone_IncomingCall(ICall call)
        {
            KeepLogFile($"[TRACE] SIPPhone_IncomingCall ENTER callId={call.CallID}");

            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    string raw = call.CallNumber;
                    string phone = Regex.Match(raw, @"\d+").Value;
                    //string callID = call.CallID.ToString();
                    string callUID = Guid.NewGuid().ToString("N");
                    _activeCall = call;
                    this.OnIncommingCall(phone, callUID, call);



                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error on incoming call: " + ex.Message);
                }
            }));
        }

        //private void SIPPhone_IncomingCall(ICall call)
        //{

        //    Dispatcher.BeginInvoke(() =>
        //    {
        //        try
        //        {
        //            // Extract phone number from sip:210XXXX@domain
        //            string raw = call.CallNumber;
        //            string phone = raw;
        //            phone = System.Text.RegularExpressions.Regex.Match(call.CallNumber, @"\d+").Value;

        //            //if (!string.IsNullOrEmpty(raw))
        //            //{
        //            //    if (raw.Contains("sip:"))
        //            //    {
        //            //        int start = raw.IndexOf("<sip");
        //            //        phone = raw.Substring(0, start);
        //            //    }
        //            //}
        //            string callID = call.CallID.ToString();

        //            // ✅ Call the existing business logic
        //            this.OnIncommingCall(phone, callID, call);

        //            // ✅ Show SoftPhone
        //            //CallerIDClient.SoftPhone win = new CallerIDClient.SoftPhone()
        //            //{
        //            //    Caller = phone,
        //            //    SipCall = call
        //            //};

        //            //call.CallAudioMediaStream = win; // important!

        //            //win.Show();
        //            //(App.Current as App).CurrentSoftPhone = win;
        //        }
        //        catch (Exception ex)
        //        {
        //            MessageBox.Show("Error on incoming call: " + ex.Message);
        //        }
        //    });

        //    //return true;

        //    //var callRequest = (call as SipPhone.SIPCall)?.SipRequest;




        //    //string phone = call.CallNumber;

        //    //string callID = call.CallID;

        //    //OnIncommingCall(phone, callID, call);

        //    //return true;
        //}


        //public int KeepLogFile(out string filename)
        //{
        //    // Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt";
        //    filename = "";
        //    Microsoft.Win32.RegistryKey reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM", true);
        //    int ret_val = 0;

        //    if (reg == null)
        //    {
        //        reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM", true);
        //        reg.SetValue("LogFileName", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt");
        //        reg.SetValue("CreateLogs", 0);

        //    }


        //    try
        //    {

        //        string ss = reg.GetValue("CreateLogs").ToString();
        //        int.TryParse(ss, out ret_val);
        //        filename = reg.GetValue("LogFileName").ToString();
        //        if (!string.IsNullOrEmpty(filename))
        //        {
        //            if (!Directory.Exists(Path.GetDirectoryName(filename)))
        //                Directory.CreateDirectory(Path.GetDirectoryName(filename));
        //        }
        //    }
        //    catch (Exception error)
        //    {



        //    }
        //    reg.Close();
        //    return ret_val;

        //}

        public void KeepLogFile(string text, string title = "", bool AIInfo = false)
        {
            // Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt";

            //Microsoft.Win32.RegistryKey reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM", true);
            //int ret_val = 0;

            //if (reg == null)
            //{
            //    reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM", true);
            //    reg.SetValue("LogFileName", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt");
            //    reg.SetValue("CreateLogs", 0);

            //}
            if (_loggingEnabled == false)
                return;

            Log.Information("{Text}", text);

            //try
            //{

            //    string ss = reg.GetValue("CreateLogs").ToString();
            //    int.TryParse(ss, out ret_val);
            //    string filename = reg.GetValue("LogFileName").ToString();
            //    if (!string.IsNullOrEmpty(filename))
            //    {
            //        if (!Directory.Exists(Path.GetDirectoryName(filename)))
            //            Directory.CreateDirectory(Path.GetDirectoryName(filename));
            //        lock (_logLock)
            //        {

            //            File.AppendAllText(filename, $"{DateTime.Now} - {title} - {text} {Environment.NewLine}");
            //            Console.WriteLine(filename, $"{DateTime.Now} - {title} - {text} {Environment.NewLine}");
            //        }
            //    }
            //}
            //catch (Exception error)
            //{



            //}
            //reg.Close();

        }
        public void KeepLogFile(Exception ex, string title = "")
        {
            if (!_loggingEnabled)
                return;

            Log.Error(ex, title);
        }


        Dictionary<string, CallerIDClient.SoftPhone> ActiveCalls = new Dictionary<string, CallerIDClient.SoftPhone>();


        public class QueuedCall
        {
            public ICall Call { get; set; }
            public IncomingCallEntry IncomingCall { get; set; }
            public string Phone { get; set; }
        }


        private readonly ConcurrentQueue<QueuedCall> _waitingCalls = new ConcurrentQueue<QueuedCall>();
        public void OpenNextQueuedCall()
        {
            if (_waitingCalls.TryDequeue(out var queued))
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    var win = new SoftPhone()
                    {
                        Caller = queued.Phone,
                        IncommingCall = queued.IncomingCall,
                        SipCall = queued.Call
                    };

                    queued.Call.CallAudioMediaStream = win;

                    CurrentSoftPhone = win;
                    ActiveCalls[queued.Call.CallID.ToString()] = win;
                    CloseWindowOnHungUp = win;

                    win.Show();

                    KeepLogFile($"[QUEUE] Opened queued call {queued.Call.CallID}");
                }));
            }
        }

        public async void OnIncommingCall(string phone, string callID, ICall call)
        {


            KeepLogFile($"[TRACE] OnIncommingCall ENTER callID={callID} ActiveCalls={ActiveCalls.Count}");

            //MessageBox.Show(App.InitDatabaseTask == null ? "InitDatabaseTask NULL" : $"InitDatabaseTask Status={App.InitDatabaseTask.Status}");

            ////await App.InitDatabaseTask;
            //if (App.InitDatabaseTask != null)
            //    await App.InitDatabaseTask;

            bool tmp = database != null;

            KeepLogFile($"{DateTime.Now} - Incoming call  = {phone} CallID = {callID}{Environment.NewLine}");




            _ = Dispatcher.BeginInvoke(new System.Action(async () =>
        {
            var callEntity = database.CallSet.Where(x => x.CallUID == callID).FirstOrDefault();

            if (callEntity == null)
            {
                //callEntity = new Call() { CallingNumber = phone, CallUID = callID, CallDate = DateTime.Now };
                callEntity = new Call() { CallingNumber = phone, CallUID = Guid.NewGuid().ToString("N"), PjSipCallId = call.CallID, CallDate = DateTime.Now };
                if (SipClientSettings.Current.SaveAllCalls == true)
                {

                    var CurrentCaller = (from PhoneNumber in App.database.PhoneNumberSet
                                         where PhoneNumber.Number == phone
                                         select PhoneNumber.CallingPerson).FirstOrDefault();

                    callEntity.CallingPerson = CurrentCaller;
                    database.CallSet.Add(callEntity);
                    database.SaveChanges();
                }

            }

            IncomingCallEntry incomingCall = new IncomingCallEntry() { CallerId = phone, CallingTimestab = DateTime.Now.ToString(), Call = call, CallID = callID, CallEntity = callEntity };



            incomingCall.GetCallerData(Dispatcher);

            //notifyIcon.ShowBalloonTip("CallCRM","Yeia soy",BalloonIcon.Info);


            CallsHistory.Insert(0, incomingCall);
            if (CallsHistory.IncommingCalls.Count > 100)
                CallsHistory.IncommingCalls.Remove(CallsHistory.IncommingCalls.Last());

            if (SipClientSettings.Current.KeepPopupOpen == true)
            {

#if DEBUG
                phone = "2104122858";
                phone = "6944202027";
                phone = "2104121504";
                phone = "6973773142";
                phone = "6932204045";
                //phone = "6942807183";
#endif

                try
                {
                    CallerIDEntities.CallerTask callingTask = null;

                    try
                    {
                        callingTask = await GetTaakForIncommingCall(phone);
                    }
                    catch (Exception error)
                    {
                        try
                        {
                            (App.Current as App).KeepLogFile($"{DateTime.Now} - Exception in Incoming call  = {error.Message} - InnerException = {error.InnerException}{Environment.NewLine}");
                        }
                        catch (Exception dsdsfsd)
                        {
                            (App.Current as App).KeepLogFile($"{DateTime.Now} - incomi = {dsdsfsd.Message}  {Environment.NewLine}");
                        }
                    }
                    if (callingTask != null)
                    {
                        var contact = CallingTasksWindow.GetCallingTaskContact(callingTask);
                        //MessageBox.Show($"the calling number is {phone} and callingtask phone is {callingTask.Phone} - {callingTask.MobilePhone} - {callingTask.ExtraPhone}");
                        //var contact = (from PhoneNumber in App.database.PhoneNumberSet
                        //               where PhoneNumber.Number == callingTask.Phone || PhoneNumber.Number == callingTask.MobilePhone || PhoneNumber.Number == callingTask.ExtraPhone
                        //               select PhoneNumber).ToList().Where(x => !string.IsNullOrWhiteSpace(x.Number)).FirstOrDefault()?.CallingPerson;
                        //if (contact != null)
                        //    MessageBox.Show($"Contact found for incoming call {phone} ");
                        //else
                        //    MessageBox.Show($"No contact found for incoming call {phone} ");


                        KeepLogFile($"[TRACE] Lookup ActiveCalls for {call.CallID}");
                        if (ActiveCalls.TryGetValue(call.CallID.ToString(), out var softPhone))
                        {
                            KeepLogFile($"[TRACE] EXISTING SoftPhone found for {call.CallID}");
                            CloseWindowOnHungUp = softPhone;
                        }
                        else
                        {
                            //if ((App.Current as App).CurrentSoftPhone != null)
                            //{
                            //    (App.Current as App).CurrentSoftPhone.Activate();
                            //    KeepLogFile($"[TRACE] SoftPhone already open. Ignoring popup for call {callID}");
                            //    return;
                            //}
                            if ((App.Current as App).CurrentSoftPhone != null)
                            {
                                _waitingCalls.Enqueue(new QueuedCall
                                {
                                    Call = call,
                                    IncomingCall = incomingCall,
                                    Phone = phone
                                });

                                KeepLogFile($"[QUEUE] Queued call {call.CallID}");

                                (App.Current as App).CurrentSoftPhone.Activate();
                                return;
                            }

                            KeepLogFile($"[TRACE] Creating NEW SoftPhone for {call.CallID}");
                            CloseWindowOnHungUp = new CallerIDClient.SoftPhone(callingTask, contact, call) { Caller = phone, IncommingCall = incomingCall, SipCall = call };
                            (App.Current as App).CurrentSoftPhone = CloseWindowOnHungUp;
                            ActiveCalls[call.CallID.ToString()] = CloseWindowOnHungUp;
                        }


                    }
                    else
                    {
                        if (ActiveCalls.TryGetValue(call.CallID.ToString(), out var softPhone))
                            CloseWindowOnHungUp = softPhone;
                        else
                        {
                            //if ((App.Current as App).CurrentSoftPhone != null)
                            //{
                            //    (App.Current as App).CurrentSoftPhone.Activate();
                            //    KeepLogFile($"[TRACE] SoftPhone already open. Ignoring popup for call {callID}");
                            //    return;
                            //}
                            if ((App.Current as App).CurrentSoftPhone != null)
                            {
                                _waitingCalls.Enqueue(new QueuedCall
                                {
                                    Call = call,
                                    IncomingCall = incomingCall,
                                    Phone = phone
                                });

                                KeepLogFile($"[QUEUE] Queued call {call.CallID}");

                                (App.Current as App).CurrentSoftPhone.Activate();
                                return;
                            }

                            CloseWindowOnHungUp = new CallerIDClient.SoftPhone() { Caller = phone, IncommingCall = incomingCall, SipCall = call };
                            (App.Current as App).CurrentSoftPhone = CloseWindowOnHungUp;
                            call.CallAudioMediaStream = CloseWindowOnHungUp;

                            //try
                            //{
                            //    call.Answer();
                            //    SIPPhone_AnswerCall(call);
                            //}
                            //catch (Exception ex)
                            //{
                            //    Console.WriteLine($"Answer error: {ex}");
                            //}

                            ActiveCalls[call.CallID.ToString()] = CloseWindowOnHungUp;
                        }
                    }


                    //MessageBox.Show("SHOWING WINDOW");

                    Application.Current.MainWindow = CloseWindowOnHungUp;
                    KeepLogFile($"[TRACE] Window IsVisible={CloseWindowOnHungUp.IsVisible}");

                    if (!CloseWindowOnHungUp.IsVisible)
                    {
                        KeepLogFile($"[TRACE] SHOWING POPUP callId={call.CallID}");
                        Application.Current.MainWindow.Show();
                    }
                    else
                    {
                        KeepLogFile($"[TRACE] POPUP ALREADY VISIBLE callId={call.CallID}");
                    }
                }
                catch (Exception error)
                {
                    KeepLogFile(error);

                }
            }

        }));
        }
        public void InvokeCallAnswered(ICall call)
        {
            SIPPhone_AnswerCall(call);
        }


        public SoftPhone CurrentSoftPhone { get; set; }

        //string file = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\incoming_exception.txt";

        public async Task<CallerIDEntities.CallerTask> GetTaakForIncommingCall(string callingNumber)
        {
            try
            {
                var client = new HttpClient();
                var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}IncommingCall?callingNumber={callingNumber}");
                //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SkipTask?taskID={taskID}");
                var response = await client.SendAsync(request);
                response.EnsureSuccessStatusCode();


                string content = await response.Content.ReadAsStringAsync();
                KeepLogFile(content);
                return Newtonsoft.Json.JsonConvert.DeserializeObject<CallerTask>(content);
            }
            catch (Exception ex)
            {


            }
            return null;
        }



        public static CallsHistory CallsHistory = new CallsHistory();




        public bool Tapi_IncomingCall(string callerNumber)
        {
            //PDARestaurantServer.BeginProcessMessage(string.Format("<PDAProperties><Message><PDAName PDAName=\"pdaUSER\"/><MessageCode MessageCode=\"70\"/><ClientTelephone ClientTelephone=\"{0}\"/><TableNumber TableNumber=\"\"/><TransferTableNumber TransferTableNumber=\"0\"/><CloseTable PrintBill=\"0\"/><BillPerItem BillPerItem=\"0\"/></Message></PDAProperties>", clientTelephone), new AsyncCallback(ProcessMessageCallBack), mAsyncState);
            //if (!string.IsNullOrWhiteSpace(Tapi2CallerID.DigitToOmmit))
            //{
            //    int len = Tapi2CallerID.DigitToOmmit.Length;
            //    if (phone.Substring(0, len) == Tapi2CallerID.DigitToOmmit)
            //    {
            //        phone = phone.Substring(len);
            //    }
            //}

            //MessageBox.Show("Incoming Call from " + callerNumber);


            string phone = callerNumber;

            string callID = Guid.NewGuid().ToString("N");

            _ = Dispatcher.BeginInvoke(new System.Action(() =>
            {
                var callEntity = database.CallSet.Where(x => x.CallUID == callID).FirstOrDefault();
                if (callEntity == null)
                {
                    callEntity = new Call() { CallingNumber = phone, CallUID = callID, CallDate = DateTime.Now };
                    if (SipClientSettings.Current.SaveAllCalls == true)
                    {

                        var CurrentCaller = (from PhoneNumber in App.database.PhoneNumberSet
                                             where PhoneNumber.Number == phone
                                             select PhoneNumber.CallingPerson).FirstOrDefault();

                        callEntity.CallingPerson = CurrentCaller;
                        database.CallSet.Add(callEntity);
                        database.SaveChanges();
                    }

                }

                IncomingCallEntry incomingCall = new IncomingCallEntry() { CallerId = phone, CallingTimestab = DateTime.Now.ToString(), Call = null, CallID = callID, CallEntity = callEntity };



                incomingCall.GetCallerData(Dispatcher);

                //notifyIcon.ShowBalloonTip("CallCRM","Yeia soy",BalloonIcon.Info);


                CallsHistory.Insert(0, incomingCall);
                if (CallsHistory.IncommingCalls.Count > 100)
                    CallsHistory.IncommingCalls.Remove(CallsHistory.IncommingCalls.Last());

                if (SipClientSettings.Current.KeepPopupOpen == true)
                {

                    CloseWindowOnHungUp = new CallerIDClient.SoftPhone() { Caller = phone, IncommingCall = incomingCall };
                    Application.Current.MainWindow = CloseWindowOnHungUp;
                    Application.Current.MainWindow.Show();
                }

            }));

            return true;
        }



        static IServiceBusManager _ServiceBusManager;
        static GraphServiceClient _GraphClient;

        static AuthenticationResult AuthResult;
        //public static Task InitDatabaseTask;

        internal static GraphServiceClient GraphClient
        {
            get
            {
                if (AuthResult?.ExpiresOn != null)
                {

                }
                return _GraphClient;
            }
        }

        public static IServiceBusManager ServiceBusManager
        {
            get
            {
                if (_ServiceBusManager == null)
                {

                    string serverUrl = "";

                    serverUrl = SoftwareLock.Locker.ServerURL + "ServiceBusManager.svc";

                    //serverUrl = SettingPage.ServiceUrl;
                    //LayoutOptions.Start


                    _ServiceBusManager = new ServiceBusManagerClient(
                                new BasicHttpBinding(),
                                new EndpointAddress(serverUrl));

                    ////CustomBinding customBinding = new CustomBinding();
                    ////customBinding.SendTimeout = TimeSpan.FromSeconds(120);
                    ////customBinding.ReceiveTimeout = TimeSpan.FromSeconds(120);
                    ////customBinding.Elements.Add(new BinaryMessageEncodingBindingElement());
                    //BasicHttpBinding binding = new BasicHttpBinding();
                    //binding.MaxReceivedMessageSize = 13107200;
                    ////EndpointAddress endpointAddress = new EndpointAddress(string.Format("http://{0}/MeridianDevicesServer/", PDARestaurantServer.PCIP) + "MeridianMessageServer.svc");
                    //EndpointAddress endpointAddress = new EndpointAddress("http://10.0.0.10/MeridianDevicesServer/MeridianMessageServer.svc");
                    //_MeridianMessageServer = new MeridianMessageServerClient(binding, endpointAddress);
                }
                return _ServiceBusManager;
            }

        }

        //public SoftphoneSTUNClient _stunClient { get; private set; }
        public PjSipPhone SIPPhone { get; private set; }
        public SoftPhone CloseWindowOnHungUp { get; private set; }
        public static Process SoftPhoneProcess { get; private set; }
        public static TcpClient SoftPhoneTcpClient { get; set; }


        public static NetworkStream SoftPhoneStream { get; private set; }
        public bool ReadyToUse { get; internal set; }
        public User CurrentUser { get; private set; }
        public IAccount OfficeAccount { get; private set; }
        public Microsoft.Graph.Models.WorkingHours WorkingHours { get; private set; }

        private bool StartApplication(StartupEventArgs e)
        {
            //MessageBox.Show("1");

            bool startMinimized = false;
            //for (int i = 0; i != e.Args.Length; ++i)
            //{
            //    //MessageBox.Show("args = " + e.Args[i]);
            //    if (e.Args[i] == "FirstTime")
            //    {
            //        CheckRegistry("FirstTime");
            //        //if (InstallSql() != 1)
            //        //    MessageBox.Show(CallerIDClient.Properties.Resource.ErrorInstallingSQLText, CallerIDClient.Properties.Resource.ErrorText, MessageBoxButton.OK, MessageBoxImage.Error);
            //        return false;

            //    }
            //    if (e.Args[i] == "remove")
            //    {
            //        CheckRegistry("remove");
            //        return false;
            //    }
            //}


            CheckRegistry();


            return true;
        }



        //private string GetLocalSubnet()
        //{
        //    string localIP = "";
        //    foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
        //    {
        //        if (ni.OperationalStatus == OperationalStatus.Up)
        //        {
        //            foreach (var ua in ni.GetIPProperties().UnicastAddresses)
        //            {
        //                if (ua.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        //                {
        //                    localIP = ua.Address.ToString();
        //                    break;
        //                }
        //            }
        //        }
        //    }
        //    if (string.IsNullOrEmpty(localIP)) throw new Exception("Cannot detect local IP.");
        //    var parts = localIP.Split('.');
        //    return $"{parts[0]}.{parts[1]}.{parts[2]}"; // e.g., 192.168.1
        //}



        //public int InstallSql()
        //{

        //    string instanceName = "callcrm";

        //    //if (IsSqlInstanceInstalled("callcrm"))
        //    //{
        //    //    Console.WriteLine("SQL Server instance 'callcrm' is already installed.");
        //    //    return 1;
        //    //}



        //    //string localSubnet = GetLocalSubnet(); // Detect subnet dynamically
        //    //var servers = ScanSubnet(localSubnet, 1, 254); // Scan full range


        //    //if (IsSqlServerReachable(servers, instanceName))
        //    //{
        //    //    Console.WriteLine($"SQL Server instance '{instanceName}' found on network. Skipping installation.");
        //    //    return 0;
        //    //}





        //    string bootstrapperUrl = "https://download.microsoft.com/download/5/1/4/5145fe04-4d30-4b85-b0d1-39533663a2f1/SQL2022-SSEI-Expr.exe";

        //    string localappdata = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware";
        //    MessageBox.Show("Local App Data Path: " + localappdata);

        //    string bootstrapperPath = Path.Combine(localappdata, "SQL2022-SSEI-Expr.exe");
        //    MessageBox.Show("Bootstrapper Path: " + bootstrapperPath);
        //    string mediaPath = Path.Combine(localappdata, "SQL2022Media");
        //    MessageBox.Show("Media Path: " + mediaPath);
        //    //mediaPath = @"c:\sql2022";
        //    //bootstrapperPath = Path.Combine(mediaPath, "SQL2022-SSEI-Expr.exe");
        //    MessageBox.Show("Bootstrapper Path (Media): " + bootstrapperPath);
        //    Directory.CreateDirectory(mediaPath);



        //    try
        //    {
        //        // Step 1: Download bootstrapper

        //        KeepLogFile("Downloading SQL Server Express bootstrapper...");
        //        using (WebClient client = new WebClient())
        //        {
        //            client.DownloadFile(bootstrapperUrl, bootstrapperPath);
        //        }
        //        MessageBox.Show("Bootstrapper downloaded: " + bootstrapperPath);


        //        // Step 2: Download CAB media silently
        //        KeepLogFile("Downloading full CAB media...");

        //        string downloadArgs = $"/ACTION=DownloadMedia /MEDIATYPE=CAB /MEDIAPATH=\"{mediaPath}\" ";
        //        ProcessStartInfo downloadInfo = new ProcessStartInfo
        //        {
        //            FileName = bootstrapperPath,
        //            Arguments = downloadArgs,
        //            Verb = "runas", // Elevation required
        //            UseShellExecute = true, // Required for Verb
        //            CreateNoWindow = true
        //        };

        //        using (Process downloadProcess = Process.Start(downloadInfo))
        //        {
        //            downloadProcess.WaitForExit();

        //            KeepLogFile("Media download finished with exit code: " + downloadProcess.ExitCode);
        //        }

        //        // Validate CAB download
        //        string setupExe = Path.Combine(mediaPath + @"\expressadv_enu", "setup.exe");
        //        if (!File.Exists(setupExe))
        //        {

        //            KeepLogFile("Download failed: setup.exe not found in media path.");
        //            return -1;
        //        }

        //        // Step 3: Run setup.exe silently
        //        string installArgs = $"/Q /ACTION=Install /FEATURES=SQL /INSTANCENAME={instanceName} " +
        //                             "/SECURITYMODE=SQL /SAPWD=arionsapwd " +
        //                             "/SQLSVCACCOUNT=\"NT AUTHORITY\\NETWORK SERVICE\" " +
        //                             "/SQLSYSADMINACCOUNTS=\"" + Environment.UserName + "\" " +
        //                             "/IACCEPTSQLSERVERLICENSETERMS";
        //        KeepLogFile("Starting silent installation...");

        //        ProcessStartInfo installInfo = new ProcessStartInfo
        //        {
        //            FileName = setupExe,
        //            Arguments = installArgs,
        //            Verb = "runas", // Elevation required
        //            UseShellExecute = true,
        //            CreateNoWindow = true
        //        };

        //        using (Process installProcess = Process.Start(installInfo))
        //        {
        //            installProcess.WaitForExit();

        //            KeepLogFile("Installation finished with exit code: " + installProcess.ExitCode);
        //        }
        //        AddFirewallRule("SQL Server", 1433);
        //    }
        //    catch (Exception ex)
        //    {

        //        KeepLogFile("Error: " + ex.Message);
        //    }
        //    finally
        //    {
        //        if (File.Exists(bootstrapperPath)) File.Delete(bootstrapperPath);
        //    }


        //    return 1;
        //}



        //private bool IsSqlInstanceInstalled(string instanceName)
        //{
        //    string keyPath = @"SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL";
        //    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(keyPath))
        //    {
        //        if (key != null)
        //        {
        //            foreach (string name in key.GetValueNames())
        //            {
        //                if (name.Equals(instanceName, StringComparison.OrdinalIgnoreCase))
        //                    return true;
        //            }
        //        }
        //    }
        //    return false;
        //}


        // Scan subnet for reachable hosts
        //private List<string> ScanSubnet(string baseIp, int start, int end)
        //{

        //    var servers = new ConcurrentBag<string>();
        //    Parallel.For(start, end + 1, i =>
        //    {
        //        string ip = $"{baseIp}.{i}";
        //        if (PingHost(ip)) servers.Add(ip);
        //    });
        //    return servers.ToList();

        //}

        //private bool PingHost(string ip)
        //{
        //    try
        //    {
        //        using (var ping = new Ping())
        //        {
        //            var reply = ping.Send(ip, 100);
        //            return reply.Status == IPStatus.Success;
        //        }
        //    }
        //    catch { return false; }
        //}

        // Check if SQL Server is reachable on any host
        //private bool IsSqlServerReachable(List<string> servers, string instance)
        //{
        //    foreach (var server in servers)
        //    {
        //        string connectionString = $"Server={server}\\{instance};Integrated Security=True;Connection Timeout=3;";
        //        try
        //        {
        //            using (SqlConnection conn = new SqlConnection(connectionString))
        //            {
        //                conn.Open();
        //                KeepLogFile($"SQL Server found at {server}\\{instance}");
        //                return true;
        //            }
        //        }
        //        catch
        //        {
        //            // Ignore and continue scanning
        //        }
        //    }
        //    return false;
        //}

        // Add firewall rule for SQL Server
        //private void AddFirewallRule(string ruleName, int port)
        //{

        //    KeepLogFile("Adding firewall rule for SQL Server...");
        //    string args = $"advfirewall firewall add rule name=\"{ruleName}\" dir=in action=allow protocol=TCP localport={port}";
        //    ProcessStartInfo psi = new ProcessStartInfo("netsh", args)
        //    {
        //        Verb = "runas",
        //        UseShellExecute = true,
        //        CreateNoWindow = true
        //    };
        //    Process.Start(psi).WaitForExit();

        //    KeepLogFile("Firewall rule added.");
        //}





        private bool CheckRegistry(string value = "")
        {
            //MessageBox.Show("Check Registry 1 - Value = " + value);

            RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);

            if (key == null)
                key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
            string regvalue = key.GetValue("CallerID", "").ToString();
            if (string.IsNullOrWhiteSpace(regvalue))
            {
                //MessageBox.Show("Check Registry 2 - Value = " + value);
                string assemblyFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

                //string fileName = Path.Combine(assemblyFolder, Assembly.GetExecutingAssembly().GetName().Name);
                if (value.ToLower() == "remove".ToLower())
                    return true;
                string fileName = Assembly.GetExecutingAssembly().Location;
                //MessageBox.Show($"Filename = {fileName}");
                try
                {
                    string valueToSet = $"cmd /c start \"\" \"{fileName}\"";
                    key.SetValue("CallerID", valueToSet);
                }
                catch (Exception error)
                {

                    MessageBox.Show($"Catch error = {error.Message}");
                }
                //MessageBox.Show("Check Registry 3");
            }

            return false;
        }



        public async Task<bool> IsOnline()
        {
            try
            {
                var client = new HttpClient();

                var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}Status");
                //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}Status");
                var response = await client.SendAsync(request);
                response.EnsureSuccessStatusCode();

                string content = await response.Content.ReadAsStringAsync();
                return true;
            }
            catch (Exception error)
            {

                return false;
            }



        }

        public async Task<SignedInUserData> SignInUser(string userName, string password)
        {
            try
            {


                var client = new HttpClient();
                var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}SignIn?username={userName}&password={password}");

                //MessageBox.Show($"CalleridServer = {SipClientSettings.Current.IPLocalServerForCalls}SignIn?username={userName}&password={password}");

                //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SignIn?username={userName}&password={password}");
                var response = await client.SendAsync(request);
                response.EnsureSuccessStatusCode();

                string content = await response.Content.ReadAsStringAsync();
                (Application.Current as App).SignedInUser = Newtonsoft.Json.JsonConvert.DeserializeObject<SignedInUserData>(content);
                if (SignedInUser.UserID == null)
                    SignedInUser = null;
                else
                {
                    int id = int.Parse(SignedInUser.UserID);
                    CurrentUser = database.Users.Where(x => x.Id == id).FirstOrDefault();



                }
                NotifyIconViewModel.Current.Refresh();
                SignedInUserChanged?.Invoke(SignedInUser);
                return SignedInUser;
            }
            catch (Exception error)
            {

                return null;
            }



        }

        internal async Task<bool> SignUpUser(string userName, string password)
        {
            var client = new HttpClient();
            //MessageBox.Show($"CalleridServer = {SipClientSettings.Current.CallerIDServer}");
            var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}SignUp?username={userName}&password={password}");
            //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SignUp?username={userName}&password={password}");
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            string content = await response.Content.ReadAsStringAsync();
            bool succeeded = Newtonsoft.Json.JsonConvert.DeserializeObject<bool>(content);

            if (succeeded)
            {
                await SignInUser(userName, password);
                return true;
            }
            else
                return false;


        }


        public async Task SignInUser()
        {

            if (OfficeAccount != null)
            {
                var client = new HttpClient();
                var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}SignIn?username={OfficeAccount.Username}&password={OfficeAccount.HomeAccountId.ObjectId}");

                //MessageBox.Show($"CalleridServer = {SipClientSettings.Current.IPLocalServerForCalls}SignIn?username={userName}&password={password}");

                //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SignIn?username={userName}&password={password}");
                var response = await client.SendAsync(request);
                response.EnsureSuccessStatusCode();

                string content = await response.Content.ReadAsStringAsync();
                (Application.Current as App).SignedInUser = Newtonsoft.Json.JsonConvert.DeserializeObject<SignedInUserData>(content);
                NotifyIconViewModel.Current.Refresh();
                if (SignedInUser.UserID == null)
                {
                    await SignUpUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);

                    await SignInUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);
                }
                else
                {
                    int id = int.Parse(SignedInUser.UserID);
                    CurrentUser = database.Users.Where(x => x.Id == id).FirstOrDefault();
                    OnUserAuthenticated();


                }
                return;

            }
            else
            {
                if (App.PublicClientApp != null && this.MainWindow != null)
                {
                    IntPtr handle = IntPtr.Zero;
                    try
                    {
                        handle = new WindowInteropHelper(this.MainWindow).Handle;
                    }
                    catch (Exception error)
                    {


                    }

                    if (handle != IntPtr.Zero && App.PublicClientApp != null)
                    {
                        //var result = await App.PublicClientApp.AcquireTokenInteractive(scopes)
                        //        .WithParentActivityOrWindow(handle) // WPF example
                        //        .ExecuteAsync();
                        var result = await GetTokenAsync(scopes, handle);
                        OfficeAccount = result.Account;
                    }

                    else
                    {
                        IntiatializePopUp intiatializePopUp = new IntiatializePopUp();
                        intiatializePopUp.ShowDialog();

                    }
                    if (OfficeAccount != null)
                    {

                        await SignInUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);
                        if (SignedInUser?.UserID == null)
                        {
                            await SignUpUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);
                            await SignInUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);
                        }
                        else
                        {
                            int id = int.Parse(SignedInUser.UserID);
                            CurrentUser = database.Users.Where(x => x.Id == id).FirstOrDefault();
                            OnUserAuthenticated();
                        }
                        return;
                    }


                    //var result = await app.AcquireTokenInteractive(scopes)
                    //      .WithPrompt(Prompt.SelectAccount)
                    //      .ExecuteAsync();

                }
            }
            SignInWindow signInWindow = new SignInWindow();
            //signInWindow.Owner = this.MainWindow;
            if (signInWindow.Owner != null)
                signInWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            else
                signInWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;

            signInWindow.ShowDialog();

            //var client = new HttpClient();
            //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SignIn?username={signInWindow.UserName}&password={signInWindow.Password}");
            //var response = await client.SendAsync(request);
            //response.EnsureSuccessStatusCode();

            //string content = await response.Content.ReadAsStringAsync();
            //(Application.Current as App).SignedInUser = Newtonsoft.Json.JsonConvert.DeserializeObject<SignedInUserData>(content);
            //if (SignedInUser.UserID == null)
            //    SignedInUser = null;
            //else
            //{


            //    //MicrosoftGraph.GraphHelper.InitializeGraphForUserAuth(SipClientSettings.Current, (info, cancel) =>
            //    //{
            //    //    // Display the device code message to
            //    //    // the user. This tells them
            //    //    // where to go to sign in and provides the
            //    //    // code to use.
            //    //    Console.WriteLine(info.Message);
            //    //    return Task.FromResult(0);
            //    //});

            //}


            NotifyIconViewModel.Current.Refresh();

            //SignedInUserChanged?.Invoke(SignedInUser);
            if (SignedInUser?.UserID != null)
            {
                OnUserAuthenticated(); // ✅ HERE
            }






            //List<CallerTask> callerTasks = await this.GetCallerTask(signInWindow.UserName, signInWindow.Password);



            //public async Task<List<CallerIDEntities.CallerTask>> GetCallerTask(string userName, string password)
            //{
            //    var client = new HttpClient();
            //    var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SignIn?username={userName}&password={password}");
            //    var response = await client.SendAsync(request);
            //    response.EnsureSuccessStatusCode();

            //    string content = await response.Content.ReadAsStringAsync();
            //    return Newtonsoft.Json.JsonConvert.DeserializeObject<List<CallerTask>>(content);
            //}

        }

        private void OnUserAuthenticated()
        {
            ReadyToUse = true;                         // ✅ internal server + auth ok
            NotifyIconViewModel.Current.UpdateIconGreen(true);  // ✅ update tray icon once
            //_initPopup?.Close();
        }


        public async Task SignOutUser()
        {


            if (this.SignedInUser == null)
                return;

            var client = new HttpClient();
            //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SignOut?userID={this.SignedInUser.UserID}");
            var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}SignOut?userID={this.SignedInUser.UserID}");
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            string content = await response.Content.ReadAsStringAsync();
            this.SignedInUser = null;
            NotifyIconViewModel.Current.Refresh();
            SignedInUserChanged?.Invoke(SignedInUser);

            if (OfficeAccount != null)
            {
                await App.PublicClientApp.RemoveAsync(OfficeAccount);
                OfficeAccount = null;
            }
        }
        public bool IsUserAuthenticated => SignedInUser != null;

        public async Task<bool> EnsureUserSignedIn()
        {
            if (!IsUserAuthenticated)
            {
                // Trigger login flow
                await SignInUser();

                MessageBox.Show("Please sign in to continue.", "Authentication Required",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                return false;
            }

            return true;
        }

        private static readonly SemaphoreSlim _interactiveAuthLock = new SemaphoreSlim(1, 1);
        private async Task<AuthenticationResult> GetTokenAsync(string[] scopes, IntPtr hwnd)
        {
            var account = OfficeAccount ??
                          (await App.PublicClientApp.GetAccountsAsync())
                          .FirstOrDefault();

            if (account != null)
            {
                try
                {
                    return await App.PublicClientApp
                        .AcquireTokenSilent(scopes, account)
                        .ExecuteAsync();
                }
                catch (MsalUiRequiredException)
                {
                }
            }

            await _interactiveAuthLock.WaitAsync();

            try
            {
                var account2 = OfficeAccount ??
                              (await App.PublicClientApp.GetAccountsAsync())
                              .FirstOrDefault();

                if (account2 != null)
                {
                    try
                    {
                        return await App.PublicClientApp
                            .AcquireTokenSilent(scopes, account2)
                            .ExecuteAsync();
                    }
                    catch (MsalUiRequiredException)
                    {
                    }
                }

                var result = await App.PublicClientApp
                    .AcquireTokenInteractive(scopes)
                    .WithParentActivityOrWindow(hwnd)
                    .WithPrompt(Prompt.SelectAccount)
                    .ExecuteAsync();

                OfficeAccount = result.Account;

                return result;
            }
            finally
            {
                _interactiveAuthLock.Release();
            }

            //await _interactiveAuthLock.WaitAsync();

            //try
            //{
            //    var result = await App.PublicClientApp
            //        .AcquireTokenInteractive(scopes)
            //        .WithParentActivityOrWindow(hwnd)
            //        .WithPrompt(Prompt.SelectAccount)
            //        .ExecuteAsync();

            //    OfficeAccount = result.Account;

            //    return result;
            //}
            //finally
            //{
            //    _interactiveAuthLock.Release();
            //}
        }
        //private async Task<AuthenticationResult> GetTokenAsync(string[] scopes, IntPtr hwnd)
        //{
        //    try
        //    {
        //        return await App.PublicClientApp
        //            .AcquireTokenSilent(scopes, OfficeAccount)
        //            .ExecuteAsync();
        //    }
        //    catch (MsalUiRequiredException)
        //    {
        //        await _interactiveAuthLock.WaitAsync();

        //        try
        //        {
        //            return await App.PublicClientApp
        //                .AcquireTokenInteractive(scopes)
        //                .WithParentActivityOrWindow(hwnd)
        //                .ExecuteAsync();
        //        }
        //        finally
        //        {
        //            _interactiveAuthLock.Release();
        //        }
        //    }
        //}

        public class Startup
        {
            public void Configuration(IAppBuilder appBuilder)
            {
                HttpConfiguration config = new HttpConfiguration();

                // Enable attribute routing
                config.MapHttpAttributeRoutes();

                // Default route
                config.Routes.MapHttpRoute(
                    name: "DefaultApi",
                    routeTemplate: "api/{controller}/{id}",
                    defaults: new { id = RouteParameter.Optional }
                );

                // Enable Swagger
                config.EnableSwagger(c =>
                {
                    c.SingleApiVersion("v2", "SelfHost API");
                    c.ResolveConflictingActions(apiDescriptions => apiDescriptions.First());
                })
                .EnableSwaggerUi();

                appBuilder.UseWebApi(config);
            }
        }
    }


    public class GraphAuthProvider : IAuthenticationProvider
    {
        private readonly string _accessToken;

        public GraphAuthProvider(string accessToken)
        {
            _accessToken = accessToken;
        }

        public async Task AuthenticateRequestAsync(HttpRequestMessage request)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        }

        public async Task AuthenticateRequestAsync(RequestInformation request, Dictionary<string, object> additionalAuthenticationContext = null, CancellationToken cancellationToken = default)
        {
            request.Headers["Authorization"] = new List<string> { $"Bearer {_accessToken}" };
            await Task.CompletedTask;
        }

    }
}


