
using CallCRM_Maui.Controllers;
using CallerIDEntities;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Broker;
using Microsoft.Identity.Client.Extensions.Msal;
using Microsoft.Identity.Client.NativeInterop;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Maui.ApplicationModel.Communication;
using Serilog;
using SipPhones;
using SoftwareLock;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using static CallCRM_Maui.DatabaseConfig;
using Application = Microsoft.Maui.Controls.Application;
using User = CallerIDEntities.User;

namespace CallCRM_Maui
{
    public partial class App : Microsoft.Maui.Controls.Application
    {

        public delegate void SoftPhoneMessageHandele(Dictionary<string, string> messageDictionary);
        public delegate void SignedInUserChangedHandle(SignedInUserData user);


        public App()
        {
            InitializeComponent();
            Task.Run(async () =>
            {
                try
                {
                    await StartupAsync();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                }
            });
        }
        public static event SoftPhoneMessageHandele SoftPhoneMessage;
        public Domain _kteoDomain;
        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }

        public static ICallerIDContext database = null;

        private static bool _loggingEnabled;
        public void KeepLogFile(string text, string title = "", bool AIInfo = false)
        {
            if (_loggingEnabled == false)
                return;

            Log.Information("{Text}", text);



        }
        private static IPublicClientApplication _clientApp;
        private static string Tenant = "organizations";
        private static string ClientId = "45a97e4b-12ee-4b04-9354-65075e272acb";
        private static string Instance = "https://login.microsoftonline.com/";
        private static readonly SemaphoreSlim _interactiveAuthLock = new SemaphoreSlim(1, 1);
        static GraphServiceClient _GraphClient;
        static AuthenticationResult AuthResult;
        public static CallerIDExtensions.ICallerIDPlugin CallerIDPlugin = null;

        public Microsoft.Graph.Models.WorkingHours WorkingHours { get; private set; }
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
        public IAccount OfficeAccount { get; private set; }
        string[] scopes = new string[] { "User.Read", "MailboxSettings.Read", "Calendars.ReadWrite" };
        public static IPublicClientApplication PublicClientApp
        {
            get
            {
                if (_clientApp == null)
                    CreateApplication();

                return _clientApp;
            }
        }
        //        public static void CreateApplication()
        //        {
        //            var builder = PublicClientApplicationBuilder.Create(ClientId).WithAuthority($"{Instance}{Tenant}").WithDefaultRedirectUri();
        //#if WINDOWS
        //            BrokerOptions brokerOptions = new BrokerOptions(BrokerOptions.OperatingSystems.Windows);
        //            Tenant = "organizations";

        //            ClientId = SipClientSettings.Current.ClientId;

        //            if (string.IsNullOrEmpty(ClientId))
        //                return;

        //            _clientApp = PublicClientApplicationBuilder.Create(ClientId)
        //                .WithAuthority($"{Instance}{Tenant}")
        //                .WithDefaultRedirectUri()
        //                .WithBroker(brokerOptions)
        //                .Build();
        //#endif
        //            _clientApp = builder.Build();

        //            MsalCacheHelper cacheHelper = CreateCacheHelperAsync().GetAwaiter().GetResult();

        //            // Let the cache helper handle MSAL's cache, otherwise the user will be prompted to sign-in every time.
        //            cacheHelper.RegisterCache(_clientApp.UserTokenCache);

        //        }
        public static void CreateApplication()
        {
            Tenant = "organizations";

            ClientId = SipClientSettings.Current.ClientId;

            if (string.IsNullOrEmpty(ClientId))
                return;



            BrokerOptions brokerOptions = new BrokerOptions(BrokerOptions.OperatingSystems.Windows);

            _clientApp = PublicClientApplicationBuilder.Create(ClientId)
                        .WithAuthority($"{Instance}{Tenant}")
                        .WithDefaultRedirectUri()
                        .WithBroker(brokerOptions)
                        .Build();




            MsalCacheHelper cacheHelper =
                CreateCacheHelperAsync().GetAwaiter().GetResult();

            cacheHelper.RegisterCache(_clientApp.UserTokenCache);
        }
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
        private async Task<AuthenticationResult> GetTokenAsync(string[] scopes)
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

                    .WithPrompt(Microsoft.Identity.Client.Prompt.SelectAccount)
                    .ExecuteAsync();

                OfficeAccount = result.Account;

                return result;
            }
            finally
            {
                _interactiveAuthLock.Release();
            }


        }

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


        public SignedInUserData SignedInUser { get; set; }

        public User CurrentUser { get; private set; }


        public event SignedInUserChangedHandle SignedInUserChanged;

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

        public bool ReadyToUse { get; internal set; }
        private void OnUserAuthenticated()
        {
            ReadyToUse = true;                         // ✅ internal server + auth ok
            //NotifyIconViewModel.Current.UpdateIconGreen(true);  // ✅ update tray icon once
            //_initPopup?.Close();
        }
        //private async Task<AuthenticationResult> GetTokenAsync(string[] scopes, IntPtr hwnd)
        //{
        //    var account = OfficeAccount ??
        //                  (await App.PublicClientApp.GetAccountsAsync())
        //                  .FirstOrDefault();

        //    if (account != null)
        //    {
        //        try
        //        {
        //            return await App.PublicClientApp
        //                .AcquireTokenSilent(scopes, account)
        //                .ExecuteAsync();
        //        }
        //        catch (MsalUiRequiredException)
        //        {
        //        }
        //    }

        //    await _interactiveAuthLock.WaitAsync();

        //    try
        //    {
        //        var account2 = OfficeAccount ??
        //                      (await App.PublicClientApp.GetAccountsAsync())
        //                      .FirstOrDefault();

        //        if (account2 != null)
        //        {
        //            try
        //            {
        //                return await App.PublicClientApp
        //                    .AcquireTokenSilent(scopes, account2)
        //                    .ExecuteAsync();
        //            }
        //            catch (MsalUiRequiredException)
        //            {
        //            }
        //        }

        //        var result = await App.PublicClientApp
        //            .AcquireTokenInteractive(scopes)
        //            .WithParentActivityOrWindow(hwnd)
        //            .WithPrompt(Microsoft.Identity.Client.Prompt.SelectAccount)
        //            .ExecuteAsync();

        //        OfficeAccount = result.Account;

        //        return result;
        //    }
        //    finally
        //    {
        //        _interactiveAuthLock.Release();
        //    }

        //    //await _interactiveAuthLock.WaitAsync();

        //    //try
        //    //{
        //    //    var result = await App.PublicClientApp
        //    //        .AcquireTokenInteractive(scopes)
        //    //        .WithParentActivityOrWindow(hwnd)
        //    //        .WithPrompt(Prompt.SelectAccount)
        //    //        .ExecuteAsync();

        //    //    OfficeAccount = result.Account;

        //    //    return result;
        //    //}
        //    //finally
        //    //{
        //    //    _interactiveAuthLock.Release();
        //    //}
        //}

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
          //  NotifyIconViewModel.Current.Refresh();
            SignedInUserChanged?.Invoke(SignedInUser);

            if (OfficeAccount != null)
            {
                await App.PublicClientApp.RemoveAsync(OfficeAccount);
                OfficeAccount = null;
            }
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
                //NotifyIconViewModel.Current.Refresh();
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
                if (App.PublicClientApp != null)
                {
                    var result = await GetTokenAsync(scopes);

                    if (result != null)
                    {
                        OfficeAccount = result.Account;
                    }

                    if (OfficeAccount != null)
                    {
                        await SignInUser(
                            OfficeAccount.Username,
                            OfficeAccount.HomeAccountId.ObjectId);

                        if (SignedInUser?.UserID == null)
                        {
                            await SignUpUser(
                                OfficeAccount.Username,
                                OfficeAccount.HomeAccountId.ObjectId);

                            await SignInUser(
                                OfficeAccount.Username,
                                OfficeAccount.HomeAccountId.ObjectId);
                        }
                        else
                        {
                            int id = int.Parse(SignedInUser.UserID);

                            CurrentUser = database.Users
                                .FirstOrDefault(x => x.Id == id);

                            OnUserAuthenticated();
                        }

                        return;
                    }
                }
                //if (App.PublicClientApp != null && this.MainWindow != null)
                //{
                //    IntPtr handle = IntPtr.Zero;
                //    try
                //    {
                //        handle = new WindowInteropHelper(this.MainWindow).Handle;
                //    }
                //    catch (Exception error)
                //    {


                //    }

                //    if (handle != IntPtr.Zero && App.PublicClientApp != null)
                //    {
                //        //var result = await App.PublicClientApp.AcquireTokenInteractive(scopes)
                //        //        .WithParentActivityOrWindow(handle) // WPF example
                //        //        .ExecuteAsync();
                //        var result = await GetTokenAsync(scopes, handle);
                //        OfficeAccount = result.Account;
                //    }

                //    else
                //    {
                //        IntiatializePopUp intiatializePopUp = new IntiatializePopUp();
                //        intiatializePopUp.ShowDialog();

                //    }
                //    if (OfficeAccount != null)
                //    {

                //        await SignInUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);
                //        if (SignedInUser?.UserID == null)
                //        {
                //            await SignUpUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);
                //            await SignInUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);
                //        }
                //        else
                //        {
                //            int id = int.Parse(SignedInUser.UserID);
                //            CurrentUser = database.Users.Where(x => x.Id == id).FirstOrDefault();
                //            OnUserAuthenticated();
                //        }
                //        return;
                //    }


                //    //var result = await app.AcquireTokenInteractive(scopes)
                //    //      .WithPrompt(Prompt.SelectAccount)
                //    //      .ExecuteAsync();

                //}
            }
            //SignInWindow signInWindow = new SignInWindow();
            //signInWindow.ShowDialog();

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Application.Current.MainPage.Navigation
                    .PushModalAsync(new SignInWindow());
            });

            //signInWindow.Owner = this.MainWindow;
            //if (signInWindow.Owner != null)
            //    signInWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            //else
            //    signInWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;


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


            //NotifyIconViewModel.Current.Refresh();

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
                //NotifyIconViewModel.Current.Refresh();
                SignedInUserChanged?.Invoke(SignedInUser);
                return SignedInUser;
            }
            catch (Exception error)
            {

                return null;
            }



        }



        private async Task StartupAsync()
        {
            await InitializeDatabase();

            StartSipPhone();

            await SignInUser();

            await GetCalendar();

            LoadPlugins();

            //InitializeServiceBus();
        }


        private void LoadPlugins()
        {
            try
            {
                string pluginPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Plugins");
                if (Directory.Exists(pluginPath))
                {
                    var pluginFiles = Directory.GetFiles(pluginPath, "*.dll");
                    foreach (var pluginFile in pluginFiles)
                    {
                        var assembly = System.Reflection.Assembly.LoadFrom(pluginFile);
                        var pluginTypes = assembly.GetTypes().Where(t => typeof(CallerIDExtensions.ICallerIDPlugin).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);
                        foreach (var pluginType in pluginTypes)
                        {
                            CallerIDPlugin = (CallerIDExtensions.ICallerIDPlugin)Activator.CreateInstance(pluginType);
                            break;
                        }
                    }
                }
            }
            catch (Exception error)
            {
                Log.Error(error, "Error loading plugins");
            }
        }
        internal static string ServicBusID;
        //static IServiceBusManager _ServiceBusManager;



        //private void InitializeServiceBus()
        //        {
        //            ServicBusID = ServiceBusManager.GetAssignedServiceBusID(Locker.CurrentAppLocker.GetLockCode(), Locker.GetDeviceID(), Locker.CurrentAppLocker.AppID);
        //#if _DEBUG
        //            ServicBusID = "b2d47631-1341-4fd0-9d65-bed0d5b04040";
        //            //ServicBusID = "dc25c035-9138-4790-890a-dd24aece53c8";//Καλυτερος
        //            //ServicBusID = "a0895fda-b39b-4357-9234-0a9a4a8e9f0b"; // Colosseo
        //#endif

        //        }

        private readonly ConcurrentQueue<QueuedCall> _waitingCalls = new ConcurrentQueue<QueuedCall>();

        public void OpenNextQueuedCall()
        {
            if (_waitingCalls.TryDequeue(out var queued))
            {
                Dispatcher.Dispatch(async () =>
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

                    //win.Show();
                    await Application.Current.MainPage.Navigation.PushAsync(win);


                    KeepLogFile($"[QUEUE] Opened queued call {queued.Call.CallID}");
                });
            }
        }

        public PjSipPhone SIPPhone { get; private set; }
        public SoftPhone CurrentSoftPhone { get; set; }
        public SoftPhone CloseWindowOnHungUp { get; private set; }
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

        //public async void OnIncommingCall(string phone, string callID, ICall call)
        //{


        //    KeepLogFile($"[TRACE] OnIncommingCall ENTER callID={callID} ActiveCalls={ActiveCalls.Count}");

        //    //MessageBox.Show(App.InitDatabaseTask == null ? "InitDatabaseTask NULL" : $"InitDatabaseTask Status={App.InitDatabaseTask.Status}");

        //    ////await App.InitDatabaseTask;
        //    //if (App.InitDatabaseTask != null)
        //    //    await App.InitDatabaseTask;

        //    bool tmp = database != null;

        //    KeepLogFile($"{DateTime.Now} - Incoming call  = {phone} CallID = {callID}{Environment.NewLine}");
        //    await MainThread.InvokeOnMainThreadAsync(async () =>
        //    {
        //        IncomingCallEntry incomingCall = new IncomingCallEntry() { CallerId = phone, CallingTimestab = DateTime.Now.ToString(), Call = call, CallID = callID, CallEntity = callEntity };

        //        if ((App.Current as App).CurrentSoftPhone != null)
        //        {
        //            _waitingCalls.Enqueue(new QueuedCall
        //            {
        //                Call = call,
        //                IncomingCall = incomingCall,
        //                Phone = phone
        //            });

        //            KeepLogFile($"[QUEUE] Queued call {call.CallID}");
        //            return;
        //        }
        //        CallerIDEntities.CallerTask callingTask = null;
        //        var contact = CallingTasksWindow.GetCallingTaskContact(callingTask);

        //        var softPhone = callingTask != null
        //            ? new SoftPhone(callingTask, contact, call)
        //            {
        //                Caller = phone,
        //                IncommingCall = incomingCall,
        //                SipCall = call
        //            }
        //            : new SoftPhone()
        //            {
        //                Caller = phone,
        //                IncommingCall = incomingCall,
        //                SipCall = call
        //            };

        //        (App.Current as App).CurrentSoftPhone = softPhone;

        //        ActiveCalls[call.CallID.ToString()] = softPhone;

        //        await Application.Current.MainPage.Navigation
        //            .PushModalAsync(softPhone);

        //        KeepLogFile($"[TRACE] SHOWING POPUP callId={call.CallID}");
        //    });

        //    //            _ = Dispatcher.BeginInvoke(new System.Action(async () =>
        //    //            {
        //    //                var callEntity = database.CallSet.Where(x => x.CallUID == callID).FirstOrDefault();

        //    //                if (callEntity == null)
        //    //                {
        //    //                    //callEntity = new Call() { CallingNumber = phone, CallUID = callID, CallDate = DateTime.Now };
        //    //                    callEntity = new CallerIDEntities.Call() { CallingNumber = phone, CallUID = Guid.NewGuid().ToString("N"), PjSipCallId = call.CallID, CallDate = DateTime.Now };
        //    //                    if (SipClientSettings.Current.SaveAllCalls == true)
        //    //                    {

        //    //                        var CurrentCaller = (from PhoneNumber in App.database.PhoneNumberSet
        //    //                                             where PhoneNumber.Number == phone
        //    //                                             select PhoneNumber.CallingPerson).FirstOrDefault();

        //    //                        callEntity.CallingPerson = CurrentCaller;
        //    //                        database.CallSet.Add(callEntity);
        //    //                        database.SaveChanges();
        //    //                    }

        //    //                }

        //    //                IncomingCallEntry incomingCall = new IncomingCallEntry() { CallerId = phone, CallingTimestab = DateTime.Now.ToString(), Call = call, CallID = callID, CallEntity = callEntity };



        //    //                incomingCall.GetCallerData(Dispatcher);

        //    //                //notifyIcon.ShowBalloonTip("CallCRM","Yeia soy",BalloonIcon.Info);


        //    //                CallsHistory.Insert(0, incomingCall);
        //    //                if (CallsHistory.IncommingCalls.Count > 100)
        //    //                    CallsHistory.IncommingCalls.Remove(CallsHistory.IncommingCalls.Last());

        //    //                if (SipClientSettings.Current.KeepPopupOpen == true)
        //    //                {

        //    //#if DEBUG
        //    //                    phone = "2104122858";
        //    //                    phone = "6944202027";
        //    //                    phone = "2104121504";
        //    //                    phone = "6973773142";
        //    //                    phone = "6932204045";
        //    //                    //phone = "6942807183";
        //    //#endif

        //    //                    try
        //    //                    {
        //    //                        CallerIDEntities.CallerTask callingTask = null;

        //    //                        try
        //    //                        {
        //    //                            callingTask = await GetTaakForIncommingCall(phone);
        //    //                        }
        //    //                        catch (Exception error)
        //    //                        {
        //    //                            try
        //    //                            {
        //    //                                (App.Current as App).KeepLogFile($"{DateTime.Now} - Exception in Incoming call  = {error.Message} - InnerException = {error.InnerException}{Environment.NewLine}");
        //    //                            }
        //    //                            catch (Exception dsdsfsd)
        //    //                            {
        //    //                                (App.Current as App).KeepLogFile($"{DateTime.Now} - incomi = {dsdsfsd.Message}  {Environment.NewLine}");
        //    //                            }
        //    //                        }
        //    //                        if (callingTask != null)
        //    //                        {
        //    //                            var contact = CallingTasksWindow.GetCallingTaskContact(callingTask);
        //    //                            //MessageBox.Show($"the calling number is {phone} and callingtask phone is {callingTask.Phone} - {callingTask.MobilePhone} - {callingTask.ExtraPhone}");
        //    //                            //var contact = (from PhoneNumber in App.database.PhoneNumberSet
        //    //                            //               where PhoneNumber.Number == callingTask.Phone || PhoneNumber.Number == callingTask.MobilePhone || PhoneNumber.Number == callingTask.ExtraPhone
        //    //                            //               select PhoneNumber).ToList().Where(x => !string.IsNullOrWhiteSpace(x.Number)).FirstOrDefault()?.CallingPerson;
        //    //                            //if (contact != null)
        //    //                            //    MessageBox.Show($"Contact found for incoming call {phone} ");
        //    //                            //else
        //    //                            //    MessageBox.Show($"No contact found for incoming call {phone} ");


        //    //                            KeepLogFile($"[TRACE] Lookup ActiveCalls for {call.CallID}");
        //    //                            if (ActiveCalls.TryGetValue(call.CallID.ToString(), out var softPhone))
        //    //                            {
        //    //                                KeepLogFile($"[TRACE] EXISTING SoftPhone found for {call.CallID}");
        //    //                                CloseWindowOnHungUp = softPhone;
        //    //                            }
        //    //                            else
        //    //                            {
        //    //                                //if ((App.Current as App).CurrentSoftPhone != null)
        //    //                                //{
        //    //                                //    (App.Current as App).CurrentSoftPhone.Activate();
        //    //                                //    KeepLogFile($"[TRACE] SoftPhone already open. Ignoring popup for call {callID}");
        //    //                                //    return;
        //    //                                //}
        //    //                                if ((App.Current as App).CurrentSoftPhone != null)
        //    //                                {
        //    //                                    _waitingCalls.Enqueue(new QueuedCall
        //    //                                    {
        //    //                                        Call = call,
        //    //                                        IncomingCall = incomingCall,
        //    //                                        Phone = phone
        //    //                                    });

        //    //                                    KeepLogFile($"[QUEUE] Queued call {call.CallID}");

        //    //                                    (App.Current as App).CurrentSoftPhone.Activate();
        //    //                                    return;
        //    //                                }

        //    //                                KeepLogFile($"[TRACE] Creating NEW SoftPhone for {call.CallID}");
        //    //                                CloseWindowOnHungUp = new CallCRM_Maui.SoftPhone(callingTask, contact, call) { Caller = phone, IncommingCall = incomingCall, SipCall = call };
        //    //                                (App.Current as App).CurrentSoftPhone = CloseWindowOnHungUp;
        //    //                                ActiveCalls[call.CallID.ToString()] = CloseWindowOnHungUp;
        //    //                            }


        //    //                        }
        //    //                        else
        //    //                        {
        //    //                            if (ActiveCalls.TryGetValue(call.CallID.ToString(), out var softPhone))
        //    //                                CloseWindowOnHungUp = softPhone;
        //    //                            else
        //    //                            {
        //    //                                //if ((App.Current as App).CurrentSoftPhone != null)
        //    //                                //{
        //    //                                //    (App.Current as App).CurrentSoftPhone.Activate();
        //    //                                //    KeepLogFile($"[TRACE] SoftPhone already open. Ignoring popup for call {callID}");
        //    //                                //    return;
        //    //                                //}
        //    //                                if ((App.Current as App).CurrentSoftPhone != null)
        //    //                                {
        //    //                                    _waitingCalls.Enqueue(new QueuedCall
        //    //                                    {
        //    //                                        Call = call,
        //    //                                        IncomingCall = incomingCall,
        //    //                                        Phone = phone
        //    //                                    });

        //    //                                    KeepLogFile($"[QUEUE] Queued call {call.CallID}");

        //    //                                    (App.Current as App).CurrentSoftPhone.Activate();
        //    //                                    return;
        //    //                                }

        //    //                                CloseWindowOnHungUp = new CallCRM_Maui.SoftPhone() { Caller = phone, IncommingCall = incomingCall, SipCall = call };
        //    //                                (App.Current as App).CurrentSoftPhone = CloseWindowOnHungUp;
        //    //                                call.CallAudioMediaStream = CloseWindowOnHungUp;

        //    //                                //try
        //    //                                //{
        //    //                                //    call.Answer();
        //    //                                //    SIPPhone_AnswerCall(call);
        //    //                                //}
        //    //                                //catch (Exception ex)
        //    //                                //{
        //    //                                //    Console.WriteLine($"Answer error: {ex}");
        //    //                                //}

        //    //                                ActiveCalls[call.CallID.ToString()] = CloseWindowOnHungUp;
        //    //                            }
        //    //                        }


        //    //                        //MessageBox.Show("SHOWING WINDOW");

        //    //                        Application.Current.MainWindow = CloseWindowOnHungUp;
        //    //                        KeepLogFile($"[TRACE] Window IsVisible={CloseWindowOnHungUp.IsVisible}");

        //    //                        if (!CloseWindowOnHungUp.IsVisible)
        //    //                        {
        //    //                            KeepLogFile($"[TRACE] SHOWING POPUP callId={call.CallID}");
        //    //                            Application.Current.MainWindow.Show();
        //    //                        }
        //    //                        else
        //    //                        {
        //    //                            KeepLogFile($"[TRACE] POPUP ALREADY VISIBLE callId={call.CallID}");
        //    //                        }
        //    //                    }
        //    //                    catch (Exception error)
        //    //                    {
        //    //                        KeepLogFile(error.Message);

        //    //                    }
        //    //                }

        //    //            }));
        //}

        public async void OnIncommingCall(string phone, string callID, ICall call)
        {


            KeepLogFile($"[TRACE] OnIncommingCall ENTER callID={callID} ActiveCalls={ActiveCalls.Count}");

            //MessageBox.Show(App.InitDatabaseTask == null ? "InitDatabaseTask NULL" : $"InitDatabaseTask Status={App.InitDatabaseTask.Status}");

            ////await App.InitDatabaseTask;
            //if (App.InitDatabaseTask != null)
            //    await App.InitDatabaseTask;

            bool tmp = database != null;

            KeepLogFile($"{DateTime.Now} - Incoming call  = {phone} CallID = {callID}{Environment.NewLine}");




            _ = Dispatcher.Dispatch(new System.Action(async () =>
            {
                var callEntity = database.CallSet.Where(x => x.CallUID == callID).FirstOrDefault();

                if (callEntity == null)
                {
                    //callEntity = new Call() { CallingNumber = phone, CallUID = callID, CallDate = DateTime.Now };
                    callEntity = new CallerIDEntities.Call() { CallingNumber = phone, CallUID = Guid.NewGuid().ToString("N"), PjSipCallId = call.CallID, CallDate = DateTime.Now };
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

                                    //(App.Current as App).CurrentSoftPhone.Activate();
                                    return;
                                }

                                KeepLogFile($"[TRACE] Creating NEW SoftPhone for {call.CallID}");
                                CloseWindowOnHungUp = new CallCRM_Maui.SoftPhone(callingTask, contact, call) { Caller = phone, IncommingCall = incomingCall, SipCall = call };
                                //(App.Current as App).CurrentSoftPhone = CloseWindowOnHungUp;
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

                                    //(App.Current as App).CurrentSoftPhone.Activate();
                                    return;
                                }

                                CloseWindowOnHungUp = new CallCRM_Maui.SoftPhone() { Caller = phone, IncommingCall = incomingCall, SipCall = call };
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
                        if ((App.Current as App).CurrentSoftPhone == null)
                        {
                            (App.Current as App).CurrentSoftPhone = CloseWindowOnHungUp;

                            await Application.Current.MainPage.Navigation.PushModalAsync(CloseWindowOnHungUp);
                        }
                        //Application.Current.MainWindow = CloseWindowOnHungUp;
                        //KeepLogFile($"[TRACE] Window IsVisible={CloseWindowOnHungUp.IsVisible}");

                        //if (!CloseWindowOnHungUp.IsVisible)
                        //{
                        //    KeepLogFile($"[TRACE] SHOWING POPUP callId={call.CallID}");
                        //    Application.Current.MainWindow.Show();
                        //}
                        //else
                        //{
                        //    KeepLogFile($"[TRACE] POPUP ALREADY VISIBLE callId={call.CallID}");
                        //}
                    }
                    catch (Exception error)
                    {
                        KeepLogFile($"[TRACE] Exception on OnIncomingCall callId={call.CallID}: {error.Message}");
                    }
                }

            }));
        }

        public static CallsHistory CallsHistory { get; } = new CallsHistory();


        public ICall _activeCall;
        Dictionary<string, CallCRM_Maui.SoftPhone> ActiveCalls = new Dictionary<string, CallCRM_Maui.SoftPhone>();
        private void SIPPhone_IncomingCall(ICall call)
        {
            KeepLogFile($"[TRACE] SIPPhone_IncomingCall ENTER callId={call.CallID}");

            Dispatcher.Dispatch(new Action(() =>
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
                    KeepLogFile($"[TRACE] Exception on SIPPhone_IncomingCallcallId={call.CallID}: {ex.Message}");
                }
            }));
        }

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

        private void StartSipPhone()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(
                        SipClientSettings.Current.SipServer))
                    return;

                if (string.IsNullOrWhiteSpace(
                        SipClientSettings.Current.SipUsername))
                    return;

                SIPPhone = PjSipPhone.Instance;

                SIPPhone.IncomingCall += SIPPhone_IncomingCall;
                SIPPhone.CallEnded += SIPPhone_EndOfCall;

                if (SipClientSettings.Current.CreateLogs)
                {
                    string dir = Path.Combine(FileSystem.AppDataDirectory, "logs");

                    Directory.CreateDirectory(dir);

                    PjWrapperApi.pj_enable_file_logging(Path.Combine(dir, $"pjsip_{DateTime.Now:yyyyMMdd_HHmmss}.txt"));
                }

                string inDevice = null;
                string outDevice = null;

#if WINDOWS
        inDevice =
            SipClientSettings.Current.AudioInDevice?.name;

        outDevice =
            SipClientSettings.Current.AudioOutDevice?.name;
#endif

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

                Log.Information($"SIP Online={SIPPhone.Online}");
            }
            catch (Exception error)
            {
                Log.Error(error, "Error starting SIP phone");
            }
        }

        private void SetGraphClient(GraphServiceClient graphServiceClient, AuthenticationResult authResult)
        {
            _GraphClient = graphServiceClient;
            AuthResult = authResult;

        }

        // No Tapi at all in this project
        //public bool Tapi_IncomingCall(string callerNumber)
        //{
        //    //PDARestaurantServer.BeginProcessMessage(string.Format("<PDAProperties><Message><PDAName PDAName=\"pdaUSER\"/><MessageCode MessageCode=\"70\"/><ClientTelephone ClientTelephone=\"{0}\"/><TableNumber TableNumber=\"\"/><TransferTableNumber TransferTableNumber=\"0\"/><CloseTable PrintBill=\"0\"/><BillPerItem BillPerItem=\"0\"/></Message></PDAProperties>", clientTelephone), new AsyncCallback(ProcessMessageCallBack), mAsyncState);
        //    //if (!string.IsNullOrWhiteSpace(Tapi2CallerID.DigitToOmmit))
        //    //{
        //    //    int len = Tapi2CallerID.DigitToOmmit.Length;
        //    //    if (phone.Substring(0, len) == Tapi2CallerID.DigitToOmmit)
        //    //    {
        //    //        phone = phone.Substring(len);
        //    //    }
        //    //}

        //    //MessageBox.Show("Incoming Call from " + callerNumber);


        //    string phone = callerNumber;

        //    string callID = Guid.NewGuid().ToString("N");

        //    _ = Dispatcher.BeginInvoke(new System.Action(() =>
        //    {
        //        var callEntity = database.CallSet.Where(x => x.CallUID == callID).FirstOrDefault();
        //        if (callEntity == null)
        //        {
        //            callEntity = new Call() { CallingNumber = phone, CallUID = callID, CallDate = DateTime.Now };
        //            if (SipClientSettings.Current.SaveAllCalls == true)
        //            {

        //                var CurrentCaller = (from PhoneNumber in App.database.PhoneNumberSet
        //                                     where PhoneNumber.Number == phone
        //                                     select PhoneNumber.CallingPerson).FirstOrDefault();

        //                callEntity.CallingPerson = CurrentCaller;
        //                database.CallSet.Add(callEntity);
        //                database.SaveChanges();
        //            }

        //        }

        //        IncomingCallEntry incomingCall = new IncomingCallEntry() { CallerId = phone, CallingTimestab = DateTime.Now.ToString(), Call = null, CallID = callID, CallEntity = callEntity };



        //        incomingCall.GetCallerData(Dispatcher);

        //        //notifyIcon.ShowBalloonTip("CallCRM","Yeia soy",BalloonIcon.Info);


        //        CallsHistory.Insert(0, incomingCall);
        //        if (CallsHistory.IncommingCalls.Count > 100)
        //            CallsHistory.IncommingCalls.Remove(CallsHistory.IncommingCalls.Last());

        //        if (SipClientSettings.Current.KeepPopupOpen == true)
        //        {

        //            CloseWindowOnHungUp = new CallerIDClient.SoftPhone() { Caller = phone, IncommingCall = incomingCall };
        //            Application.Current.MainWindow = CloseWindowOnHungUp;
        //            Application.Current.MainWindow.Show();
        //        }

        //    }));

        //    return true;
        //}

        public async Task<Microsoft.Graph.Models.Calendar?> GetCalendar()
        {


            AuthenticationResult authResult = null;
            //var app = App.PublicClientApp;

            // if the user signed-in before, remember the account info from the cache
            if (App.PublicClientApp == null)
                return null;

            var accounts = (await App.PublicClientApp.GetAccountsAsync()).ToList();

            OfficeAccount = accounts.FirstOrDefault();

            if (OfficeAccount == null)
            {
                //authResult = await App.PublicClientApp
                //    .AcquireTokenInteractive(scopes)
                //    .WithPrompt(Prompt.SelectAccount)
                //    .WithParentActivityOrWindow(
                //        new WindowInteropHelper(window).Handle)
                //    .ExecuteAsync();
                authResult = await GetTokenAsync(scopes);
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
                    authResult = await GetTokenAsync(scopes);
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
                    Log.Error(error, "Graph error");

                }
                //MessageBox.Show("Step 12");


                var calendars = (await GraphClient.Me.Calendars.GetAsync())?.Value;

                //MessageBox.Show("Step 13");
                //KeepLogFile($"UI Thread? {Application.Current.Dispatcher.CheckAccess()}");

                Microsoft.Maui.Controls.Application.Current.Dispatcher.Dispatch(() =>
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

                //await Microsoft.Maui.Controls.Application.Current.Dispatcher.InvokeAsync(() =>
                //{
                //    KeepLogFile($"Thread={Thread.CurrentThread.ManagedThreadId}");

                //    SipClientSettings.Current.Calendars.Clear();

                //    if (calendars != null)
                //    {
                //        foreach (var calendar in calendars)
                //        {
                //            SipClientSettings.Current.Calendars.Add(calendar);
                //        }
                //    }
                //});
                return SipClientSettings.Current.Calendar;


            }
            //MessageBox.Show("Step 14");
            return null;
        }

    }

    public class QueuedCall
    {
        public ICall Call { get; set; }
        public IncomingCallEntry IncomingCall { get; set; }
        public string Phone { get; set; }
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