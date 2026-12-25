
using CallCRM_Maui.Controllers;
using CallCRM_Maui.Pages;
using CallerIDEntities;
using Microsoft.Data.SqlClient;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Broker;
using Microsoft.Identity.Client.Extensions.Msal;
using Microsoft.Identity.Client.NativeInterop;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Maui.ApplicationModel.Communication;
using Microsoft.Maui.Controls;
using Microsoft.Owin.Hosting;
using Microsoft.Win32;
using Owin;
using Serilog;
using SipPhones;
using SoftwareLockNet;
using System.Collections.Concurrent;
using System.Configuration;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Http;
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
#if WINDOWS
            NativeDllLoader.Initialize();
#endif
            Task.Run(async () =>
            {
                try
                {
                    await StartupAsync();
                }
                catch (Exception ex)
                {
                    KeepLogFile($"Error during app startup: {ex}");
                }
                finally
                {
                    //_startupCompletion.TrySetResult(SIPPhone != null);
                    _startupCompletion.TrySetResult(SIPPhone?.Online == true);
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
        public static void KeepLogFile(string text, string title = "", bool AIInfo = false)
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


        private static async Task<AuthenticationResult?> GetTokenAsync(string[] scopes)
        {
            await _interactiveAuthLock.WaitAsync();

            try
            {
                var accounts = await App.PublicClientApp.GetAccountsAsync();
                var account = accounts.FirstOrDefault();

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
                        // Interactive authentication required.
                    }
                }

                var builder = App.PublicClientApp
                    .AcquireTokenInteractive(scopes)
                    .WithPrompt(Microsoft.Identity.Client.Prompt.SelectAccount);

              
#if WINDOWS
                IntPtr hwnd = await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    var mauiWindow = Application.Current?
                        .Windows.FirstOrDefault();

                    if (mauiWindow?.Handler?.PlatformView
                        is not Microsoft.UI.Xaml.Window nativeWindow)
                    {
                        throw new InvalidOperationException(
                            "Windows window is not ready.");
                    }

                    return WinRT.Interop.WindowNative
                        .GetWindowHandle(nativeWindow);
                });

                if (hwnd == IntPtr.Zero)
                    throw new InvalidOperationException(
                        "Invalid Windows window handle.");

                builder = builder.WithParentActivityOrWindow(hwnd);

#elif ANDROID
                var activity = await MainThread.InvokeOnMainThreadAsync(
                    () => Microsoft.Maui.ApplicationModel.Platform.CurrentActivity);

                if (activity == null)
                    throw new InvalidOperationException(
                        "Android Activity is not available.");

                builder = builder.WithParentActivityOrWindow(activity);
#endif

                return await builder.ExecuteAsync();
            }
            catch (Exception ex)
            {
                KeepLogFile($"Authentication error: {ex}");

                throw;
            }
            finally
            {
                _interactiveAuthLock.Release();
            }
        }

        //private async Task<AuthenticationResult> GetTokenAsync(string[] scopes)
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

        //            .WithPrompt(Microsoft.Identity.Client.Prompt.SelectAccount)
        //            .ExecuteAsync();

        //        OfficeAccount = result.Account;

        //        return result;
        //    }
        //    finally
        //    {
        //        _interactiveAuthLock.Release();
        //    }




        //}

        private async Task InitializeDatabase()
        {
            if (SipClientSettings.Current.DataServer == null)
                SipClientSettings.Current.DataServer = "cloud";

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

        private async Task<bool> EnsureMicrosoftSignInAsync()
        {
            while (true)
            {
                string errorMessage = null;

                try
                {
                    // Force a fresh sign-in attempt when no
                    // application user is authenticated.
                    if (SignedInUser?.UserID == null)
                    {
                        OfficeAccount = null;
                        CurrentUser = null;
                        ReadyToUse = false;
                    }

                    await SignInUser();

                    if (SignedInUser?.UserID != null && CurrentUser != null)
                    {
                        KeepLogFile(
                            $"[AUTH] Sign-in successful: {SignedInUser.UserName}");

                        return true;
                    }

                    errorMessage =
                        "Microsoft sign-in or CallCRM registration " +
                        "was not completed.";
                }
                catch (Exception ex)
                {
                    KeepLogFile($"[AUTH] Sign-in failed: {ex}");

                    errorMessage = ex.Message;
                }

                // Clear incomplete authentication state.
                SignedInUser = null;
                CurrentUser = null;
                OfficeAccount = null;
                ReadyToUse = false;

                SignedInUserChanged?.Invoke(null);

                bool retry = await MainThread.InvokeOnMainThreadAsync(
                    () => Shell.Current.DisplayAlert(
                        "CallCRM Sign In",
                        $"Unable to sign in.\n\n{errorMessage}\n\n" +
                        "Would you like to try again?",
                        "Retry Sign In",
                        "Exit"));

                if (!retry)
                {
                    KeepLogFile("[AUTH] User selected Exit.");
                    return false;
                }
            }
        }

        private async Task<User> CreateMicrosoftUserAsync()
        {
            if (OfficeAccount == null)
                throw new InvalidOperationException(
                    "Microsoft authentication is required.");

            string username = OfficeAccount.Username;

            if (string.IsNullOrWhiteSpace(username))
                throw new InvalidOperationException(
                    "Microsoft username is missing.");

            if (App.database == null)
                throw new InvalidOperationException(
                    "Application database is not initialized.");

            using (var db = App.database.NewDBContext())
            {
                // Prevent duplicate registrations.
                var existingUser = db.Users
                    .FirstOrDefault(x => x.UserName == username);

                if (existingUser != null)
                    return existingUser;

                var user = new User
                {
                    UserName = username,
                    Email = username,
                    Password = null,
                    PhoneNumber = null
                };

                db.Users.Add(user);
                db.SaveChanges();

                KeepLogFile($"[AUTH] Microsoft user created: {username}, ID={user.Id}");

                return user;
            }
        }

        public async Task SignInUser()
        {
            try
            {
                // 1. Authenticate with Microsoft.
                if (OfficeAccount == null)
                {
                    if (App.PublicClientApp == null)
                    {
                        KeepLogFile("[AUTH] Microsoft authentication is not configured.");
                        return;
                    }

                    var result = await GetTokenAsync(scopes);

                    if (result?.Account == null)
                    {
                        KeepLogFile("[AUTH] Microsoft authentication cancelled.");
                        return;
                    }

                    OfficeAccount = result.Account;
                }

                KeepLogFile($"[AUTH] Microsoft user authenticated: {OfficeAccount.Username}");

                // 2. Check database availability.
                if (App.database == null)
                    throw new InvalidOperationException("Application database is not initialized.");

                string username = OfficeAccount.Username;

                // 3. Find the user in the database.
                User user;

                using (var db = App.database.NewDBContext())
                {
                    user = db.Users
                        .FirstOrDefault(x => x.UserName == username);
                }

                // 4. User does not exist: offer registration.
                if (user == null)
                {
                    CurrentUser = null;
                    SignedInUser = null;

                    KeepLogFile($"[AUTH] User not found in database: {username}");

                    SignedInUserChanged?.Invoke(null);

                    bool createUser = await MainThread.InvokeOnMainThreadAsync(
                        () => Shell.Current.DisplayAlert(
                            "Create User",
                            $"The Microsoft account {username} is not registered in CallCRM.\n\nWould you like to create a new user?",
                            "Create User",
                            "Cancel"));

                    if (!createUser)
                        return;

                    // 5. Authenticate again for registration.
                    // GetTokenAsync may use the cached Microsoft account.

                    // Authenticate the Microsoft account for registration.
                    var result = await GetTokenAsync(scopes);

                    if (result?.Account == null)
                        return;

                    // The registration must use the same Microsoft account.
                    if (!string.Equals(
                            result.Account.HomeAccountId?.Identifier,
                            OfficeAccount?.HomeAccountId?.Identifier,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("The Microsoft account changed during registration. " + "Please restart sign-in.");
                    }

                    OfficeAccount = result.Account;

                    // Create the application user.
                    user = await CreateMicrosoftUserAsync();

                    //var result = await GetTokenAsync(scopes);

                    //if (result?.Account == null)
                    //    return;

                    //OfficeAccount = result.Account;

                    //// 6. Create the user in the database.
                    //user = await CreateMicrosoftUserAsync();
                }

                // 7. Initialize the authenticated application user.
                CurrentUser = user;

                SignedInUser = new SignedInUserData
                {
                    UserID = user.Id.ToString(),
                    UserName = user.UserName
                };

                // 8. Authentication completed.
                OnUserAuthenticated();

                SignedInUserChanged?.Invoke(SignedInUser);

                KeepLogFile($"[AUTH] Application user initialized: " + $"{SignedInUser.UserName}, ID={SignedInUser.UserID}");
            }
            catch (Exception ex)
            {
                KeepLogFile($"[AUTH ERROR] {ex}");
                throw;
            }
        }

        //public async Task SignInUser()
        //{
        //    try
        //    {
        //        // Microsoft authentication.
        //        if (OfficeAccount == null)
        //        {
        //            if (App.PublicClientApp == null)
        //            {
        //                KeepLogFile("[AUTH] Microsoft authentication is not configured.");
        //                return;
        //            }

        //            var result = await GetTokenAsync(scopes);

        //            if (result == null)
        //            {
        //                KeepLogFile("[AUTH] Microsoft authentication cancelled.");
        //                return;
        //            }

        //            OfficeAccount = result.Account;
        //        }

        //        if (OfficeAccount == null)
        //            return;

        //        KeepLogFile($"[AUTH] Microsoft user authenticated: {OfficeAccount.Username}");

        //        // Find the corresponding application user.
        //        if (App.database == null)
        //            throw new InvalidOperationException("Application database is not initialized.");

        //        string username = OfficeAccount.Username;

        //        using (var db = App.database.NewDBContext())
        //        {
        //            var user = db.Users.FirstOrDefault(x => x.UserName == username);
        //            if (user == null)
        //            {
        //                CurrentUser = null;
        //                SignedInUser = null;

        //                KeepLogFile($"[AUTH] User not found in database: {username}");

        //                SignedInUserChanged?.Invoke(null);

        //                bool createUser = await MainThread.InvokeOnMainThreadAsync(
        //                    () => Shell.Current.DisplayAlert(
        //                        "Create User",
        //                        $"The Microsoft account {username} is not registered in CallCRM.\n\nWould you like to create a new user?",
        //                        "Create User",
        //                        "Cancel"));

        //                if (!createUser)
        //                    return;

        //                // Registration will be implemented in Step 2.
        //                return;
        //            }
        //            //if (user == null)
        //            //{
        //            //    CurrentUser = null;
        //            //    SignedInUser = null;

        //            //    KeepLogFile($"[AUTH] User not found in database: {username}");

        //            //    SignedInUserChanged?.Invoke(null);
        //            //    return;
        //            //}

        //            CurrentUser = user;

        //            SignedInUser = new SignedInUserData
        //            {
        //                UserID = user.Id.ToString(),
        //                UserName = user.UserName
        //            };
        //        }

        //        // Application authentication completed.
        //        OnUserAuthenticated();

        //        // Notify all subscribed windows.
        //        SignedInUserChanged?.Invoke(SignedInUser);

        //        KeepLogFile($"[AUTH] Application user initialized: " + $"{SignedInUser.UserName}, ID={SignedInUser.UserID}");
        //    }
        //    catch (Exception ex)
        //    {
        //        KeepLogFile($"[AUTH ERROR] {ex}");
        //        throw;
        //    }
        //}

        //public async Task SignInUser()
        //{
        //    try
        //    {
        //        // Microsoft authentication only.
        //        if (OfficeAccount == null)
        //        {
        //            if (App.PublicClientApp == null)
        //            {
        //                KeepLogFile("Microsoft authentication is not configured.");
        //                return;
        //            }

        //            var result = await GetTokenAsync(scopes);

        //            if (result == null)
        //            {
        //                KeepLogFile("Microsoft authentication cancelled.");
        //                return;
        //            }

        //            OfficeAccount = result.Account;
        //        }

        //        if (OfficeAccount == null)
        //            return;

        //        KeepLogFile($"Microsoft user authenticated: {OfficeAccount.Username}");

        //        // Local server authentication temporarily disabled.
        //        // No HTTP requests to IPLocalServerForCalls.
        //        // No local SignIn or SignUp requests.

        //        // IMPORTANT:
        //        // SignedInUser and CurrentUser are not populated here.
        //        // Continue with functionality that only requires OfficeAccount.

        //        var user = await SignInUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);

        //        if (user?.UserID == null)
        //        {
        //            KeepLogFile("[AUTH] Application user authentication failed.");
        //            return;
        //        }

        //        OnUserAuthenticated();

        //        KeepLogFile($"[AUTH] Application user authenticated: {user.UserID}");

        //    }
        //    catch (Exception ex)
        //    {
        //        KeepLogFile($"SignInUser error: {ex}");
        //        throw;
        //    }
        //}
        //public async Task SignInUser()
        //{

        //    if (OfficeAccount != null)
        //    {
        //        var client = new HttpClient();
        //        var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}SignIn?username={OfficeAccount.Username}&password={OfficeAccount.HomeAccountId.ObjectId}");

        //        //MessageBox.Show($"CalleridServer = {SipClientSettings.Current.IPLocalServerForCalls}SignIn?username={userName}&password={password}");

        //        //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SignIn?username={userName}&password={password}");
        //        var response = await client.SendAsync(request);
        //        response.EnsureSuccessStatusCode();

        //        string content = await response.Content.ReadAsStringAsync();
        //        (Application.Current as App).SignedInUser = Newtonsoft.Json.JsonConvert.DeserializeObject<SignedInUserData>(content);
        //        //NotifyIconViewModel.Current.Refresh();
        //        if (SignedInUser.UserID == null)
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
        //    else
        //    {
        //        if (App.PublicClientApp != null)
        //        {
        //            try
        //            {
        //                var result = await GetTokenAsync(scopes);

        //                if (result != null)
        //                {
        //                    OfficeAccount = result.Account;
        //                }
        //            }
        //            catch (Exception exx)
        //            {


        //            }

        //            if (OfficeAccount != null)
        //            {
        //                await SignInUser(
        //                    OfficeAccount.Username,
        //                    OfficeAccount.HomeAccountId.ObjectId);

        //                if (SignedInUser?.UserID == null)
        //                {
        //                    await SignUpUser(
        //                        OfficeAccount.Username,
        //                        OfficeAccount.HomeAccountId.ObjectId);

        //                    await SignInUser(
        //                        OfficeAccount.Username,
        //                        OfficeAccount.HomeAccountId.ObjectId);
        //                }
        //                else
        //                {
        //                    int id = int.Parse(SignedInUser.UserID);

        //                    CurrentUser = database.Users
        //                        .FirstOrDefault(x => x.Id == id);

        //                    OnUserAuthenticated();
        //                }

        //                return;
        //            }
        //        }
        //        //if (App.PublicClientApp != null && this.MainWindow != null)
        //        //{
        //        //    IntPtr handle = IntPtr.Zero;
        //        //    try
        //        //    {
        //        //        handle = new WindowInteropHelper(this.MainWindow).Handle;
        //        //    }
        //        //    catch (Exception error)
        //        //    {


        //        //    }

        //        //    if (handle != IntPtr.Zero && App.PublicClientApp != null)
        //        //    {
        //        //        //var result = await App.PublicClientApp.AcquireTokenInteractive(scopes)
        //        //        //        .WithParentActivityOrWindow(handle) // WPF example
        //        //        //        .ExecuteAsync();
        //        //        var result = await GetTokenAsync(scopes, handle);
        //        //        OfficeAccount = result.Account;
        //        //    }

        //        //    else
        //        //    {
        //        //        IntiatializePopUp intiatializePopUp = new IntiatializePopUp();
        //        //        intiatializePopUp.ShowDialog();

        //        //    }
        //        //    if (OfficeAccount != null)
        //        //    {

        //        //        await SignInUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);
        //        //        if (SignedInUser?.UserID == null)
        //        //        {
        //        //            await SignUpUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);
        //        //            await SignInUser(OfficeAccount.Username, OfficeAccount.HomeAccountId.ObjectId);
        //        //        }
        //        //        else
        //        //        {
        //        //            int id = int.Parse(SignedInUser.UserID);
        //        //            CurrentUser = database.Users.Where(x => x.Id == id).FirstOrDefault();
        //        //            OnUserAuthenticated();
        //        //        }
        //        //        return;
        //        //    }


        //        //    //var result = await app.AcquireTokenInteractive(scopes)
        //        //    //      .WithPrompt(Prompt.SelectAccount)
        //        //    //      .ExecuteAsync();

        //        //}
        //    }
        //    //SignInWindow signInWindow = new SignInWindow();
        //    //signInWindow.ShowDialog();

        //    await MainThread.InvokeOnMainThreadAsync(async () =>
        //    {
        //        await Application.Current.MainPage.Navigation
        //            .PushModalAsync(new SignInWindow());
        //    });

        //    //signInWindow.Owner = this.MainWindow;
        //    //if (signInWindow.Owner != null)
        //    //    signInWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        //    //else
        //    //    signInWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;


        //    //var client = new HttpClient();
        //    //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SignIn?username={signInWindow.UserName}&password={signInWindow.Password}");
        //    //var response = await client.SendAsync(request);
        //    //response.EnsureSuccessStatusCode();

        //    //string content = await response.Content.ReadAsStringAsync();
        //    //(Application.Current as App).SignedInUser = Newtonsoft.Json.JsonConvert.DeserializeObject<SignedInUserData>(content);
        //    //if (SignedInUser.UserID == null)
        //    //    SignedInUser = null;
        //    //else
        //    //{


        //    //    //MicrosoftGraph.GraphHelper.InitializeGraphForUserAuth(SipClientSettings.Current, (info, cancel) =>
        //    //    //{
        //    //    //    // Display the device code message to
        //    //    //    // the user. This tells them
        //    //    //    // where to go to sign in and provides the
        //    //    //    // code to use.
        //    //    //    Console.WriteLine(info.Message);
        //    //    //    return Task.FromResult(0);
        //    //    //});

        //    //}


        //    //NotifyIconViewModel.Current.Refresh();

        //    //SignedInUserChanged?.Invoke(SignedInUser);
        //    if (SignedInUser?.UserID != null)
        //    {
        //        OnUserAuthenticated(); // ✅ HERE
        //    }






        //    //List<CallerTask> callerTasks = await this.GetCallerTask(signInWindow.UserName, signInWindow.Password);



        //    //public async Task<List<CallerIDEntities.CallerTask>> GetCallerTask(string userName, string password)
        //    //{
        //    //    var client = new HttpClient();
        //    //    var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SignIn?username={userName}&password={password}");
        //    //    var response = await client.SendAsync(request);
        //    //    response.EnsureSuccessStatusCode();

        //    //    string content = await response.Content.ReadAsStringAsync();
        //    //    return Newtonsoft.Json.JsonConvert.DeserializeObject<List<CallerTask>>(content);
        //    //}

        //}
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

        private async Task<bool> IsLoggingEnabled()
        {
            try
            {
                bool ret_val = false;
                using (var reg_value = Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM", true))
                {
                    if (reg_value == null)
                    {
                        await Application.Current.MainPage.DisplayAlert("Information", "Registry key for logging settings not found. Logging will be disabled. Please contact support to enable logging.", "Yes", "No");
                        Microsoft.Win32.RegistryKey reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM", true);
                        if (reg != null)
                        {
                            await Application.Current.MainPage.DisplayAlert("Information", "reg is not null ", "Yes", "No");
                            reg.SetValue("LogFileName", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt");
                            reg.SetValue("CreateLogs", 0);
                        }
                        else
                            await Application.Current.MainPage.DisplayAlert("Information", "reg = null", "Yes", "No");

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
                await Application.Current.MainPage.DisplayAlert("Information", "Error reading registry for logging settings. Logging will be disabled.", "Yes", "No");
                return false;
            }
        }


        private void LogException(string source, Exception ex)
        {
            if (!_loggingEnabled)
                return;
            Log.Error(ex, source);
        }
        private async Task<bool> EnsureAppReady()
        {
            while (true)
            {
                if (!IsDatabaseConfigured())
                {
                    // ✅ IMPORTANT
                    var settingsPage = new SipSettingsWindow()
                    {
                        //IsWizardMode = true
                    };

                    //if (settings.ShowDialog() != true)
                    //    return false;
                    await Application.Current.MainPage.Navigation.PushModalAsync(settingsPage);

                    bool result = await settingsPage.ResultTask;

                    if (!result)
                        return false;
                }

                if (await TestDatabaseConnection())
                    break;

                //MessageBox.Show("Cannot connect to database. Please fix settings.");
                await Application.Current.MainPage.DisplayAlert("Connection Error", "Cannot connect to database. Please fix settings.", "OK");
            }

            return true;
        }
        Guid productGuid = new Guid("{D32AA321-93EC-4D01-80B3-EB596A26C947}");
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
                        $"User Id={SipClientSettings.Current.user};Password={SipClientSettings.Current.DatabasePassword};" +
                        $"Encrypt=True;TrustServerCertificate=True;";
                }
                else
                {
                    conn.ConnectionString =
                        $"Data Source={Azure_EF6CodeConfig.SQLServer};Initial Catalog={Azure_EF6CodeConfig.SqlDatabaseName};User ID={Azure_EF6CodeConfig.SQLServerUserName};Password={Azure_EF6CodeConfig.SQLServerPassword};" +
                        $"Encrypt=True;TrustServerCertificate=False;";
                }
                await conn.OpenAsync();
                return true;
            }
            catch (Exception error)
            {
                return false;
            }

        }
        bool AudioReady = false;
        private async Task StartupAsync()
        {
            SipPhonesHelper.InitializeLogging();

            _loggingEnabled = await IsLoggingEnabled();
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

            //DispatcherUnhandledException += (s, ex) =>
            //{
            //    LogException("Dispatcher", ex.Exception);
            //    ex.Handled = true;
            //};

            TaskScheduler.UnobservedTaskException += (s, ex) =>
            {
                LogException("TaskScheduler", ex.Exception);
                ex.SetObserved();
            };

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
            //bool createdNew;
            //mutex = new System.Threading.Mutex(true, "MyUniqueAppName_Mutex", out createdNew);

            //if (!createdNew)
            //{
            //    MessageBox.Show("The application is already running.", "Single Instance", MessageBoxButton.OK, MessageBoxImage.Information);
            //    Shutdown();
            //    return;
            //}


            Trace.Listeners.Clear();

            // 2) Βάλε μόνο έναν default listener
            Trace.Listeners.Add(new DefaultTraceListener { Name = "Default" });

            // 3) (Προαιρετικό) Αν θες αρχείο log
            // Debug.Listeners.Add(new TextWriterTraceListener("callcrm.log") { Name = "File" });
            // Debug.AutoFlush = true;


            KeepLogFile("[Boot] Debug listeners = " + Trace.Listeners.Count);




            //System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("el-GR");


            // To start the server (e.g. in OnStartup or Main):

            //this.DispatcherUnhandledException += App_DispatcherUnhandledException;

            AppRegistry.ApplicationName = "CallerID";
            //Guid productGuid = new Guid("{BC860FC6-91D8-4A86-BB28-72B2E61E33FC}");


            var asm = typeof(SoftwareLockNet.Locker).Assembly;

            Debug.WriteLine(asm.FullName);
            Debug.WriteLine(asm.Location);

            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                Debug.WriteLine("Missing: " + e.Name);
                return null;
            };


            SoftwareLockNet.Locker.LoadAppsLocks(productGuid);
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
                Microsoft.Owin.Hosting.WebApp.Start<Startup>(url: baseAddress);
            }
            catch (Exception eorror)
            {

                //MessageBox.Show($"{CallerIDClient.Properties.Resource.InitializeWebAppTextError}{Environment.NewLine}baseAddress = {baseAddress}");
                //MessageBox.Show(eorror.Message + Environment.NewLine + eorror.StackTrace);
                string file = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\error.log";
                //MessageBox.Show($"Error file = {file}");
                KeepLogFile(eorror.ToString());
            }

            //MessageBox.Show("Start 1145");





            await InitializeDatabase();
            if (!await EnsureAppReady())
            {
                Application.Current?.Quit();
                //Shutdown();
                return;
            }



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


            if (!string.IsNullOrWhiteSpace(SipClientSettings.Current.DataServer))
            {
                if (SoftwareLockNet.Locker.CurrentAppLocker.IsLocked())
                {
                    var loginPage = new LicenseLoginPage();

                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        await Shell.Current.Navigation.PushModalAsync(loginPage);
                    });

                    Guid credentialId = await loginPage.ResultTask.Task;

                    if (credentialId == Guid.Empty)
                        return;

                    string activationUrl = BuildActivationUrl(credentialId);

                    var licensePage = new LicensePage(activationUrl);

                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        await Shell.Current.Navigation.PushModalAsync(licensePage);
                    });

                    await licensePage.ResultTask.Task;

                    if (SoftwareLockNet.Locker.CurrentAppLocker.IsLocked())
                        return;
                }

                //if (SoftwareLock.Locker.CurrentAppLocker.IsLocked())
                //{
                //    //#if DEBUG
                //    SoftwareLock.AppLicense appLicense = new SoftwareLock.AppLicense();

                //    System.Globalization.RegionInfo getRegionInfo = new System.Globalization.RegionInfo(System.Globalization.CultureInfo.CurrentCulture.LCID);
                //    appLicense.ISORegionName = getRegionInfo.ThreeLetterISORegionName;
                //    appLicense.ShowDialog();
                //    if (SoftwareLock.Locker.CurrentAppLocker.IsLocked())
                //        return;
                //    //#endif
                //}
            }
            //if (!SipClientSettings.Current.PJSipPhone)
            //    StartSipSorcerySipPhone();



            //            ServicBusID = ServiceBusManager.GetAssignedServiceBusID(Locker.CurrentAppLocker.GetLockCode(), Locker.GetDeviceID(), Locker.CurrentAppLocker.AppID);
            //#if _DEBUG
            //                ServicBusID = "b2d47631-1341-4fd0-9d65-bed0d5b04040";
            //                //ServicBusID = "dc25c035-9138-4790-890a-dd24aece53c8";//Καλυτερος
            //                //ServicBusID = "a0895fda-b39b-4357-9234-0a9a4a8e9f0b"; // Colosseo
            //#endif

            AzureAIConfig.Load("https://asfameazure.blob.core.windows.net/applications/CallCRM/ai.xml");

            //await SipClientSettings.Current.GetSpeechTime();

            _ = Task.Run(async () =>
            {
                try
                {
                    await SipClientSettings.Current.GetSpeechTime();
                    KeepLogFile($"[AI CONFIG] SpeechTime={SipClientSettings.Current.SpeechTime}");
                }
                catch (Exception ex)
                { KeepLogFile("[AI CONFIG ERROR] " + ex); }
            });

            //string initiateAi = SipClientSettings.Current.InitiateAI;
            //string SummaryAI = SipClientSettings.Current.SummaryAI;

            //extractor.LoadInspectionTypes("https://asfameazure.blob.core.windows.net/applications/CallCRM/KTEO/inspections.xml");

            //MessageBox.Show($"start 12");
            //MessageBox.Show("11");
            //create the notifyicon (it's a resource declared in NotifyIconResources.xaml
            //      notifyIcon = (TaskbarIcon)FindResource("NotifyIcon");
            //var popup = new IntiatializePopUp();

            //// ✅ assign BEFORE showing
            ////this.MainWindow = popup;
            //Application.Current.MainPage = popup;

            ////popup.Show();
            //await Application.Current.MainPage.Navigation.PushModalAsync(new IntiatializePopUp());
            //// ✅ NOW SignIn will work






            //await MainThread.InvokeOnMainThreadAsync(async () =>
            //{
            //    var popup = new IntiatializePopUp();

            //    await Application.Current.MainPage.Navigation
            //        .PushModalAsync(popup);
            //});





            try
            {

                _kteoDomain = KteoDomainLoader.Load(SipClientSettings.Current.ProductsXmlSasUrl, SipClientSettings.Current.DomainSasUrl);

                //BuildAcronymMapFromDomain(_kteoDomain);

            }
            catch (Exception error)
            {
                App.KeepLogFile($"[SoftPhone] Error loading KTEO domain: {error}");

            }

            bool authenticated = await EnsureMicrosoftSignInAsync();

            if (!authenticated)
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    Application.Current?.Quit();
                });

                return;
            }
            //await SignInUser();
            //try
            //{
            //    //CallerIDClient.IntiatializePopUp intiatializePopUp = new IntiatializePopUp();
            //    //intiatializePopUp.ShowDialog();

            //    //Dispatcher.BeginInvoke(new Action(() =>
            //    //{
            //    //    _initPopup = new IntiatializePopUp();
            //    //    _initPopup.Show();
            //    //}));


            //    //bool sipPhoneOnline = false;
            //    if (string.IsNullOrEmpty(SipClientSettings.Current.SipServer))
            //    {
            //        //NotifyIconViewModel.Current.theSipStatus = CallCRM_Maui.Properties.Resource.SipNoConfigMessage;
            //        //NotifyIconViewModel.Current.UpdateIconGreen(false);

            //        return;
            //    }

            //    if (!string.IsNullOrWhiteSpace(SipClientSettings.Current.SipUsername))
            //    {
            //        // NEW PJSIP ENGINE =====================================
            //        SIPPhone = PjSipPhone.Instance;

            //        // Hook events
            //        SIPPhone.IncomingCall += SIPPhone_IncomingCall;
            //        //SIPPhone.CallAnswered += SIPPhone_AnswerCall;
            //        SIPPhone.CallEnded += SIPPhone_EndOfCall;

            //        if (SipClientSettings.Current.CreateLogs)
            //        {

            //            string dir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm";

            //            if (!Directory.Exists(dir))
            //                Directory.CreateDirectory(dir);
            //            PjWrapperApi.pj_enable_file_logging(Path.Combine(dir, $"pjsip_log_{DateTime.Now.ToString("yyyyMMdd_HHmmss")}.txt"));
            //        }

            //        //      PjWrapperApi.pj_probe_audio_devices();

            //        //      var (inIndex, outIndex) = AudioDeviceManager.ResolveSelectedDeviceIndices(SipClientSettings.Current.AudioInDevice, SipClientSettings.Current.AudioOutDevice);

            //        //    PjWrapperApi.pj_wrapper_shutdown();

            //        //     this.SIPPhone.SetAudioDevices(inIndex, outIndex);


            //        //MMDevice inDev = SipClientSettings.Current.AudioInDevice;
            //        //MMDevice outDev = SipClientSettings.Current.AudioOutDevice;

            //        string inDevice = SipClientSettings.Current.AudioInDevice != null ? SipClientSettings.Current.AudioInDevice?.name : null;
            //        string outDevice = SipClientSettings.Current.AudioOutDevice != null ? SipClientSettings.Current.AudioOutDevice?.name : null;

            //        //if (string.IsNullOrEmpty(inDevice) || string.IsNullOrEmpty(outDevice))
            //        //{
            //        //    //NotifyIconViewModel.Current.theSipStatus = CallCRM_Maui.Properties.Resource.NoAudioDevices;// "No audio devices available";
            //        //    //NotifyIconViewModel.Current.UpdateIconGreen(false);
            //        //    //NotifyIconViewModel.Current.ShowBubble(CallCRM_Maui.Properties.Resource.NoAudioDevices, CallCRM_Maui.Properties.Resource.NoAudioDevicesText);
            //        //    return;
            //        //}

            //        // Start PJSIP
            //        SIPPhone.Start(
            //            SipClientSettings.Current.TransportProtocol,
            //            inDevice,
            //            outDevice,
            //            SipClientSettings.Current.SipUsername,
            //            SipClientSettings.Current.AuthneticationID,
            //            SipClientSettings.Current.Password,
            //            SipClientSettings.Current.SipServer,
            //            SipClientSettings.Current.pbxListeningPort,
            //            SipClientSettings.Current.CreateLogs,
            //            SipClientSettings.Current.GetEnabledCodecsOrdered(),
            //            SipClientSettings.Current.STUNServerDetail,
            //            SipClientSettings.Current.UseICE
            //        );

            //        if (SIPPhone.Online)
            //        {
            //            //NotifyIconViewModel.Current.theSipStatus = CallCRM_Maui.Properties.Resource.SipOnlineMessage;// "SIP: Online";
            //            //NotifyIconViewModel.Current.UpdateIconGreen(true);
            //            AudioReady = true;

            //        }

            //        else
            //        {
            //            //NotifyIconViewModel.Current.theSipStatus = CallCRM_Maui.Properties.Resource.SipOfflineMessage;// "SIP: Offline – Unable to connect";
            //            //NotifyIconViewModel.Current.UpdateIconGreen(false);
            //            //NotifyIconViewModel.Current.ShowBubble(CallCRM_Maui.Properties.Resource.SipOfflineMessage, CallCRM_Maui.Properties.Resource.SipOfflineBody);

            //        }




            //        //var (inIndex, outIndex) = AudioDeviceManager.ResolveSelectedDeviceIndices(SipClientSettings.Current.AudioInDevice, SipClientSettings.Current.AudioOutDevice);
            //        //if (inIndex < 0 || outIndex < 0)
            //        //{
            //        //    NotifyIconViewModel.Current.theSipStatus = CallCRM_Maui.Properties.Resource.NoAudioDevices;// "No audio devices available";
            //        //    NotifyIconViewModel.Current.UpdateIconGreen(false);
            //        //    NotifyIconViewModel.Current.ShowBubble(CallCRM_Maui.Properties.Resource.NoAudioDevices, CallCRM_Maui.Properties.Resource.NoAudioDevicesText);
            //        //}
            //        //else
            //        //{
            //        //this.SIPPhone.SetAudioDevices(inIndex, outIndex);
            //        //    AudioReady = true;
            //        //}
            //    }

            //    //await SignInUser();

            //    Task.Run(async () =>
            //    {
            //        while (true)
            //        {
            //            System.Threading.Thread.Sleep(200);

            //            if (!AudioReady)
            //            {
            //                System.Threading.Thread.Sleep(200);
            //                continue;
            //            }

            //            if (await IsOnline())
            //            {


            //                //ReadyToUse = SIPPhone.Online;

            //                //if (ReadyToUse)
            //                //{

            //                await MainThread.InvokeOnMainThreadAsync(async () =>
            //                {
            //                    // await SignInUser();
            //                });

            //                //_ = Dispatcher.BeginInvoke(new Action(() =>
            //                //{
            //                //    //this.SignInUser();
            //                //}));

            //                //}

            //                break;
            //            }
            //            else
            //                System.Threading.Thread.Sleep(5000);
            //        }

            //    });

            //}
            //catch (Exception error)
            //{
            //    //if (error.InnerException != null)
            //    //    MessageBox.Show("error here = " + error.InnerException.Message + Environment.NewLine + error.InnerException.StackTrace);
            //    //else

            //    //    MessageBox.Show("error there = " + error.Message + Environment.NewLine + error.StackTrace);
            //}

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
                        //MessageBox.Show(error.Message + Environment.NewLine + error.StackTrace);
                    }

                    try
                    {

                    }
                    catch (Exception error)
                    {


                    }
                }
            }

            StartSipPhone();

            //_startupCompletion.TrySetResult(true);

            //await SignInUser();

            await GetCalendar();

            LoadPlugins();

            //InitializeServiceBus();



        }

        private string BuildActivationUrl(Guid credentialId)
        {


            string registerPage = SoftwareLockNet.Locker.RegistraitionPage;

            registerPage = registerPage.Replace(
                "MobileAppRegistrationPage.aspx",
                "ActivateSoftwareLicense.aspx");

            var region =
                new System.Globalization.RegionInfo(
                    System.Globalization.CultureInfo.CurrentCulture.LCID);

            return registerPage +
                   $"?SerialNumber={SoftwareLockNet.Locker.CurrentAppLocker.GetLockCode()}" +
                   $"&DeviceID={SoftwareLockNet.Locker.GetWebDeviceID()}" +
                   $"&AppGuid={{{productGuid}}}" +
                   $"&CredentialID={credentialId}" +
                   $"&Region={region.ThreeLetterISORegionName}";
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

        public SoftPhone MainSoftPhone { get; private set; }

        public void RegisterMainSoftPhone(SoftPhone phone)
        {
            if (phone == null)
                return;

            if (phone.DisplayMode != SoftPhoneDisplayMode.Normal)
                return;

            if (MainSoftPhone != null)
                return;

            MainSoftPhone = phone;

            if (CurrentSoftPhone == null)
                CurrentSoftPhone = phone;

            KeepLogFile($"[MAIN SOFTPHONE] Registered: {phone.GetHashCode()}");
        }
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
                                App.KeepLogFile($"{DateTime.Now} - Exception in Incoming call  = {error.Message} - InnerException = {error.InnerException}{Environment.NewLine}");
                            }
                            catch (Exception dsdsfsd)
                            {
                                App.KeepLogFile($"{DateTime.Now} - incomi = {dsdsfsd.Message}  {Environment.NewLine}");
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

        public void InvokeCallAnswered(ICall call)
        {
            SIPPhone_AnswerCall(call);
        }

        private void SIPPhone_AnswerCall(ICall call)
        {
            if (call == null)
                return;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                var phone = GetCallSoftPhone(call);

                if (phone == null)
                {
                    KeepLogFile($"[ANSWER] No registered SoftPhone for {call.CallID}");
                    return;
                }

                KeepLogFile($"[ANSWER] CallID={call.CallID}, Phone={phone.GetHashCode()}");

                phone.CallAnswered(call);
            });
        }

        //private void SIPPhone_AnswerCall(ICall arg)
        //{

        //    KeepLogFile($"[TRACE] CallAnswered event received. CallID={arg.CallID}");

        //    MainThread.BeginInvokeOnMainThread(() =>
        //    {
        //        if (CurrentSoftPhone == null)
        //        {
        //            KeepLogFile($"[TRACE] No active SoftPhone");
        //            return;
        //        }

        //        KeepLogFile($"[TRACE] Forwarding CallAnswered to active SoftPhone");

        //        CurrentSoftPhone.CallAnswered(arg);
        //    });


        //    //_ = Dispatcher.Dispatch(new Action(() =>
        //    //{
        //    //    KeepLogFile($"[TRACE] MainWindow={Application.Current.MainWindow?.GetType().Name}");
        //    //    if (Application.Current.MainWindow is CallCRM_Maui.SoftPhone)
        //    //        (Application.Current.MainWindow as CallCRM_Maui.SoftPhone).CallAnswered(arg);

        //    //}));


        //    //return true;
        //}
        public static CallsHistory CallsHistory { get; } = new CallsHistory();


        public ICall _activeCall;
        //Dictionary<string, CallCRM_Maui.SoftPhone> ActiveCalls = new Dictionary<string, CallCRM_Maui.SoftPhone>();

        private readonly ConcurrentDictionary<string, SoftPhone> ActiveCalls = new ConcurrentDictionary<string, SoftPhone>();

        private readonly ConcurrentDictionary<string, SoftPhone> ProcessingCalls = new ConcurrentDictionary<string, SoftPhone>();

        public void RegisterActiveCall(ICall call, SoftPhone phone)
        {
            if (call == null || phone == null)
                return;

            string id = call.CallID.ToString();

            ActiveCalls[id] = phone;

            KeepLogFile(
                $"[CALL REGISTER] CallID={id}, Phone={phone.GetHashCode()}");
        }

        public SoftPhone GetCallSoftPhone(ICall call)
        {
            if (call == null)
                return null;

            ActiveCalls.TryGetValue(call.CallID.ToString(), out var phone);

            return phone;
        }

        public void MoveCallToProcessing(ICall call)
        {
            if (call == null)
                return;

            string id = call.CallID.ToString();

            if (ActiveCalls.TryRemove(id, out var phone))
            {
                ProcessingCalls[id] = phone;

                KeepLogFile($"[CALL PROCESSING] CallID={id}");
            }
        }

        public void FinishCallProcessing(ICall call)
        {
            if (call == null)
                return;

            string id = call.CallID.ToString();

            ProcessingCalls.TryRemove(id, out _);

            KeepLogFile($"[CALL FINISHED] CallID={id}");
        }
        public async Task DismissTemporarySoftPhoneAsync(SoftPhone phone)
        {
            if (phone == null || phone.DisplayMode != SoftPhoneDisplayMode.CallingTask)
                return;

            await RequestSoftPhoneDismissalAsync(phone);
        }

        //public async Task DismissTemporarySoftPhoneAsync(SoftPhone phone)
        //{
        //    if (phone == null || !phone.IsTemporarySoftPhone)
        //        return;

        //    await MainThread.InvokeOnMainThreadAsync(async () =>
        //    {
        //        await _temporaryNavigationLock.WaitAsync();

        //        try
        //        {
        //            _pendingTemporaryDismissals.Add(phone);

        //            var navigation = Application.Current.MainPage.Navigation;

        //            while (navigation.ModalStack.Count > 0)
        //            {
        //                var top = navigation.ModalStack.LastOrDefault()
        //                    as SoftPhone;

        //                if (top == null ||                            !_pendingTemporaryDismissals.Contains(top))
        //                {
        //                    break;
        //                }

        //                _pendingTemporaryDismissals.Remove(top);

        //                await navigation.PopModalAsync();

        //                if (CurrentSoftPhone == top)
        //                    CurrentSoftPhone = top.PreviousSoftPhone;

        //                top.NotifyTemporaryPageDismissed();

        //                KeepLogFile(                            $"[TEMP PHONE DISMISSED] {top.GetHashCode()}");
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            KeepLogFile($"[TEMP NAVIGATION ERROR] {ex}");
        //        }
        //        finally
        //        {
        //            _temporaryNavigationLock.Release();
        //        }
        //    });
        //}

        //public async Task DismissTemporarySoftPhoneAsync(SoftPhone phone)
        //{
        //    if (phone == null || !phone.IsTemporarySoftPhone)
        //        return;

        //    await MainThread.InvokeOnMainThreadAsync(async () =>
        //    {
        //        var navigation = Application.Current.MainPage.Navigation;

        //        if (navigation.ModalStack.LastOrDefault() != phone)
        //        {
        //            KeepLogFile($"[TEMP PHONE] Not topmost: {phone.GetHashCode()}");

        //            return;
        //        }

        //        await navigation.PopModalAsync();

        //        if (CurrentSoftPhone == phone)
        //            CurrentSoftPhone = phone.PreviousSoftPhone;

        //        KeepLogFile(
        //            $"[TEMP PHONE] Dismissed: {phone.GetHashCode()}");
        //    });
        //}


        private void SIPPhone_IncomingCall(ICall call)
        {
            if (call == null)
                return;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    string raw = call.CallNumber ?? "";
                    string phone = Regex.Match(raw, @"\d+").Value;

                    KeepLogFile($"[INCOMING] CallID={call.CallID}, Phone={phone}");

                    // Prevent duplicate handling.
                    if (GetCallSoftPhone(call) != null)
                        return;

                    SoftPhone target = CurrentSoftPhone;

                    // Phase 1: Only one active call is supported.
                    bool occupied = ActiveCalls.Values.Any() || ProcessingCalls.Values.Any();

                    if (occupied)
                    {
                        KeepLogFile($"[INCOMING] Additional call {call.CallID} " +
                            "received while another call is active or processing.");

                        // TODO: Implement SIP busy/reject handling.
                        // Do not create another SoftPhone.
                        return;
                    }

                    // No SoftPhone available.
                    if (target == null)
                    {
                        KeepLogFile("[INCOMING] No SoftPhone available.");

                        return;
                    }

                    // Do not reuse a CallingTask SoftPhone.
                    if (target.DisplayMode ==
                        SoftPhoneDisplayMode.CallingTask)
                    {
                        KeepLogFile("[INCOMING] CallingTask SoftPhone is open.");

                        return;
                    }

                    // Reuse the existing Main SoftPhone.
                    _activeCall = call;

                    target.SetIncomingCall(call, phone);

                    RegisterActiveCall(call, target);

                    KeepLogFile($"[INCOMING] Reusing Main SoftPhone " + $"{target.GetHashCode()}");
                }
                catch (Exception ex)
                {
                    KeepLogFile($"[INCOMING ERROR] {ex}");
                }
            });
        }

        //private void SIPPhone_IncomingCall(ICall call)
        //{
        //    if (call == null)
        //        return;

        //    MainThread.BeginInvokeOnMainThread(async () =>
        //    {
        //        try
        //        {
        //            string raw = call.CallNumber ?? "";
        //            string phone = Regex.Match(raw, @"\d+").Value;

        //            _activeCall = call;

        //            KeepLogFile($"[INCOMING] CallID={call.CallID}, Phone={phone}");

        //            // Prevent duplicate handling of the same SIP call.
        //            if (GetCallSoftPhone(call) != null)
        //            {
        //                KeepLogFile($"[INCOMING] Already registered: {call.CallID}");
        //                return;
        //            }

        //            SoftPhone target = CurrentSoftPhone;

        //            // An existing registered call means this SoftPhone
        //            // cannot be reused for the incoming call.
        //            bool occupied = target != null && ActiveCalls.Values.Any(p => ReferenceEquals(p, target)) || ProcessingCalls.Values.Any(p => ReferenceEquals(p, target));

        //            if (target == null || occupied)
        //            {
        //                // Create a separate instance for the new call.
        //                //target = new SoftPhone();

        //                SoftPhone previous = CurrentSoftPhone;

        //                target = new SoftPhone
        //                {
        //                    IsTemporarySoftPhone = true,
        //                    PreviousSoftPhone = previous
        //                };




        //                KeepLogFile($"[INCOMING] Created temporary SoftPhone {target.GetHashCode()}");

        //                // The constructor sets CurrentSoftPhone.
        //                // This instance becomes the visible call interface.
        //                CurrentSoftPhone = target;

        //                target.SetIncomingCall(call, phone);
        //                RegisterActiveCall(call, target);

        //                await Application.Current.MainPage.Navigation
        //                    .PushModalAsync(target);
        //            }
        //            else
        //            {
        //                // Reuse the existing idle SoftPhone.
        //                target.SetIncomingCall(call, phone);
        //                RegisterActiveCall(call, target);

        //                KeepLogFile($"[INCOMING] Reusing SoftPhone {target.GetHashCode()}");
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            KeepLogFile($"[INCOMING ERROR] {ex}");
        //        }
        //    });
        //}

        //private void SIPPhone_IncomingCall(ICall call)
        //{
        //    KeepLogFile($"[INCOMING] CallID={call?.CallID}");

        //    if (call == null)
        //        return;

        //    MainThread.BeginInvokeOnMainThread(() =>
        //    {
        //        try
        //        {
        //            string raw = call.CallNumber ?? "";
        //            string phone = Regex.Match(raw, @"\d+").Value;

        //            _activeCall = call;

        //            var softPhone = CurrentSoftPhone;

        //            if (softPhone == null)
        //            {
        //                KeepLogFile("[INCOMING] SoftPhone not available");
        //                return;
        //            }

        //            KeepLogFile(
        //                $"[INCOMING] Updating existing SoftPhone: {phone}");

        //            softPhone.SetIncomingCall(call, phone);
        //        }
        //        catch (Exception ex)
        //        {
        //            KeepLogFile($"[INCOMING ERROR] {ex}");
        //        }
        //    });
        //}

        //private void SIPPhone_IncomingCall(ICall call)
        //{
        //    KeepLogFile($"[TRACE] SIPPhone_IncomingCall ENTER callId={call.CallID}");

        //    Dispatcher.Dispatch(new Action(() =>
        //    {
        //        try
        //        {
        //            string raw = call.CallNumber;
        //            string phone = Regex.Match(raw, @"\d+").Value;
        //            //string callID = call.CallID.ToString();
        //            string callUID = Guid.NewGuid().ToString("N");
        //            _activeCall = call;
        //            this.OnIncommingCall(phone, callUID, call);



        //        }
        //        catch (Exception ex)
        //        {
        //            KeepLogFile($"[TRACE] Exception on SIPPhone_IncomingCallcallId={call.CallID}: {ex.Message}");
        //        }
        //    }));
        //}

        private void SIPPhone_EndOfCall(ICall call)
        {
            if (call == null)
                return;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                var phone = GetCallSoftPhone(call);

                if (phone == null)
                {
                    KeepLogFile($"[END] No registered SoftPhone for {call.CallID}");
                    return;
                }

                KeepLogFile($"[END] CallID={call.CallID}, Phone={phone.GetHashCode()}");

                MoveCallToProcessing(call);

                phone.HandleCallEnded(call);
            });
        }

        private readonly HashSet<SoftPhone> _pendingSoftPhoneDismissals = new HashSet<SoftPhone>();

        private readonly SemaphoreSlim _temporaryNavigationLock = new SemaphoreSlim(1, 1);

        public async Task RequestSoftPhoneDismissalAsync(SoftPhone phone)
        {
            if (phone == null || phone.DisplayMode != SoftPhoneDisplayMode.CallingTask)
                return;

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await _temporaryNavigationLock.WaitAsync();

                try
                {
                    var navigation = Application.Current.MainPage.Navigation;

                    _pendingSoftPhoneDismissals.Add(phone);

                    while (navigation.ModalStack.Count > 0)
                    {
                        var top = navigation.ModalStack.LastOrDefault()
                            as SoftPhone;

                        if (top == null)
                            break;

                        if (!_pendingSoftPhoneDismissals.Contains(top))
                            break;

                        await navigation.PopModalAsync();

                        _pendingSoftPhoneDismissals.Remove(top);
                        if (CurrentSoftPhone == top)
                        {
                            CurrentSoftPhone = top.PreviousSoftPhone ?? MainSoftPhone;
                        }

                        KeepLogFile(
                            $"[SOFTPHONE RESTORED] " +
                            $"Current={CurrentSoftPhone?.GetHashCode()}, " +
                            $"Main={MainSoftPhone?.GetHashCode()}");
                        //if (CurrentSoftPhone == top)
                        //    CurrentSoftPhone = top.PreviousSoftPhone;

                        //if (top.IsTemporarySoftPhone)
                        top.NotifyTemporaryPageDismissed();

                        KeepLogFile(
                            $"[NAVIGATION] Dismissed SoftPhone {top.GetHashCode()}");
                    }
                }
                catch (Exception ex)
                {
                    KeepLogFile($"[NAVIGATION ERROR] {ex}");
                }
                finally
                {
                    _temporaryNavigationLock.Release();
                }
            });
        }

        //private void SIPPhone_EndOfCall(ICall call)
        //{

        //    if (call == null)
        //        return;
        //    KeepLogFile($"[TRACE] EndOfCall callId={call.CallID}");

        //    if (ActiveCalls.Remove(call.CallID.ToString()))
        //    {
        //        KeepLogFile($"[TRACE] Removed call {call.CallID} from ActiveCalls");
        //    }
        //    else
        //    {
        //        KeepLogFile($"[TRACE] Call {call.CallID} NOT found in ActiveCalls");
        //    }


        //    MainThread.BeginInvokeOnMainThread(() =>
        //    {
        //        var softPhone = CurrentSoftPhone;

        //        if (softPhone == null)
        //        {
        //            KeepLogFile("[APP CALL ENDED] SoftPhone is null");
        //            return;
        //        }

        //        KeepLogFile($"[APP CALL ENDED] CallID={call.CallID}, " + $"SoftPhoneCallID={softPhone.SipCall?.CallID}");

        //        if (softPhone.SipCall?.CallID == call.CallID)
        //        {
        //            softPhone.HandleCallEnded(call);
        //        }
        //        //if (CurrentSoftPhone?.SipCall?.CallID == call.CallID)
        //        //{
        //        //    CurrentSoftPhone.ResetCallUI();
        //        //}
        //    });

        //    //_ = Dispatcher.BeginInvoke(new Action(() =>
        //    //{ /* Your code here */

        //    //    //if (!SipClientSettings.Current.KeepPopupOpen)
        //    //    //{
        //    //    if (Application.Current.MainWindow != null)
        //    //    {
        //    //        if (Application.Current.MainWindow == CloseWindowOnHungUp)
        //    //        {
        //    //            if (CloseWindowOnHungUp?.IncommingCall?.Αnswered == false)
        //    //            {

        //    //                Application.Current.MainWindow.Close();
        //    //                Application.Current.MainWindow = null;
        //    //                CloseWindowOnHungUp = null;
        //    //            }
        //    //        }
        //    //        if (Application.Current.MainWindow is CallerIDClient.SoftPhone)
        //    //        {



        //    //            (Application.Current.MainWindow as CallerIDClient.SoftPhone).CallEnded(arg);
        //    //            //(App.Current as App).CurrentSoftPhone = null;
        //    //            //OpenNextQueuedCall();
        //    //        }
        //    //    }
        //    //    //}
        //    //}));
        //    //return true;

        //}


        private readonly TaskCompletionSource<bool> _startupCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<bool> StartupCompleted => _startupCompletion.Task;

        private void StartSipPhone()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SipClientSettings.Current.SipServer))
                    return;

                if (string.IsNullOrWhiteSpace(SipClientSettings.Current.SipUsername))
                    return;

                SIPPhone = PjSipPhone.Instance;

                SIPPhone.DispatchToUI = action => Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(action);
                SIPPhone.IncomingCall -= SIPPhone_IncomingCall;
                SIPPhone.IncomingCall += SIPPhone_IncomingCall;

                SIPPhone.CallEnded -= SIPPhone_EndOfCall;
                SIPPhone.CallEnded += SIPPhone_EndOfCall;

                SIPPhone.CallAnswered -= SIPPhone_AnswerCall;
                SIPPhone.CallAnswered += SIPPhone_AnswerCall;


                if (SIPPhone.Online)
                {
                    AudioReady = true;
                    return;
                }

                //SIPPhone.IncomingCall += SIPPhone_IncomingCall;
                //SIPPhone.CallEnded += SIPPhone_EndOfCall;

                if (SipClientSettings.Current.CreateLogs)
                {
                    string dir = Path.Combine(FileSystem.AppDataDirectory, "logs");

                    Directory.CreateDirectory(dir);

                    PjWrapperApi.pj_enable_file_logging(Path.Combine(dir, $"pjsip_{DateTime.Now:yyyyMMdd_HHmmss}.txt"));
                }



                string inDevice = null;
                string outDevice = null;
                int initResult = PjWrapperApi.pj_initialize(SipClientSettings.Current.STUNServerDetail, SipClientSettings.Current.UseICE, SipClientSettings.Current.CreateLogs);
                if (initResult != 0)
                {
                    KeepLogFile($"PJSIP initialization failed: {initResult}");
                    return;
                }

#if WINDOWS
                inDevice = SipClientSettings.Current.AudioInDevice?.name;

                outDevice = SipClientSettings.Current.AudioOutDevice?.name;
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
                AudioReady = SIPPhone.Online;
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
                //config.EnableSwagger(c =>
                //{
                //    c.SingleApiVersion("v2", "SelfHost API");
                //    c.ResolveConflictingActions(apiDescriptions => apiDescriptions.First());
                //})
                //.EnableSwaggerUi();

                //appBuilder.UseWebApi(config);
            }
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