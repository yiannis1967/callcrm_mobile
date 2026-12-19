using Azure;
using CallCRM_Maui.Controllers;
using CallCRM_Maui.Views;
using CallerIDEntities;
using CallerIDExtensions;

using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Communications.Calls.Item.KeepAlive;

using Microsoft.Graph.Models.CallRecords;
using Microsoft.Kiota.Abstractions;
using Newtonsoft.Json;
using SipPhones;

using System;
using System.CodeDom;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Core.Common.CommandTrees;
using System.Data.Entity.Migrations;

using System.Diagnostics;

using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;





namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for OutcomeCallSoftPhone.xaml
    /// </summary>
    /// <MetaDataID>{45cf7e76-f706-4261-9a01-2d9f5d50254e}</MetaDataID>
    public partial class SoftPhone : ContentPage, System.ComponentModel.INotifyPropertyChanged, ICallAudioMediaStream
    {


        private static int _instanceCounter;
        public SoftPhone()
        {

            InitializeComponent();
            //this.Closing += Window_Closing;
            //Loaded += (_, __) =>
            //{
            //    Left = SystemParameters.WorkArea.Right - ActualWidth;
            //};

            _instanceCounter++;
            App.KeepLogFile("[SoftPhone] ctor instance #" + _instanceCounter + " **************** =" + this.GetHashCode());


            //(App.Current as App).SIPPhone.CallAnswered += SIPPhone_CallAnswered;
            //(App.Current as App).SIPPhone.CallEnded += SIPPhone_CallEnded;


            //MessageBox.Show("SoftPhone Default Constructor");


            //App.KeepLogFile("Listeners at constractor SoftPhone(): " + Debug.Listeners.Count);

            //App.KeepLogFile("[SoftPhone] ctor instance **************** =" + this.GetHashCode());

            //foreach (TraceListener l in Debug.Listeners)
            //{

            //    App.KeepLogFile("[Boot] Listener: " + l.Name + " (" + l.GetType().FullName + ")");
            //}

            (App.Current as App).CurrentSoftPhone = this;


            //(App.Current as App).SIPPhone.CallEnded += SIPPhone_CallEnded;

            //((INotifyCollectionChanged)BookingList.Items).CollectionChanged += (s, e) =>
            //{
            //    Dispatcher.BeginInvoke(new Action(() =>
            //    {
            //        if (BookingList.Items.Count > 0)
            //            //BookingList.ScrollIntoView(BookingList.Items[BookingList.Items.Count - 1]);
            //            BookingList.ScrollIntoView(BookingList.Items[0]);
            //    }), DispatcherPriority.Render);
            //};


            //if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            //{
            //    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            //    System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            //}



            //OpenDatabase();
            //DataContext = this;
            try
            {
                BindingContext = this;
            }
            catch (Exception err)
            {

                throw;
            }



            //if (SipClientSettings.Current.PositionX > 0)
            //{
            //    Left = SipClientSettings.Current.PositionX;
            //    Top = SipClientSettings.Current.PositionY;
            //    WindowStartupLocation = WindowStartupLocation.Manual;
            //}
            //else
            //{
            //    Left = 100;
            //    Top = 100;

            //    SipClientSettings.Current.PositionX = (int)Left;
            //    SipClientSettings.Current.PositionY = (int)Top;

            //    WindowStartupLocation = WindowStartupLocation.CenterScreen;
            //}


            //Loaded += SoftPhone_OnLoaded;
            //Closed += SoftPhone_Closed;

            //SIPPhone.MediaActive += OnMediaActive;

            //AnswerVisibility = Visibility.Visible;
            //CallVisibility = Visibility.Collapsed;

            AnswerVisibility = false;
            CallVisibility = true;


            if ((Application.Current as App).SignedInUser?.UserID != null)
            {
                SignInUser = (Application.Current as App).SignedInUser.UserName;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));
            }
            else
            {
                SignInUser = CallCRM_Maui.Properties.Resource.SignInMenuHeader;// "Sign In";
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));

            }


            SignInCommand = new DelegateCommand
            {
                CanExecuteFunc = () => true,
                CommandAction = async (o) =>
                {
                    if ((Application.Current as App).SignedInUser?.UserID != null)
                    {
                        await (Application.Current as App).SignOutUser();
                        return;
                    }

                    await (Application.Current as App).SignInUser();


                }
            };


        }

        private bool _softPhoneInitialized = false;
        private bool _softPhoneInitializing = false;

        // Identifies the call currently owning the screen.
        private long _callUiGeneration = 0;

        // Prevents an old call from resetting a newer call.
        private bool _summaryProcessing = false;

        private const int SummaryDisplayMilliseconds = 1000;

        private long BeginCallUiSession()
        {
            return Interlocked.Increment(ref _callUiGeneration);
        }

        private bool IsCurrentCallUiSession(long generation)
        {
            return Interlocked.Read(ref _callUiGeneration) == generation;
        }
        private readonly SemaphoreSlim _pendingTasksRefreshLock =
    new SemaphoreSlim(1, 1);

        private async Task RefreshPendingTasksAsync()
        {
            if (!await _pendingTasksRefreshLock.WaitAsync(0))
                return;

            try
            {
                var app = Application.Current as App;
                var userId = app?.SignedInUser?.UserID;

                if (string.IsNullOrWhiteSpace(userId))
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        PendingTasksCount = 0;
                        FirstPendingTaskDate = null;
                    });

                    return;
                }

                string url =
                    $"{SipClientSettings.Current.IPLocalServerForCalls}" +
                    $"UserTasks?userID={Uri.EscapeDataString(userId)}" +
                    $"&forDate={Uri.EscapeDataString(DateTime.Today.ToString("yyyy-MM-dd"))}";

                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    var response = await client.GetAsync(url);
                    response.EnsureSuccessStatusCode();

                    string json = await response.Content.ReadAsStringAsync();

                    var result =                        JsonConvert.DeserializeObject<UserTasksResponse>(json);

                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        PendingTasksCount = result?.TotalPendingTasks ?? 0;
                        FirstPendingTaskDate = result?.FirstPendingTaskDate;
                    });
                }
            }
            catch (Exception ex)
            {
                App.KeepLogFile(
                    "[PENDING TASKS ERROR] " + ex);
            }
            finally
            {
                _pendingTasksRefreshLock.Release();
            }
        }
        

        private void StartPendingTasksRefresh()
        {
            _pendingTasksTimerCts?.Cancel();

            var cts = new CancellationTokenSource();
            _pendingTasksTimerCts = cts;

            _ = RefreshPendingTasksLoopAsync(cts.Token);
        }

        private async Task RefreshPendingTasksLoopAsync(
            CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await RefreshPendingTasksAsync();

                    await Task.Delay(
                        TimeSpan.FromSeconds(60),
                        token);
                }
            }
            catch (OperationCanceledException)
            {
                // Normal cancellation.
            }
            catch (Exception ex)
            {
                App.KeepLogFile(
                    "[PENDING TASKS REFRESH ERROR] " + ex);
            }
        }
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            StartPendingTasksRefresh();
            var app = Application.Current as App;

            if (app == null)
                return;

            // Initially disabled.
            //CanMakeCall = false;
            if (!_softPhoneInitialized)
                CanMakeCall = false;

            // Prevent concurrent initialization.
            if (_softPhoneInitializing)
                return;

            _softPhoneInitializing = true;

            try
            {
                // Wait for application startup.
                bool startupSucceeded = await app.StartupCompleted;

                if (!startupSucceeded || app.SIPPhone == null)
                {
                    App.KeepLogFile("[SoftPhone] SIP startup not completed.");

                    return;
                }

                // Initialize SoftPhone only once.
                if (!_softPhoneInitialized)
                {
                    SipClientSettings.Current.InitializeAudioDevices();

                    await SoftPhone_OnLoaded(this, EventArgs.Empty);

                    _softPhoneInitialized = true;

                    App.KeepLogFile("[SoftPhone] Initialization completed.");
                }

                // Enable dialing only when SIP is online.
                //CanMakeCall = app.SIPPhone.Online;
                CanMakeCall = _softPhoneInitialized && !_softPhoneInitializing && app.SIPPhone?.Online == true;

                App.KeepLogFile($"[SoftPhone] CanMakeCall={CanMakeCall}");
            }
            catch (Exception ex)
            {
                CanMakeCall = false;

                App.KeepLogFile($"[SoftPhone] Initialization failed: {ex}");
            }
            finally
            {
                //_softPhoneInitializing = false;


                _softPhoneInitializing = false;

                CanMakeCall = _softPhoneInitialized && app.SIPPhone?.Online == true;

                App.KeepLogFile($"[SoftPhone READY] " + $"Initialized={_softPhoneInitialized}, " + $"SIPOnline={app.SIPPhone?.Online}, " + $"CanMakeCall={CanMakeCall}");


            }
        }

        //private bool _softPhoneInitialized = false;
        //private bool _softPhoneInitializing = false;


        //protected override async void OnAppearing()
        //{
        //    base.OnAppearing();

        //    if (_softPhoneInitialized || _softPhoneInitializing)
        //        return;

        //    _softPhoneInitializing = true;

        //    try
        //    {
        //        var app = Application.Current as App;

        //        if (app == null)
        //        {
        //            App.KeepLogFile("[SoftPhone] Application.Current is null.");
        //            return;
        //        }
        //        //await app.StartupCompleted; // Wait for the app to finish startup before initializing the SoftPhone


        //        bool startupSucceeded = await app.StartupCompleted;

        //        if (!startupSucceeded)
        //        {
        //            App.KeepLogFile("[SoftPhone] Startup finished without SIP initialization.");

        //            return;
        //        }



        //        if (app.SIPPhone == null)
        //        {
        //            App.KeepLogFile("[SoftPhone] SIPPhone is null.");
        //            return;
        //        }

        //        SipClientSettings.Current.InitializeAudioDevices();

        //        // Initialize the SoftPhone only once.
        //        await SoftPhone_OnLoaded(this, EventArgs.Empty);


        //        _softPhoneInitialized = true;

        //        App.KeepLogFile("[SoftPhone] Initialization completed.");
        //    }
        //    catch (Exception ex)
        //    {
        //        App.KeepLogFile($"[SoftPhone] Initialization failed: {ex}");
        //    }
        //    finally
        //    {
        //        _softPhoneInitializing = false;
        //    }
        //}
        //protected override void OnAppearing()
        //{
        //    base.OnAppearing();
        //    SoftPhone_OnLoaded(this, EventArgs.Empty);
        //}

        private bool _mainCallMediaReady = false;

        private void OnMediaActive(ICall call)
        {
            if (mainCall != null && call.CallID == mainCall.CallID)
            {
                App.KeepLogFile("✅ MAIN CALL MEDIA READY");
                _mainCallMediaReady = true;
            }
        }


        //private static bool IsNearEnd(ScrollViewer sv)
        //{
        //    // consider “near the bottom” if within 1 viewport height
        //    return sv.ScrollableHeight - sv.VerticalOffset <= sv.ViewportHeight * 1.1;
        //}


        private async Task SendAgentTurnAsync(string text, DateTime startUtc, DateTime endUtc, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            text = text.Trim();

            try
            {
                if (_bookingOrchestrator != null)
                {

                    App.KeepLogFile("[AGENT → NLU] " + text);
                    await _bookingOrchestrator.FeedSentenceAsync("agent", text).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                // normal
            }
            catch (Exception ex)
            {
                App.KeepLogFile("[AGENT NLU ERROR] " + ex);
            }
        }


        private async Task SendCustomerTurnAsync(string text, DateTime startUtc, DateTime endUtc, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(text)) return;



            text = FixAcronyms(text); // you already have it

            try
            {
                App.KeepLogFile("[CUSTOMER->ORCH] " + text);
                // Preferred: semantic NLU via your booking orchestrator
                if (_bookingOrchestrator != null)
                    await _bookingOrchestrator.FeedSentenceAsync("customer", text).ConfigureAwait(false);

                // Or (optional) generative streamer:
                // EnsureStreamer();
                // await _streamer.SendAsync("customer", text, startUtc, endUtc, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { /* normal */ }
            catch (Exception ex)
            {

                App.KeepLogFile("[LLM] " + ex);

            }
        }

        protected void RaisePropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }


        private BookingOrchestrator _bookingOrchestrator;
        private string[] _allowedInspectionTypes; // 

        private int _pendingTasksCount;
        public int PendingTasksCount
        {
            get => _pendingTasksCount;
            set
            {
                _pendingTasksCount = value;
                RaisePropertyChanged(nameof(PendingTasksCount));
                RaisePropertyChanged(nameof(HasPendingTasks));
            }
        }

        public bool HasPendingTasks => PendingTasksCount > 0;

        private DateTime? _firstPendingTaskDate;
        public DateTime? FirstPendingTaskDate
        {
            get => _firstPendingTaskDate;
            set
            {
                _firstPendingTaskDate = value;
                RaisePropertyChanged(nameof(FirstPendingTaskDate));
            }
        }


        async Task<bool> SignIn()
        {
            if ((Application.Current as App).SignedInUser?.UserID != null)
                return true;

            await (Application.Current as App).SignInUser();
            if ((Application.Current as App).SignedInUser?.UserID != null)
                return true;
            else
                return false;
        }

        public DelegateCommand SignInCommand { get; }
        public string SignInUser { get; set; } = CallCRM_Maui.Properties.Resource.SignInMenuHeader;// "Sign In";



        // === ADD: Streaming performance helpers ===
        private static readonly HttpClient _http = new HttpClient
        {
            Timeout = Timeout.InfiniteTimeSpan // per-call CTS will control budgets
        };

        private readonly Debouncer _uiStreamDebounce = new Debouncer(TimeSpan.FromMilliseconds(20));
        private readonly StringBuilder _streamBuffer = new StringBuilder(2048);

        private const int MaxDisplayedChars = 8000;  // cap UI-bound text
        private readonly StringBuilder _liveAnswerStore = new StringBuilder(MaxDisplayedChars);

        // Fast vs final model (live = smaller for latency)
        private string _liveModel = "qwen2.5:3b-instruct";
        private string _finalModel = "qwen2.5:7b";

        // === END add ===

        private int _loadedCount = 0;
        private async Task SoftPhone_OnLoaded(object sender, EventArgs e)
        {

            try
            {
                if (SIPPhone == null)
                {
                    App.KeepLogFile("[SoftPhone] SIP engine not initialized yet.");

                    return;
                }
                //SIPPhone.CallAnswered += SIPPhone_CallAnswered;
                //SIPPhone.CallEnded += SIPPhone_CallEnded;
                //(App.Current as App).SIPPhone.CallEnded += SIPPhone_CallEndedCleanup;

                SIPPhone.MediaActive += OnMediaActive;

                App.KeepLogFile($"[WINDOW] LOADED " + $"Hash={GetHashCode()}");

                App.SoftPhoneMessage += App_OnSoftPhoneMessage;

                if (string.IsNullOrEmpty(Caller) && this.IncommingCall == null)
                {

                    //m_tabCtrl.SelectedIndex = 1;


                    Outgoing = true;

                }
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DialPadVisibility)));
                //MessageBox.Show(SignInUser);

                RefreshDialPad();

                if (!String.IsNullOrWhiteSpace(Caller))
                {



                    if (CallerData == null || CallerData.CallerPhoneNumber != Caller)
                    {
                        if (App.CallerIDPlugin != null)
                        {
                            CallerData = await App.CallerIDPlugin.GetCallerID(Caller);
                            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerExtraInfo)));
                            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerLink)));
                        }
                    }


                }
                //else
                //phoneTab.Visibility = Visibility.Collapsed;


                BookingFields = new ObservableCollection<BookingFieldVm>
                    {
                        new BookingFieldVm { Label = "Ημερομηνία",      Value = "" },
                        new BookingFieldVm { Label = "Ώρα",             Value = "" },
                        new BookingFieldVm { Label = "Τύπος Ελέγχου",   Value = "" },
                        new BookingFieldVm { Label = "Πινακίδα",        Value = "" },
                        new BookingFieldVm { Label = "Τύπος Οχήματος",  Value = "" },
                        new BookingFieldVm { Label = "Μάρκα",           Value = "" },
                        new BookingFieldVm { Label = "Όνομα",           Value = "" }
                    };







                (Application.Current as App).SignedInUserChanged += SoftPhone_SignedInUserChanged;
                //MessageBox.Show("this is life");


                //try
                //{

                //    _kteoDomain = KteoDomainLoader.Load(SipClientSettings.Current.ProductsXmlSasUrl, SipClientSettings.Current.DomainSasUrl);

                //    BuildAcronymMapFromDomain(_kteoDomain);

                //}
                //catch (Exception error)
                //{
                //    (Application.Current as App).KeepLogFile($"[SoftPhone] Error loading KTEO domain: {error}");

                //}

                // example: keep URL in settings (SAS or local path)

                //_dateLexicon = DateLexicon.Load(SipClientSettings.Current.DateNormUrl, Canonicalize);


                calendarId = SipClientSettings.Current.CalendarID;




                _loadedCount++;

                App.KeepLogFile($"[SoftPhone] OnLoaded hit #{_loadedCount} for instance={GetHashCode()}");





                //var cfg = AiConfig.Load();
                AzureAIConfig.Load("https://asfameazure.blob.core.windows.net/applications/CallCRM/ai.xml");

                //var nlu = new AzureBookingNLU(AzureAIConfig.Endpoint, AzureAIConfig.ApiKey, AzureAIConfig.DeploymentName, AzureAIConfig.ApiVersion);



                //_bookingOrchestrator = new BookingOrchestrator(nlu, (App.Current as App)._kteoDomain, bookingCtx);
                //_bookingOrchestrator.BookingConfirmed += BookingOrchestrator_BookingConfirmed;

                EnsureOrchestrator();

                App.KeepLogFile($"[SUBSCRIBE] orchestrator={_bookingOrchestrator.GetHashCode()}");
                //            _ = _bookingOrchestrator?.FeedSentenceAsync("system", "ping");



                //// Bind UI actions
                //_bookingOrchestrator.ShowFirstAvailableSlot += () =>
                //  Dispatcher.BeginInvoke(new Action(ShowCalendarFirstAvailable), System.Windows.Threading.DispatcherPriority.Render);


                _bookingOrchestrator.ShowFirstAvailableSlot += (start, bookedSlots) =>
                {
                    try
                    {
                        App.KeepLogFile($"[UI EVENT RECEIVED] {start:yyyy-MM-dd HH:mm}");

                        Dispatcher.DispatchAsync(new Action(() =>
                        {
                            App.KeepLogFile($"[UI EVENT UI THREAD] {start:yyyy-MM-dd HH:mm}");

                            var today = DateTime.Today;

                            string dayText =
                            start.Date == today ? Properties.Resource.TodayText :
                            start.Date == today.AddDays(1) ? Properties.Resource.TomorrowText :
                            start.Date == today.AddDays(2) ? Properties.Resource.DayAfterTomorrowText :
                            start.ToString("ddd");


                            AssistantText = $"{Properties.Resource.FirstAvailableSlotText} {dayText} {start:dd MMMM yyyy HH:mm} - {Properties.Resource.BookingText} {bookedSlots}";
                            App.KeepLogFile("[ASSISTANT TEXT] " + AssistantText);
                            App.KeepLogFile($"bookingCtx={bookingCtx.GetHashCode()}");

                            bookingCtx.SetProposal(start);
                            App.KeepLogFile("[AFTER SETPROPOSAL]");

                            //UpdateUIFromBookingCtx();
                            App.KeepLogFile("[AFTER UPDATEUI]");

                            CalendarOverlay.ShowPrimary(start, CallingTask, Contact, CallerData);
                            App.KeepLogFile("[AFTER CALENDAR]");
                        }));

                    }
                    catch (Exception ex)
                    {
                        App.KeepLogFile($"[UI EVENT ERROR] {ex}");

                    }
                };




                _bookingOrchestrator.ProposedStart += (start) =>
                {
                    App.KeepLogFile("[SHOW SLOT EVENT]");
                    Dispatcher.DispatchAsync(new Action(() =>
                    {
                        CalendarOverlay.ShowPrimary(start);
                    }));
                };




                _bookingOrchestrator.OnNLUUpdate += (nluResult) =>
                {


                    // 1) Merge LLM entities
                    if (!string.IsNullOrEmpty(nluResult.entities?.vehicle_plate))
                        bookingCtx.VehiclePlate = nluResult.entities.vehicle_plate;

                    if (!string.IsNullOrEmpty(nluResult.entities?.vehicle_make))
                        bookingCtx.VehicleMake = nluResult.entities.vehicle_make;

                    if (!string.IsNullOrEmpty(nluResult.entities?.vehicle_type))
                        bookingCtx.VehicleType = nluResult.entities.vehicle_type;

                    if (!string.IsNullOrEmpty(nluResult.entities?.customer_name))
                        bookingCtx.CustomerName = nluResult.entities.customer_name;

                    if (!string.IsNullOrEmpty(nluResult.entities?.inspection_type))
                        bookingCtx.InspectionType = nluResult.entities.inspection_type;

                    // 2) Merge LLM time
                    // --- SAFE TIME MERGE FROM NLU ----------------------------------

                    var iso = nluResult.requested_time?.iso_start;

                    if (!string.IsNullOrEmpty(iso))
                    {
                        if (DateTime.TryParse(iso, out var dt))
                        {
                            int.TryParse(SipClientSettings.Current.TimeSlot, out var minutes);
                            var minAllowed = DateTime.Now.AddMinutes(minutes); // business rule
                            if (dt > minAllowed)
                            {
                                // Only assign if:
                                // - no previous date/time OR
                                // - the speaker is agent (agent overrides)
                                bool shouldAssign =
                                    string.IsNullOrEmpty(bookingCtx.AppointmentDate) ||
                                    string.IsNullOrEmpty(bookingCtx.AppointmentTime) ||
                                    nluResult.speaker == "agent";

                                if (shouldAssign)
                                {
                                    bookingCtx.AppointmentDate = dt.ToString("yyyy-MM-dd");
                                    bookingCtx.AppointmentTime = dt.ToString("HH:mm");
                                }
                            }
                            else
                            {

                                App.KeepLogFile("[NLU] iso_start ignored (too soon / invalid).");
                            }
                        }
                    }



                    // 4) Finally, refresh the live checklist in the UI panel
                    //Dispatcher.BeginInvoke(new Action(UpdateAgentProposalFromContext));

                    Dispatcher.DispatchAsync(new Action(() =>
                    {
                        UpdateAgentProposalFromContext();
                        RefreshCoach();                 // 👈 ADD THIS

                    }));

                };


                bookingCtx.PropertyChanged -= BookingCtx_PropertyChanged;
                bookingCtx.PropertyChanged += BookingCtx_PropertyChanged;

                // ✅ SUBSCRIBE TO SIP EVENTS (very important)
                //(App.Current as App).SIPPhone.CallAnswered += call =>
                //{
                //    CallIsActive = true;
                //    //       (App.Current as App).SIPPhone.SetAudioDevices(SipClientSettings.Current.AudioInDeviceIndex, SipClientSettings.Current.AudioOutDeviceIndex);
                //    StartMediaStream();
                //};

                //(App.Current as App).SIPPhone.MediaActive += call =>
                //{
                //    CallIsActive = true;
                //    StartMediaStream();
                //};

                //(App.Current as App).SIPPhone.CallEnded += SIPPhone_CallEndedCleanup;
                //    =>
                //{
                //    //EndOfMediaStream();
                //    App.KeepLogFile("CALL ENDED EVENT");
                //    SafeEndMediaStream();
                //    CallIsActive = false;
                //};



                Dispatcher.DispatchAsync(new Action(RefreshCoach));



            }
            catch (Exception ex)
            {
                App.KeepLogFile($"[SoftPhone_OnLoaded ERROR] {ex}");
                throw;
            }
        }


        //int.TryParse(SipClientSettings.Current.TimeSlot, out int timeSlot);
        //var dialog = new BookingConfirmDialog(DateTime.Now, timeSlot);
        //    if (dialog.ShowDialog() == true)
        //    {
        //        DateTime selectedDateTime = dialog.SelectedDateTime;
        //        // Use the selected date and time as needed
        //    }

        private async void BookingOrchestrator_BookingConfirmed(DateTime bookingDate, bool confirmed)
        {

            App.KeepLogFile($"[BOOKINGCONFIRMED HANDLER ENTER] bookingDate={bookingDate}");



            string identity = CallingTask?.Identity;
            string eventId = string.Empty;
            bool result = false;
            DateTime actualDate = DateTime.MinValue;
            if (confirmed)
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    try
                    {
                        App.KeepLogFile("[BOOKINGCONFIRMED] Before CreateEvent");
                        result = App.CallerIDPlugin?.CreateEvent(bookingDate, ref identity, Contact?.Name, CallerData, ref eventId, ref actualDate) ?? false;

                        App.KeepLogFile($"[BOOKINGCONFIRMED] After CreateEvent with result {result}");

                        if (result && string.IsNullOrEmpty(eventId))
                        {
                            //if (MessageBox.Show($"Να δημιουργηθεί το ραντεβού με ημερομηνία {bookingDate.ToString("dddd dd MMMM yyyy HH:mm")}", "Confirm booking", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                            //    result = true;
                            int.TryParse(SipClientSettings.Current.TimeSlot, out int timeSlot);
                            var page = new BookingConfirmPage(DateTime.Now, timeSlot);

                            await Navigation.PushModalAsync(page);

                            // Wait for the user to complete the dialog
                            bool _confirmed = await page.WaitForResultAsync();

                            if (_confirmed)
                            {
                                result = true;
                                bookingDate = page.SelectedDateTime;
                            }
                            else
                            {
                                result = false;
                            }
                            //var dialog = new BookingConfirmPage(DateTime.Now, timeSlot);
                            //if (dialog.ShowDialog() == true)
                            //{
                            //    result = true;
                            //    bookingDate = dialog.SelectedDateTime;
                            //}
                            //else
                            //{
                            //    result = false;
                            //}
                        }
                        if (result)
                        {
                            if (CallingTask != null)
                            {
                                App.KeepLogFile($"[Callingtask in 1] After CreateEvent with result {result}");
                                CallingTask.SetPropertyValue("AppointmentId", eventId);
                                App.KeepLogFile($"[Callingtask in 2] After CreateEvent with result {result}");
                                CallingTask.SetPropertyValue("AppointmentDate", CallerData.TaskDateText);
                                App.KeepLogFile($"[Callingtask in 3] After CreateEvent with result {result}");
                                CallingTask.SetPropertyValue("Plate", CallerData.Identity);
                                App.KeepLogFile($"[Callingtask in 4] After CreateEvent with result {result}");
                                CallingTask.SetPropertyValue("InspectionType", CallerData.Type);
                                App.KeepLogFile($"[Callingtask in 5] After CreateEvent with result {result}");

                                //CallingTask.CallUID = IncommingCall.CallID ?? "";

                                App.database.CallerTask.AddOrUpdate(CallingTask);
                                App.KeepLogFile($"[Callingtask in 6] After CreateEvent with result {result}");
                                App.database.SaveChanges();
                                App.KeepLogFile($"[Callingtask in 7] After CreateEvent with result {result}");

                            }
                            if (IncommingCall != null)
                            {
                                App.KeepLogFile($"[IncommingCall != null] After CreateEvent with result {result}");
                                IncommingCall.CallEntity.Notes +=
                                    Environment.NewLine +
                                    CallerData?.Description +
                                    Environment.NewLine +
                                    CallerData?.Identity +
                                    Environment.NewLine +
                                    CallerData?.TaskDateText +
                                    Environment.NewLine +
                                    CallerData?.Type;
                                App.database.CallSet.AddOrUpdate(IncommingCall.CallEntity);
                                App.database.SaveChanges();
                                App.KeepLogFile($"[IncommingCall != null SAVED] saved notes {result}");
                            }


                        }
                    }
                    catch (Exception ex)
                    {
                        App.KeepLogFile($"Booking confirmation error: {ex}");
                    }
                });

                if (result)
                {
                    try
                    {
                        App.KeepLogFile($"[BOOKINGCONFIRMED] TentativeEvents is empty, creating new event");
                        await TaskManager.Current.CreateCalendarBookingAsync(bookingDate, identity, Contact, CallingTask, eventId);
                        App.KeepLogFile($"[BOOKINGCONFIRMED CREATED] TentativeEvents is empty, creating new event");

                    }
                    catch (Exception ex)
                    {

                        App.KeepLogFile($"[BOOKINGCONFIRMED ERROR] TentativeEvents is empty, creating new event: {ex}");
                    }
                }
            }

        }




        //private async void BookingOrchestrator_BookingConfirmed(DateTime bookingDate, bool confirmed)
        //{

        //    App.KeepLogFile($"[BOOKINGCONFIRMED HANDLER ENTER] bookingDate={bookingDate}");

        //    DateTime _bookingDate = bookingDate;

        //    string identity = CallingTask?.Identity;
        //    string eventId = string.Empty;
        //    bool result = false;
        //    DateTime actualDate = DateTime.MinValue;
        //    if (confirmed)
        //    {
        //        await Dispatcher.InvokeAsync(() =>
        //        {
        //            try
        //            {
        //                App.KeepLogFile("[BOOKINGCONFIRMED] Before CreateEvent");
        //                result = App.CallerIDPlugin?.CreateEvent(this, _bookingDate, ref identity, Contact?.Name, CallerData, ref eventId, ref actualDate) ?? false;

        //                App.KeepLogFile($"[BOOKINGCONFIRMED] After CreateEvent with result {result}");

        //                if (result && string.IsNullOrEmpty(eventId))
        //                {
        //                    //if (MessageBox.Show($"Να δημιουργηθεί το ραντεβού με ημερομηνία {bookingDate.ToString("dddd dd MMMM yyyy HH:mm")}", "Confirm booking", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
        //                    //    result = true;
        //                    int.TryParse(SipClientSettings.Current.TimeSlot, out int timeSlot);
        //                    var dialog = new BookingConfirmDialog(DateTime.Now, timeSlot);
        //                    if (dialog.ShowDialog() == true)
        //                    {
        //                        result = true;
        //                        _bookingDate = dialog.SelectedDateTime;
        //                    }
        //                    else
        //                    {
        //                        result = false;
        //                        //foreach (var tentative in TentativeEvents)
        //                        //{
        //                        //    await TaskManager.Current.DeleteTentativeHoldAsync(tentative.Value);
        //                        //}
        //                        //TentativeEvents.Clear();
        //                    }
        //                }
        //                if (result)
        //                {
        //                    if (CallingTask != null)
        //                    {
        //                        App.KeepLogFile($"[Callingtask in 1] After CreateEvent with result {result}");
        //                        CallingTask.SetPropertyValue("AppointmentId", eventId);
        //                        App.KeepLogFile($"[Callingtask in 2] After CreateEvent with result {result}");
        //                        CallingTask.SetPropertyValue("AppointmentDate", CallerData.TaskDateText);
        //                        App.KeepLogFile($"[Callingtask in 3] After CreateEvent with result {result}");
        //                        CallingTask.SetPropertyValue("Plate", CallerData.Identity);
        //                        App.KeepLogFile($"[Callingtask in 4] After CreateEvent with result {result}");
        //                        CallingTask.SetPropertyValue("InspectionType", CallerData.Type);
        //                        App.KeepLogFile($"[Callingtask in 5] After CreateEvent with result {result}");

        //                        //CallingTask.CallUID = IncommingCall.CallID ?? "";

        //                        App.database.CallerTask.AddOrUpdate(CallingTask);
        //                        App.KeepLogFile($"[Callingtask in 6] After CreateEvent with result {result}");
        //                        App.database.SaveChanges();
        //                        App.KeepLogFile($"[Callingtask in 7] After CreateEvent with result {result}");

        //                    }
        //                    if (IncommingCall != null)
        //                    {
        //                        App.KeepLogFile($"[IncommingCall != null] After CreateEvent with result {result}");
        //                        IncommingCall.CallEntity.Notes +=
        //                            Environment.NewLine +
        //                            CallerData?.Description +
        //                            Environment.NewLine +
        //                            CallerData?.Identity +
        //                            Environment.NewLine +
        //                            CallerData?.TaskDateText +
        //                            Environment.NewLine +
        //                            CallerData?.Type;
        //                        App.database.CallSet.AddOrUpdate(IncommingCall.CallEntity);
        //                        App.database.SaveChanges();
        //                        App.KeepLogFile($"[IncommingCall != null SAVED] saved notes {result}");
        //                    }


        //                }
        //            }
        //            catch (Exception ex)
        //            {
        //                App.KeepLogFile($"Booking confirmation error: {ex}");
        //            }
        //        });
        //        if (!result)
        //        {
        //            foreach (var tentative in TentativeEvents)
        //            {
        //                await TaskManager.Current.DeleteTentativeHoldAsync(tentative.Value);
        //            }
        //            TentativeEvents.Clear();
        //        }

        //        (App.Current as App).KeepLogFile($"TentativeEvents count : {TentativeEvents.Count}");

        //        if (result)
        //        {
        //            if (TentativeEvents.Count == 0)
        //            {
        //                try
        //                {
        //                    (App.Current as App).KeepLogFile($"[BOOKINGCONFIRMED] TentativeEvents is empty, creating new event");
        //                    await TaskManager.Current.CreateCalendarBookingAsync(_bookingDate, identity, Contact, CallingTask, eventId);
        //                    (App.Current as App).KeepLogFile($"[BOOKINGCONFIRMED CREATED] TentativeEvents is empty, creating new event");

        //                }
        //                catch (Exception ex)
        //                {

        //                    (App.Current as App).KeepLogFile($"[BOOKINGCONFIRMED ERROR] TentativeEvents is empty, creating new event: {ex}");
        //                }
        //            }
        //            else
        //            {
        //                (App.Current as App).KeepLogFile($"[BOOKINGCONFIRMED] TentativeEvents has {TentativeEvents.Count} items, processing...");
        //                bool eventProperlyChangedStatus = false;
        //                foreach (var tentative in TentativeEvents)
        //                {
        //                    (App.Current as App).KeepLogFile($"[IN FORAEACH] Tentative has BOOKING AT {tentative.Key} - {tentative.Value}");
        //                    if (tentative.Key == _bookingDate)
        //                    {
        //                        try
        //                        {
        //                            (App.Current as App).KeepLogFile($"[BOOKINGCONFIRMED] TentativeEvents ChangeEventStatusAsync for {tentative.Key}");
        //                            await TaskManager.Current.ChangeEventStatusAsync(tentative.Value, Microsoft.Graph.Models.FreeBusyStatus.Busy);
        //                            eventProperlyChangedStatus = true;
        //                            continue;

        //                        }
        //                        catch (Exception ex)
        //                        {
        //                            (App.Current as App).KeepLogFile($"[BOOKINGCONFIRMED ERROR] TentativeEvents ChangeEventStatusAsync: {ex}");
        //                        }
        //                    }
        //                    await TaskManager.Current.DeleteTentativeHoldAsync(tentative.Value);
        //                }
        //                if (!eventProperlyChangedStatus)
        //                {
        //                    (App.Current as App).KeepLogFile($"[BOOKINGCONFIRMED from eventProperlyChangedStatus] creating new event {eventProperlyChangedStatus}");
        //                    try
        //                    {
        //                        await TaskManager.Current.CreateCalendarBookingAsync(_bookingDate, identity, Contact, CallingTask, eventId);
        //                    }
        //                    catch (Exception ex)
        //                    {
        //                        (App.Current as App).KeepLogFile($"[BOOKINGCONFIRMED from eventProperlyChangedStatus] exception {ex}");


        //                    }
        //                    (App.Current as App).KeepLogFile($"[BOOKINGCONFIRMED CREATED from eventProperlyChangedStatus] ");
        //                }
        //            }

        //            TentativeEvents.Clear();
        //            //(App.Current as App).KeepLogFile("[BOOKINGCONFIRMED] Before CreateCalendarBookingAsync");
        //            //await TaskManager.Current.CreateCalendarBookingAsync(bookingDate, identity, Contact, CallingTask, eventId);


        //        }
        //        else
        //        {
        //            foreach (var tentative in TentativeEvents)
        //            {
        //                (App.Current as App).KeepLogFile($"[IN FORAEACH] Tentative has BOOKING AT {tentative.Key} - {tentative.Value}");
        //                await TaskManager.Current.DeleteTentativeHoldAsync(tentative.Value);
        //            }
        //            TentativeEvents.Clear();
        //        }
        //    }
        //    else
        //    {
        //        try
        //        {
        //            (App.Current as App).KeepLogFile($"[BEFORE CREATE CreateTentativeHoldAsync] for {_bookingDate} - {identity} - {Contact} - {CallingTask} - {eventId}");
        //            var res_value = await TaskManager.Current.CreateTentativeHoldAsync(_bookingDate, identity, Contact, CallingTask, eventId);
        //            (App.Current as App).KeepLogFile($"CreateTentativeHoldAsync result = {res_value} bookingdate = {_bookingDate}");
        //            TentativeEvents[_bookingDate] = res_value;
        //            (App.Current as App).KeepLogFile($"TentativeEvents count : {TentativeEvents.Count}");

        //        }
        //        catch (Exception exc)
        //        {
        //            (App.Current as App).KeepLogFile($"CreateTentativeHoldAsync error: {exc}");


        //        }
        //    }
        //}

        //public Dictionary<DateTime, string> TentativeEvents = new Dictionary<DateTime, string>();



        private ILlmStreamer _streamer;

        private void SIPPhone_CallEndedCleanup(ICall call)
        {

            HandleCallEnded(call);
            return;

            if (call == null || SipCall == null)
                return;

            if (call.CallID != SipCall.CallID)
                return;

            App.KeepLogFile($"[CALL ENDED] Starting post-call processing: {call.CallID}");

            CallIsActive = false;

            // This starts EndOfMediaStream(),
            // which eventually executes RunSummaryAsync().
            SafeEndMediaStream();

            // Keep customer and booking information visible.
            // Do not clear SipCall here.
            // Do not reset the screen here.
        }

        //private void SIPPhone_CallEndedCleanup(ICall call)
        //{
        //    if (call == null || SipCall == null)
        //        return;

        //    if (call.CallID != SipCall.CallID)
        //        return;

        //    App.KeepLogFile($"[CALL ENDED CLEANUP] CallID={call.CallID}");

        //    CallIsActive = false;

        //    // Stop audio and start post-call processing.
        //    SafeEndMediaStream();

        //    // Do not clear SipCall or customer information here.
        //    // They are still required by RunSummaryAsync().
        //}


        //private void SIPPhone_CallEndedCleanup(ICall call)
        //{
        //    App.KeepLogFile($"[CALL ENDED CLEANUP EVENT] callId={call?.CallID} localSipCall={SipCall?.CallID}");
        //    if (call.CallID == SipCall.CallID)
        //    {
        //        VisibleButtonsOnCall(false);
        //        SafeEndMediaStream();
        //        CallIsActive = false;
        //        SipCall = null;
        //        //IncommingCall = null;
        //    }

        //}

        private void RefreshDialPad()
        {
            //m_phoneKeyboard.IsVisible = IncommingCall == null && CallingTask == null;
            m_phoneKeyboard.IsVisible = true;

        }





        private readonly Debouncer _bookingDebounce = new Debouncer(TimeSpan.FromMilliseconds(200));

        private void BookingCtx_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            _bookingDebounce.Run(() =>
            {
                //Dispatcher.BeginInvoke(new Action(UpdateAgentProposalFromContext));

                MainThread.BeginInvokeOnMainThread(new Action(() =>
                {
                    UpdateAgentProposalFromContext();
                    RefreshCoach();                       // 👈 ADD THIS
                }));

                return Task.CompletedTask;
            });
        }

        //private void RefreshCoach()
        //{
        //    var (missing, suggestion) = BookingCoachEngine.Evaluate(bookingCtx);

        //    CoachMissing = (missing ?? new List<BookingSlot>())
        //        .Select(m => m.ToString())
        //        .ToList();

        //    CoachNext = suggestion?.NextPrompt ?? "Όλα έτοιμα – μπορείτε να προχωρήσετε σε επιβεβαίωση.";
        //    CoachReason = suggestion?.Reason ?? string.Empty;

        //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoachMissing)));
        //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoachNext)));
        //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoachReason)));
        //}
        private void RefreshCoach()
        {
            var (missing, suggestion) = BookingCoachEngine.Evaluate(bookingCtx);

            CoachMissing.Clear();
            foreach (var m in (missing ?? new List<BookingSlot>()))
                CoachMissing.Add(m.ToString());

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoachMissing)));


            if (bookingCtx.IsBooking)
            {
                CoachReason = "Booking in progress: confirm date/time";
            }


            CoachNext = suggestion?.NextPrompt
                          ?? "Όλα έτοιμα – μπορείτε να προχωρήσετε σε επιβεβαίωση.";

            CoachReason = suggestion?.Reason ?? "";

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoachNext)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoachReason)));

        }

        private void UpdateAgentProposalFromContext()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("📝 AI Booking Summary");
            sb.AppendLine();

            AddField(sb, "Vehicle plate", bookingCtx.VehiclePlate);
            AddField(sb, "Vehicle make", bookingCtx.VehicleMake);
            AddField(sb, "Vehicle type", bookingCtx.VehicleType);
            AddField(sb, "Customer name", bookingCtx.CustomerName);
            AddField(sb, "Inspection type", bookingCtx.InspectionType);
            AddField(sb, "Appointment date", bookingCtx.AppointmentDate);
            AddField(sb, "Appointment time", bookingCtx.AppointmentTime);

            agentProposal = sb.ToString();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(agentProposal)));
        }

        private void AddField(System.Text.StringBuilder sb, string label, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                sb.AppendLine($"❗ **{label}:** _missing_");
            else
                sb.AppendLine($"✔ **{label}:** {value}");
        }




        private void SoftPhone_Closed()
        {
            App.KeepLogFile("SOFTPHONE_CLOSED");
            (Application.Current as App).SignedInUserChanged -= SoftPhone_SignedInUserChanged;
            SIPPhone.CallAnswered -= SIPPhone_CallAnswered;
            SIPPhone.CallEnded -= SIPPhone_CallEnded;
            SIPPhone.MediaActive -= OnMediaActive;
            SIPPhone.CallEnded -= SIPPhone_CallEndedCleanup;


            //NotifyIconViewModel._softPhone = null;
            if ((App.Current as App).CurrentSoftPhone == this)
                (App.Current as App).CurrentSoftPhone = null;

            App.KeepLogFile("[SoftPhone] Closed instance=" + this.GetHashCode() + " ****************");
            //(App.Current as App).OpenNextQueuedCall();

        }


        private void SoftPhone_SignedInUserChanged(Controllers.SignedInUserData user)
        {

            if ((Application.Current as App).SignedInUser?.UserID != null)
            {
                SignInUser = (Application.Current as App).SignedInUser.UserName;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));
            }
            else
            {
                SignInUser = CallCRM_Maui.Properties.Resource.SignInMenuHeader;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));

            }
        }

        bool Outgoing { get; set; } = false;
        public SoftPhone(CallerTask callingTask, CallingPerson contact, ICall call = null) : this()
        {


            //            (App.Current as App).KeepLogFile("Listeners at constractor SoftPhone(CallerTask callingTask, CallingPerson contact, ICall call = null) : this() : " + Debug.Listeners.Count);
            Outgoing = true;
            bool save = false;
            Caller = callingTask.Phone;
            string callID = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(callingTask.TaskUID))
            {
                callingTask.TaskUID = callID;
                App.database.CallerTask.AddOrUpdate(callingTask);
                save = true;
            }
            else
                callID = callingTask.TaskUID;

            SipCall = call;
            if (call != null)
                call.CallAudioMediaStream = this;




            ExtraProperties = new List<PropertyVM>();
            ExtraProperties.Add(new PropertyVM() { Name = CallCRM_Maui.Properties.Resource.VehicleType, Value = callingTask.Description });
            ExtraProperties.Add(new PropertyVM() { Name = CallCRM_Maui.Properties.Resource.KTEODate, Value = callingTask.TaskDateText });
            ExtraProperties.Add(new PropertyVM() { Name = CallCRM_Maui.Properties.Resource.InspectionType, Value = callingTask.Type });
            ExtraProperties.Add(new PropertyVM() { Name = CallCRM_Maui.Properties.Resource.NumberPlate, Value = callingTask.Identity });

            ExtraProperties.AddRange(callingTask.PropertiesEx.Select(x => new PropertyVM() { Name = x.Key, Value = x.Value.ToString() }).ToList());


            var callEntity = App.database.CallSet.Where(x => x.CallUID == callID).FirstOrDefault();
            if (callEntity == null)
            {
                callEntity = new CallerIDEntities.Call() { CallingNumber = Caller, CallUID = Guid.NewGuid().ToString("N"), PjSipCallId = call?.CallID, CallDate = DateTime.Now };
                if (SipClientSettings.Current.SaveAllCalls == true)
                {

                    var CurrentCaller = (from PhoneNumber in App.database.PhoneNumberSet
                                         where PhoneNumber.Number == Caller
                                         select PhoneNumber.CallingPerson).FirstOrDefault();

                    callEntity.CallingPerson = contact;
                    App.database.CallSet.Add(callEntity);
                    save = true;
                }

            }

            if (save)
                App.database.SaveChanges();

            IncommingCall = new IncomingCallEntry() { CallerId = Caller, CallingTimestab = DateTime.Now.ToString(), CallID = callEntity.CallUID, CallEntity = callEntity };
            CallingTask = callingTask;
            Contact = contact;
            CallNumbers = contact.PhoneNumbers.Where(x => !string.IsNullOrWhiteSpace(x.Number)).Select(x => x.Number).ToList();

            if (!CallNumbers.Contains(callingTask.Phone) && !string.IsNullOrWhiteSpace(callingTask.Phone))
                CallNumbers.Add(callingTask.Phone);

            if (!CallNumbers.Contains(callingTask.MobilePhone) && !string.IsNullOrWhiteSpace(callingTask.MobilePhone))
                CallNumbers.Add(callingTask.MobilePhone);

            if (!CallNumbers.Contains(callingTask.ExtraPhone) && !string.IsNullOrWhiteSpace(callingTask.ExtraPhone))
                CallNumbers.Add(callingTask.ExtraPhone);
#if DEBUG
            CallNumbers.Add("2104121504");
#endif

            if (CallNumbers.Count > 0)
                Caller = CallNumbers.FirstOrDefault();
            CurrentCaller = contact;

            CallerName = contact?.Name;

            if (SipCall == null)
            {
                CallVisibility = true;
                AnswerVisibility = false;
            }
            else
            {
                CallNumbers.Clear();
                Caller = SipCall.CallNumber;
                CallVisibility = false;
                AnswerVisibility = true;

            }


            _ListOfCalls = null;
            _ListOfCalls = new ObservableCollection<CallViewModel>(CurrentCaller.Calls
                    .Where(x =>
                        !string.IsNullOrWhiteSpace(x.Notes) ||
                        !string.IsNullOrWhiteSpace(x.SpeechRecognitionSummary))
                    .OrderByDescending(x => x.CallDate)
                    .Select(x => new CallViewModel(x)));


            //if (!ListOfCalls.Any(x => x.Call.CallUID == callID))
            //    _ListOfCalls.Add(new CallViewModel(callEntity));


            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListOfCalls)));

            //phoneTab.Visibility = Visibility.Collapsed;

            //this.Closing += SoftPhone_Closing;

        }


        private BookingContext _bookingCtx = new BookingContext();

        public BookingContext bookingCtx
        {
            get => _bookingCtx;
            set
            {
                if (ReferenceEquals(_bookingCtx, value)) return;

                if (_bookingCtx != null)
                    _bookingCtx.PropertyChanged -= BookingCtx_PropertyChanged;

                _bookingCtx = value;

                if (_bookingCtx != null)
                    _bookingCtx.PropertyChanged += BookingCtx_PropertyChanged;

                //Dispatcher.BeginInvoke(new Action(UpdateAgentProposalFromContext));

                MainThread.BeginInvokeOnMainThread(new Action(() =>
                {
                    UpdateAgentProposalFromContext();
                    RefreshCoach();                       // 👈 ADD THIS
                }));

            }
        }


        public string agentProposal { get; set; } = "";


        private void SipCall_OnAiChatResponse(string proposeText, bool isCompleted)
        {
            // FINAL path only: prepend the rebuilt checklist once.
            if (!isCompleted)
            {
                // Ignore non-final here; partials go via SipCall_OnAiChatResponse_ThrottledAppend
                return;
            }

            var finalText = proposeText ?? string.Empty;

            // Rebuild checklist once at the end, then prepend it.
            UpdateAgentProposalFromContext(); // sets agentProposal to the checklist
            agentProposal = finalText + Environment.NewLine + Environment.NewLine + agentProposal;

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(agentProposal)));
        }




        //private void SipCall_OnAiChatResponse(string proposeText, bool isCompleted)
        //{
        //    //Console.WriteLine($"$$$$$$$$$$$ porpseText = {proposeText}");
        //    //agentProposal = proposeText;
        //    //this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(agentProposal)));

        //    var previous = proposeText ?? string.Empty;
        //    UpdateAgentProposalFromContext(); // will set agentProposal to the checklist
        //    agentProposal = previous + Environment.NewLine + Environment.NewLine + agentProposal;
        //    this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(agentProposal)));

        //}

        public SoftPhone(ICall transferCall) : this()
        {
            //MessageBox.Show("SoftPhone TransferCall Constructor");

            App.KeepLogFile("Listeners at constractor SoftPhone(ICall transferCall) : this() : " + Trace.Listeners.Count);
            TransferCall = transferCall;
            string sipServer = SipClientSettings.Current.SipServer;
            var sipServerParts = SipClientSettings.Current.SipServer.Split(':');
            TransferCallVisibility = true;


            EndOfCallVisibility = true;
            CallVisibility = false;
            AnswerVisibility = false;

        }

        private async void SoftPhone_Closing(object sender, CancelEventArgs e)
        {

            if (Outgoing && CallIsActive)
            {
                HangUp();
            }

            if (CallingTask != null && this.IncommingCall?.Αnswered == true && string.IsNullOrWhiteSpace(this.IncommingCall?.Notes))
            {



                if (CallNumbers.Count > 0)
                {

                    //if (MessageBox.Show(Properties.Resource.MoreNumbersToCall, Properties.Resource.Information, MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    bool answer = await DisplayAlert(Properties.Resource.Information, Properties.Resource.MoreNumbersToCall, "Yes", "No");

                    if (answer)
                    {
                        e.Cancel = true;
                        IncommingCall.Αnswered = false;
                    }
                }
                else
                {
                    if (await DisplayAlert(Properties.Resource.Information, Properties.Resource.CloseWindowWithoutNotes, "Yes", "No") != true)
                    {
                        IncommingCall.Αnswered = false;
                        e.Cancel = true;
                    }
                }
            }
            else
            {

            }

            //if (CallingTask != null && CallNumbers.Count > 0)
            //{
            //    e.Cancel = true;

            //    if (MessageBox.Show("There are more number to be called", "Information", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            //    {
            //        IncommingCall.Αnswered = false;
            //        e.Cancel = false;
            //    }

            //}

        }

        public bool ActionButtonVisibility
        {
            get
            {
                if (EndOfCallVisibility == true)
                    return false;

                return true;
            }

        }
        //public Visibility ActionButtonVisibility
        //{
        //    get
        //    {
        //        if (EndOfCallVisibility == Visibility.Visible)
        //            return Visibility.Collapsed;

        //        return Visibility.Visible;
        //    }

        //}

        private async void AnswerBtn_Click(object sender, EventArgs e)
        {
            //VisibleButtonsOnCall(true);
            //MessageBox.Show("AnswerBtn_Click");

            //AnswerVisibility = Visibility.Collapsed;
            //EndOfCallVisibility = Visibility.Visible;
            //if (IncommingCall != null)
            //    IncommingCall.Αnswered = true;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionButtonCaption)));

            //TransferCallVisibility = Visibility.Visible;


            //SIPPhone.SetAudioDevices(SipClientSettings.Current.AudioInDeviceIndex, SipClientSettings.Current.AudioOutDeviceIndex);

            App.KeepLogFile($"[C#] SetAudioDevices called: in={SipClientSettings.Current.AudioInDeviceIndex} out={SipClientSettings.Current.AudioOutDeviceIndex}");

            //await SIPPhone.Answer(SipCall);
            SIPPhone.AnswerCallFromUI(SipCall.CallID);

            //this is to stop invoke the call answered event to the main window so that it can update the call status in the UI
            //(App.Current as App)?.InvokeCallAnswered(SipCall);
        }


        public PjSipPhone SIPPhone => (Application.Current as App).SIPPhone;


        //PjSipPhone _SIPPhone = null;
        //public PjSipPhone SIPPhone
        //{
        //    get
        //    {

        //        if (_SIPPhone == null)
        //            return (Application.Current as App).SIPPhone;
        //        return _SIPPhone;

        //    }
        //}

        public event PropertyChangedEventHandler PropertyChanged;
        CallingPerson _CurrentCaller = null;
        CallingPerson CurrentCaller { get => _CurrentCaller; set => _CurrentCaller = value; }

        List<string> clients
        { get; set; }

        string _CallerName;
        public string CallerName
        {
            get
            {
                if (string.IsNullOrEmpty(Caller))
                {
                    _CallerName = string.Empty;
                    return _CallerName;
                }

                if (string.IsNullOrEmpty(_CallerName))
                {
                    if (App.database != null)
                    {
                        var phoneNumber = (from PhoneNumber in App.database.PhoneNumberSet
                                           where PhoneNumber.Number == Caller
                                           select PhoneNumber).FirstOrDefault();
                        if (phoneNumber == null)
                            return _CallerName;

                        _CallerName = (from PhoneNumber in App.database.PhoneNumberSet
                                       where PhoneNumber.Number == Caller
                                       select PhoneNumber.CallingPerson.Name).FirstOrDefault();

                        this.Contact = phoneNumber.CallingPerson;

                        if (CurrentCaller == null)
                            CurrentCaller = Contact;
                        LoadEvents();

                        //CurrentCaller = (from PhoneNumber in App.database.PhoneNumberSet
                        //                 where PhoneNumber.Number == Caller
                        //                 select PhoneNumber.CallingPerson).FirstOrDefault();
                    }

                }
                return _CallerName;

            }

            set
            {
                bool loadEvents = false;
                if (_CallerName != value)
                    loadEvents = true; ;
                _CallerName = value;


                if (CurrentCaller != null)
                {
                    CurrentCaller.Name = _CallerName;

                    App.database.CallingPersonSet.AddOrUpdate();

                    App.database.SaveChanges();

                }
                else
                {
                    CurrentCaller = new CallingPerson();
                    CurrentCaller.Name = CallerName;
                    if (!string.IsNullOrWhiteSpace(Caller))
                        CurrentCaller.PhoneNumbers.Add(new PhoneNumber() { Number = Caller });


                    CallerIDEntities.Call call = this.IncommingCall?.CallEntity;
                    call.CallingPerson = CurrentCaller;
                    call.RefreshCallingPerson();
                }
                if (loadEvents)
                    LoadEvents();
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerName)));

            }
        }

        bool eventExists = false;

        private async void LoadEvents()
        {
            //Task.Run(async () =>
            //{
            try
            {

                //var calendar = await (App.Current as App).GetCalendar(this);
                var calendar = await (App.Current as App).GetCalendar();
                calendarId = calendar.Id;
                List<CalendarEvent> events = (await App.GraphClient.Me.Calendars[calendarId].Events.GetAsync(requestConfiguration =>
                {
                    requestConfiguration.QueryParameters.Filter = $"start/dateTime ge '{(DateTime.UtcNow - TimeSpan.FromDays(3)).ToString("yyyy-MM-ddTHH:mm:ss")}' and subject eq '{this.Contact.Name}'";

                })).Value.Select(x => new CalendarEvent(x)).ToList();


                foreach (var m_event in events)
                {

                    //await App.GraphClient.Me.Calendars[calendarId].Events[m_event._event.Id].Extensions.GetAsync();

                    //  await App.GraphClient.Me.Calendars[calendarId].Events[m_event._event.Id].DeleteAsync();
                }

                this.Contact.Events = events;
                MainThread.BeginInvokeOnMainThread(() =>
               {
                   if (events.Count > 0)
                   {
                       this.EventsVisible = true;
                       eventExists = true;
                   }
                   else
                   {
                       this.EventsVisible = false;
                       eventExists = false;
                   }
               });

            }
            catch (Exception error)
            {


            }
            //});
        }

        string _Email;
        public string Email
        {
            get
            {
                if (CurrentCaller != null)
                {
                    if (string.IsNullOrEmpty(_Email))
                        _Email = CurrentCaller.Email;
                }
                return _Email;

            }
            set
            {
                _Email = CurrentCaller.Email = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Email)));
                if (CurrentCaller != null)
                {
                    CurrentCaller.Email = value;
                    App.database.SaveChanges();
                }
            }
        }

        string _Address;
        public string Address
        {
            get
            {
                if (CurrentCaller != null)
                {
                    if (string.IsNullOrEmpty(_Address))
                        _Address = CurrentCaller.Address;
                }
                return _Address;

            }
            set
            {
                _Address = CurrentCaller.Address = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Address)));
                if (CurrentCaller != null)
                {
                    CurrentCaller.Address = value;
                    App.database.SaveChanges();
                }

            }
        }

        string _Company;
        public string Company
        {
            get
            {
                if (CurrentCaller != null)
                {
                    if (string.IsNullOrEmpty(_Company))
                        _Company = CurrentCaller.Company;
                }
                return _Company;

            }
            set
            {
                _Company = CurrentCaller.Company = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Company)));
                if (CurrentCaller != null)
                {
                    CurrentCaller.Company = value;
                    App.database.SaveChanges();
                }

            }
        }


        string _CallID;
        public string CallID
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_CallID))
                    _CallID = IncommingCall?.CallEntity?.CallUID;
                return _CallID;
            }
            set { }
        }


        public string ConnectionString
        {
            get
            {
                SipClientSettings settings = new SipClientSettings();
                string connectionString = string.Format("Server=tcp:{0},1433;Initial Catalog={1};Persist Security Info=False;User ID={2};Password={3};MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;", settings.DataServer + @"\" + settings.DatabaseInstance, settings.Database, settings.user, settings.DatabasePassword);
                return connectionString;
            }
        }


        string _Caller;
        public string Caller
        {
            get => _Caller;

            set
            {
                if (_Caller != value)
                {
                    _Caller = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Caller)));

                }


            }
        }

        private IncomingCallEntry _incommingCall;

        public IncomingCallEntry IncommingCall
        {
            get => _incommingCall;
            set
            {
                _incommingCall = value;

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IncommingCall)));

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionButtonCaption)));
            }
        }

        //public IncomingCallEntry IncommingCall { get; set; }

        bool _AIActive;
        public bool AIActive => true;
        //        public bool AIActive
        //        {
        //            get
        //            {
        //#if _DEBUG
        //                return Visibility.Visible;
        //#endif
        //                //return Visibility.Visible;
        //                if (SipClientSettings.Current.SpeechTime > 0)

        //                    return true;
        //                else
        //                    return false;
        //            }
        //            set
        //            {
        //                _AIActive = value;
        //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AIActive)));
        //            }
        //        }

        private string _assistantText;

        public string AssistantText
        {
            get => _assistantText;
            set
            {
                _assistantText = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AssistantText)));
            }
        }

        private async void ActionBtn_Click(object sender, EventArgs e)
        {
            if (SipCall != null &&
                IncommingCall != null &&
                !IncommingCall.Αnswered)
            {
                AnswerBtn_Click(sender, e);
                return;
            }

            CallBtn_Click(sender, e);
        }

        bool _AnswerVisibility = true;
        //public Visibility AnswerVisibility
        //{
        //    get => _AnswerVisibility;

        //    set
        //    {
        //        _AnswerVisibility = value;
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AnswerVisibility)));
        //    }
        //}

        public bool AnswerVisibility
        {
            get => _AnswerVisibility;
            set
            {
                _AnswerVisibility = value;

                App.KeepLogFile($"AnswerVisibility={value}");
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AnswerVisibility)));

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionButtonCaption)));
            }
        }


        bool _CallVisibility = true;
        public bool CallVisibility
        {
            get => _CallVisibility;
            set
            {
                _CallVisibility = value;

                App.KeepLogFile($"CallVisibility={value}");
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallVisibility)));

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionButtonCaption)));
            }
        }
        //public Visibility CallVisibility
        //{
        //    get => _CallVisibility;

        //    set
        //    {
        //        _CallVisibility = value;
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallVisibility)));
        //    }
        //}



        bool _EndOfCallVisibility = false;
        public bool EndOfCallVisibility
        {
            get => _EndOfCallVisibility;

            set
            {
                if (_EndOfCallVisibility == value)
                    return;

                _EndOfCallVisibility = value;

                RaisePropertyChanged(nameof(EndOfCallVisibility));
                RaisePropertyChanged(nameof(ActionButtonVisibility));
                RaisePropertyChanged(nameof(ActionButtonCaption));
            }
        }
        private double PositionX;

        public double PositionY { get; private set; }

        //public Visibility EndOfCallVisibility
        //{
        //    get => _EndOfCallVisibility;

        //    set
        //    {
        //        _EndOfCallVisibility = value;
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EndOfCallVisibility)));
        //    }
        //}

        //public bool EndOfCallVisibility
        //{
        //    get => _EndOfCallVisibility;

        //    set
        //    {
        //        _EndOfCallVisibility = value;
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EndOfCallVisibility)));
        //    }
        //}

        public bool _TransferCallVisibility = false;

        public bool TransferCallVisibility
        {
            get => _TransferCallVisibility;

            set
            {
                _TransferCallVisibility = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TransferCallVisibility)));
            }
        }

        public List<PropertyVM> ExtraProperties { get; set; } = new List<PropertyVM>() { new PropertyVM() { Name = "Οχημα ", Value = "Φορτηγο ανατρεπόμενο" }, new PropertyVM() { Name = "Διεύθυνση ", Value = "Τσαμαδου 45" }, new PropertyVM() { Name = "Μηχανάκι", Value = "Φορτηγο ανατρεπόμενο" }, new PropertyVM() { Name = "Διεύθυνση ", Value = "Τσαμαδου 45" } };


        private ObservableCollection<CallViewModel> _ListOfCalls = new ObservableCollection<CallViewModel>();
        public ObservableCollection<CallViewModel> ListOfCalls
        {
            get
            {
                if (string.IsNullOrEmpty(Caller))
                {
                    _ListOfCalls.Clear();
                    return _ListOfCalls;
                }
                if (_ListOfCalls == null)
                {
                    if (App.database != null)
                    {
                        if (CallingTask == null)
                        {
                            CurrentCaller = (from PhoneNumber in App.database.PhoneNumberSet
                                             where PhoneNumber.Number == Caller
                                             select PhoneNumber.CallingPerson).FirstOrDefault();
                            if (CurrentCaller != null)
                            {
                                _ListOfCalls = new ObservableCollection<CallViewModel>(CurrentCaller.Calls.ToList().OrderByDescending(x => x.CallDate).Select(x => new CallViewModel(x)));
                            }
                        }
                        else
                        {
                            CurrentCaller = Contact;
                            if (CurrentCaller != null)
                            {
                                _ListOfCalls = new ObservableCollection<CallViewModel>(CurrentCaller.Calls.ToList().OrderByDescending(x => x.CallDate).Select(x => new CallViewModel(x)));
                            }

                        }
                    }

                }
                return _ListOfCalls;
            }
            set
            {
            }

        } //= new ObservableCollection<Call>() { new Call() { CallingNumber = "4122858" }, new Call() };

        private async void EndOfCallBtn_Click(object sender, EventArgs e)
        {
            if (isConsultActive)
            {
                App.KeepLogFile("Cancel transfer via End button");
                CancelWarmTransfer();
                return;
            }

            App.KeepLogFile("[UI END CALL] User requested hangup");

            // Stop the call, but preserve the customer and AI booking UI.
            // Do not call ResetCallUI() here.
            // Do not call VisibleButtonsOnCall(false) here.

            try
            {
                ICall callToEnd = SipCall ?? IncommingCall?.Call;

                if (callToEnd == null)
                {
                    App.KeepLogFile("[UI END CALL] No active SIP call");
                    return;
                }

                // Prevent repeated End button presses.
                EndOfCallVisibility = false;
                TransferCallVisibility = false;

                // Hang up without clearing the call references.
                SIPPhone.Hangup(callToEnd);

                // The SIP CallEnded event will initiate post-call processing.
            }
            catch (Exception ex)
            {
                App.KeepLogFile("[UI END CALL ERROR] " + ex);
            }
        }

        //private async void EndOfCallBtn_Click(object sender, EventArgs e)
        //{


        //    if (isConsultActive)
        //    {

        //        App.KeepLogFile("❌ Cancel transfer via End button");
        //        CancelWarmTransfer();
        //        return;
        //    }
        //    _callLifecycleCompleted = true;

        //    SafeEndMediaStream();

        //    if (Outgoing)
        //    {
        //        await HangUp();
        //        CallVisibility = true;
        //        if (CallingTask != null && CallNumbers.Count > 0)
        //        {
        //            Caller = CallNumbers.FirstOrDefault();
        //            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Caller)));
        //            CallVisibility = true;
        //            AnswerVisibility = false;
        //        }
        //    }
        //    else
        //    {

        //        AnswerVisibility = false;
        //        CallVisibility = true;
        //        SIPPhone.Hangup(IncommingCall.Call);
        //        IncommingCall.Call = null;

        //    }
        //    VisibleButtonsOnCall(false);

        //    //EndOfCallVisibility = Visibility.Collapsed;
        //    //TransferCallVisibility = Visibility.Collapsed;

        //    //(App.Current as App).SIPPhone.CallAnswered -= SIPPhone_CallAnswered;

        //    //endRecord();

        //}

        //private void endRecord()
        //{
        //    //            if (speaker_recorder != null)
        //    //            {
        //    //                try
        //    //                {
        //    //                    mic.stopTransmit(speaker_recorder);
        //    //                    speaker.stopTransmit(speaker_recorder);

        //    //                    //mic_recorder.Dispose();
        //    //                    speaker_recorder.Dispose();

        //    //                    string dirName = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\CallCRM\";
        //    //                    string audioFileName = $"{dirName}{IncommingCall.CallID}.wav";
        //    //                    //var speetchToText = CallSpeetchToText.GetTextFromWavFile(audioFileName);
        //    //                    //if(speetchToText.success)
        //    //                    //{
        //    //                    //    this.IncommingCall.CallEntity.SpeechRecognitionSummary = speetchToText.summary;
        //    //                    //    this.IncommingCall.CallEntity.SpeechRecognitionText = speetchToText.text;
        //    //                    //}
        //    //                    //else
        //    //                    //{
        //    //                    //    this.IncommingCall.CallEntity.SpeechRecognitionSummary = "";
        //    //                    //    this.IncommingCall.CallEntity.SpeechRecognitionText = "";
        //    //                    //}
        //    //                    //System.IO.File.Delete(audioFileName);


        //    //                }
        //    //                catch (Exception ex)
        //    //                {
        //    //#if DEBUG
        //    //                    Console.WriteLine("Error stopping recording: " + ex.Message);
        //    //#endif
        //    //                }
        //    //                mic_recorder = null;
        //    //                speaker_recorder = null;
        //    //            }
        //}

        //protected override void OnLocationChanged(EventArgs e)
        //{
        //    PositionX = Left;
        //    PositionY = Top;
        //    base.OnLocationChanged(e);
        //}

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            //if (!_callLifecycleCompleted)
            //{
            //    e.Cancel = true;

            //    MessageBox.Show(
            //        "the normal operation blocked the closing",
            //        "CallCRM",
            //        MessageBoxButton.OK,
            //        MessageBoxImage.Information);
            //}


        }

        //protected override void OnClosing(CancelEventArgs e)
        //{

        //    (App.Current as App).KeepLogFile($"OnClosing: _callLifecycleCompleted={_callLifecycleCompleted}, " + $"_mediaStreamEnded={_mediaStreamEnded}");
        //    bool wasAnswered = IncommingCall?.Αnswered == true;

        //    if (wasAnswered && !_callLifecycleCompleted)
        //    {
        //        e.Cancel = true;

        //        MessageBox.Show($"It is blocked with wasAnswered = {wasAnswered} and _callLifecycleCompleted = {_callLifecycleCompleted}", "CallCRM", MessageBoxButton.OK, MessageBoxImage.Information);
        //    }



        //    EnsurePersistant(CurrentCaller);

        //    SipClientSettings.Current.PositionX = (int)PositionX;
        //    SipClientSettings.Current.PositionY = (int)PositionY;


        //    App.SoftPhoneMessage -= App_OnSoftPhoneMessage;
        //    (App.Current as App).SIPPhone.CallAnswered -= OnConsultAnswered;
        //    (App.Current as App).SIPPhone.CallEnded -= OnConsultEnded;

        //    if (!_isTransferring)
        //    {
        //        SIPPhone?.Reject(IncommingCall?.Call);
        //        SafeEndMediaStream();
        //        audioLoopCts?.Cancel();

        //    }

        //    //SIPPhone?.Reject(IncommingCall?.Call);
        //    (App.Current as App).CurrentSoftPhone = null;
        //    base.OnClosing(e);
        //}

        //private void SafeHold(ICall call)
        //{
        //    if (call == null)
        //    {
        //        Console.WriteLine("❌ HOLD blocked — call not ready");
        //        return;
        //    }


        //    int callId = call.CallID;

        //    if (callId < 0)
        //    {
        //        Console.WriteLine("❌ HOLD blocked — invalid CallID");
        //        return;
        //    }

        //    int slot = PjWrapperApi.pj_get_call_conf_slot(callId);


        //    if (slot < 0)
        //    {
        //        Console.WriteLine($"❌ HOLD blocked — call not ready (slot={slot})");
        //        return;
        //    }


        //    SafeSip(() =>
        //    {
        //        Console.WriteLine($"⏸️ HOLD call {call.CallID}");
        //        SIPPhone.Hold(call);
        //    });

        //    isMainCallHeld = true;
        //}

        private sealed class CompletedCallData
        {
            public int SipCallId { get; set; }

            public long UiGeneration { get; set; }

            public string CallUid { get; set; }

            public string PhoneNumber { get; set; }

            public string CustomerName { get; set; }

            public string Transcript { get; set; }

            public DateTime StartedAt { get; set; }

            public DateTime EndedAt { get; set; }

            public CallerIDEntities.Call CallEntity { get; set; }

            public CallingPerson Contact { get; set; }

            public CallerTask CallingTask { get; set; }
        }

        private CompletedCallData CaptureCompletedCall(ICall call)
        {
            return new CompletedCallData
            {
                SipCallId = call.CallID,
                UiGeneration =
                    Interlocked.Read(ref _callUiGeneration),

                CallUid = IncommingCall?.CallEntity?.CallUID,
                PhoneNumber = Caller,
                CustomerName = _CallerName,

                Transcript = ConversationText.ToString(),

                StartedAt = startCallTime,
                EndedAt = DateTime.Now,

                CallEntity = IncommingCall?.CallEntity,
                Contact = Contact,
                CallingTask = CallingTask
            };
        }
        private void SIPPhone_CallEnded(ICall call)
        {

            App.KeepLogFile($"[CALL ENDED EVENT] callId={call?.CallID} localSipCall={SipCall?.CallID}");

            if (SipCall == null)
                return;

            if (call.CallID != SipCall.CallID)
                return;

            if (IncommingCall?.Αnswered != true)
            {
                _callLifecycleCompleted = true;
            }


            MainThread.BeginInvokeOnMainThread(() =>
            {

                if (mainCall != null && call.CallID == mainCall.CallID)
                {

                    App.KeepLogFile("❌ MAIN CALL ENDED");
                    mainCall = null;

                    isConsultActive = false;
                    warmTransferActive = false;
                    VisibleButtonsOnCall(false);
                    App.KeepLogFile($"[CALL ENDED EVENT FROM HERE] callId={call?.CallID} ");
                }
                else if (consultCall != null && call.CallID == consultCall.CallID)
                {
                    App.KeepLogFile("❌ CONSULT ENDED");

                    if (_isTransferring)
                    {


                        App.KeepLogFile("⚠️ IGNORE consultCall reset (transfer running)");

                        return;
                    }

                    consultCall = null;
                    VisibleButtonsOnCall(true);

                    // return to main
                    SafeSip(() => SIPPhone.Unhold(mainCall));
                }


            });
        }


        //private void SIPPhone_CallEnded(ICall call)
        //{
        //    if (_isTransferring)
        //    {
        //        Dispatcher.Invoke(() =>
        //        {
        //            DialogResult = true;

        //            // ✅ close BOTH windows safely
        //            Owner?.Close();
        //            Close();
        //        });
        //    }
        //}
        private void App_OnSoftPhoneMessage(Dictionary<string, string> messageDictionary)
        {


            if (!MainThread.IsMainThread)
            {
                MainThread.BeginInvokeOnMainThread(() => App_OnSoftPhoneMessage(messageDictionary));
                return;
            }

            try
            {
                string answer = null;
                messageDictionary.TryGetValue("Answer", out answer);

                string incomingCall = null;
                messageDictionary.TryGetValue("IncomingCall", out incomingCall);

                if (answer == true.ToString())
                {
                    string callId = null;
                    messageDictionary.TryGetValue("CallId", out callId);

                    string number = TestCallingNumber;

                    messageDictionary.TryGetValue("CallId", out callId);

                    if (callId != null)
                    {

                        if (IncommingCall != null)
                        {
                            //IncommingCall.CallEntity.CallUID = callId;

                            IncommingCall.CallEntity.CallingNumber = number;
                            IncommingCall.Αnswered = true;
                        }
                        TransferCallVisibility = true;

                    }
                }


                //if (incomingCall == true.ToString())
                //{
                //    string callId = null;
                //    messageDictionary.TryGetValue("CallId", out callId);

                //    string callingPhone = null;
                //    messageDictionary.TryGetValue("CallingPhone", out callingPhone);


                //    (App.Current as App).OnIncommingCall(callingPhone, callId);

                //}

            }
            catch (Exception error)
            {
            }

        }





        private void OpenDatabase()
        {
            connection.ConnectionString = ConnectionString;
            connection.Open();

        }

        SqlConnection connection = new SqlConnection();
        //private void ListBox_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        //{


        //}



        private async void MenuItem_Edit(object sender, EventArgs e)
        {
            //return;
            if (SelectedCall == null)
            {
                return;
            }
            //int index = NotesForCaller.SelectedTaskIndex;
            //dynamic selectedItem = NotesForCaller.SelectedItem;

            DateTime now = DateTime.Now;

            if (SelectedCall.CallDate.ToShortDateString() != DateTime.Now.ToShortDateString())
            {
                await DisplayAlert("Information", Properties.Resource.CannotEditText, "OK");
                return;
            }
            string Comment = SelectedCall.Notes;
            if (await SignIn())
            {
                var callerData = CallerData;
                if (CallerData == null)
                    callerData = new CallerData() { CallerPhoneNumber = Caller };

                NotesPage notesDlg = new NotesPage(CallingTask, CurrentCaller, callerData) { WithCall = this.IncommingCall?.Αnswered };

                //MessageBox.Show("i am out");
                notesDlg.callComments = Comment;
                //notesDlg.Owner = this;
                //var result = notesDlg.ShowDialog();
                //if (result == true)
                //{
                //    SelectedCall.Notes = notesDlg.callComments;
                //    SelectedCall.Call.User = (App.Current as App).CurrentUser;
                //    if (string.IsNullOrEmpty(SelectedCall.CallingNumber))
                //    {
                //        SelectedCall.CallingNumber = Caller;
                //        SelectedCall.CallingPerson = CurrentCaller;
                //    }




                //    App.database.CallSet.AddOrUpdate(SelectedCall.Call);
                //    App.database.SaveChanges();

                //}
                bool result = await notesDlg.ResultTask; // επιστρέφει true/false

                if (result)
                {
                    SelectedCall.Notes = notesDlg.callComments;
                    SelectedCall.Call.User = (App.Current as App).CurrentUser;

                    if (string.IsNullOrEmpty(SelectedCall.CallingNumber))
                    {
                        SelectedCall.CallingNumber = Caller;
                        SelectedCall.CallingPerson = CurrentCaller;
                    }

                    App.database.CallSet.AddOrUpdate(SelectedCall.Call);
                    App.database.SaveChanges();
                }
            }

        }



        public CallViewModel SelectedCall { get; set; }
        public CallerTask CallingTask { get; internal set; }
        public CallingPerson Contact { get; internal set; }

        public static NetworkStream SoftPhoneStream { get; set; }
        public bool SignedIn { get; private set; }

        public Visibility TaskPropertiesVisibility
        {
            get
            {
                if (CallingTask != null)
                    return Visibility.Visible;
                else
                    return Visibility.Collapsed;
            }
        }


        public string CallingNumber { get; private set; }

        ICall _SipCall;
        public ICall SipCall
        {
            get => _SipCall;
            internal set
            {


                if (_SipCall != null)
                    _SipCall.OnAiChatResponse -= SipCall_OnAiChatResponse;

                _SipCall = value;
                if (_SipCall != null)
                    _SipCall.OnAiChatResponse += SipCall_OnAiChatResponse;



            }
        }

        bool _EventsVisible = false;
        public bool EventsVisible
        {
            get => _EventsVisible;
            private set
            {
                _EventsVisible = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EventsVisible)));
            }
        }

        public ICall TransferCall { get; set; }
        private ICall consultCall = null;
        private bool warmTransferActive = false;
        private ICall originalCall;


        private async void MenuItem_New(object sender, EventArgs e)
        {


            if (await SignIn())
            {

                if (string.IsNullOrWhiteSpace(CallerName))
                {

                    await DisplayAlert("Error", $"{Properties.Resource.TypeCallerNameMessageBox}", "OK");
                    return;
                }

                var callerData = CallerData;
                if (CallerData == null)
                    callerData = new CallerData() { CallerPhoneNumber = Caller };
                else
                    callerData.CallerPhoneNumber = Caller;




                //MessageBox.Show("a");
                NotesPage notesDlg = new NotesPage(CallingTask, CurrentCaller, callerData) { WithCall = this.IncommingCall?.Αnswered };
                //MessageBox.Show("b");
                //notesDlg.Owner = this;
                //var result = notesDlg.ShowDialog();
                await Navigation.PushModalAsync(notesDlg);

                bool result = await notesDlg.ResultTask;
                if (!result)
                {
                    return;
                }
                if (CurrentCaller == null)
                {
                    CurrentCaller = new CallingPerson();
                    CurrentCaller.Name = CallerName;
                    if (!string.IsNullOrWhiteSpace(Caller))
                        CurrentCaller.PhoneNumbers.Add(new PhoneNumber() { Number = Caller });
                    App.database.CallingPersonSet.Add(CurrentCaller);
                    CallerIDEntities.Call thiscall = this.IncommingCall.CallEntity;
                    thiscall.CallingPerson = CurrentCaller;
                    thiscall.RefreshCallingPerson();
                    App.database.SaveChanges();
                }


                CallerIDEntities.Call call = this.IncommingCall.CallEntity;
                if (CurrentCaller.Calls.Contains(call))
                {
                    if (string.IsNullOrWhiteSpace(call.Notes))
                    {
                        EnsurePersistant(CurrentCaller);
                        call.Notes = notesDlg.callComments;
                        call.User = (App.Current as App).CurrentUser;
                        call.CallingPerson = CurrentCaller;
                        CurrentCaller.Calls.Add(call);

                        App.database.SaveChanges();

                        _ListOfCalls = null;

                        //ListOfCalls.Insert(0, new CallViewModel(call));
                        call.RefreshCallingPerson();
                    }
                    else
                    {
                        //call = new Call();
                        call.Notes += $" -- {notesDlg.callComments}";
                        call.User = (App.Current as App).CurrentUser;
                        call.CallingPerson = CurrentCaller;
                        //call.CallUID = Guid.NewGuid().ToString();
                        //call.CallingNumber = CallerIDClient.Properties.Resource.CallTypeOutgoing + "_" + CurrentCaller.PhoneNumbers.First().Number;

                        if (!CurrentCaller.PhoneNumbers.Any(x => x.Number == call.CallingNumber))
                        {
                            PhoneNumber phoneNumber = new PhoneNumber();
                            phoneNumber.Number = call.CallingNumber;
                            phoneNumber.CallingPerson = CurrentCaller;
                            App.database.PhoneNumberSet.AddOrUpdate(phoneNumber);
                        }


                        call.CallDate = DateTime.Now;

                        EnsurePersistant(CurrentCaller);

                        CurrentCaller.Calls.Add(call);

                        App.database.SaveChanges();
                        _ListOfCalls = null;

                    }

                }
                else
                {
                    if (call == null)
                    {
                        call = new Call();
                        call.CallDate = DateTime.Now;
                    }
                    call.Notes = notesDlg.callComments;
                    call.User = (App.Current as App).CurrentUser;
                    call.CallingPerson = CurrentCaller;
                    //call.CallUID = Guid.NewGuid().ToString();
                    //call.CallingNumber = CurrentCaller.PhoneNumbers.First().Number;

                    if (!CurrentCaller.PhoneNumbers.Any(x => x.Number == call.CallingNumber))
                    {
                        PhoneNumber phoneNumber = new PhoneNumber();
                        phoneNumber.Number = call.CallingNumber;
                        phoneNumber.CallingPerson = CurrentCaller;
                        App.database.PhoneNumberSet.AddOrUpdate(phoneNumber);
                    }
                    EnsurePersistant(CurrentCaller);
                    //call.CallDate = DateTime.Now;
                    CurrentCaller.Calls.Add(call);

                    App.database.SaveChanges();
                    _ListOfCalls = null;
                }

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListOfCalls)));

            }
        }

        private void EnsurePersistant(CallingPerson currentCaller)
        {
            if (currentCaller == null)
                return;
            bool save = false;
            if (CurrentCaller.Id == 0)
            {

                App.database.CallingPersonSet.Add(CurrentCaller);
                save = true;
            }
            foreach (var phoneNumber in CurrentCaller.PhoneNumbers)
            {
                if (phoneNumber?.Id == 0)
                {
                    App.database.PhoneNumberSet.Add(phoneNumber);
                    save = true;
                }
            }

            if (save)
                App.database.SaveChanges();


        }

        private void MenuItem_Delete(object sender, EventArgs e)
        {
            if (SelectedCall == null)
            {
                return;
            }
            //int index = NotesForCaller.SelectedTaskIndex;
            //dynamic selectedItem = NotesForCaller.SelectedItem;


            SelectedCall.Notes = string.Empty;
            App.database.CallSet.AddOrUpdate(SelectedCall.Call);
            App.database.SaveChanges();



            //CallingPerson person = SelectedCall.CallingPerson;
            //person.Calls.Remove(SelectedCall.Call);
            ////App.database.CallSet.Remove(SelectedCall.Call);
            //App.database.SaveChanges();
        }

        public bool deletedAccount = false;

        private async void Delete_Click(object sender, EventArgs e)
        {

            bool result = await DisplayAlert(Properties.Resource.Information, $"{Properties.Resource.ReallyDeleteText} {CurrentCaller.Name}?", "Yes", "No");

            if (result == true)
            {

                CallingPerson person = CurrentCaller;

                if (person != null)
                {
                    App.database.DeleteCallingPerson(person);



                    deletedAccount = true;


                }
            }
        }

        private async void SearchBtn_Click(object sender, EventArgs e)
        {
            if (CallerName?.Length > 0)
            {
                ContactList contacts = new ContactList();
                contacts.ContactName = CallerName;
                //contacts.Owner = this;
                //if (contacts.ShowDialog() == true)
                await Navigation.PushModalAsync(contacts);

                bool result = await contacts.ResultTask;

                if (result)
                {
                    CurrentCaller = contacts.SelectedContact;
                    CallerName = CurrentCaller.Name;
                    if (!string.IsNullOrWhiteSpace(Caller))
                        CurrentCaller.PhoneNumbers.Add(new PhoneNumber() { Number = Caller });
                    App.database.CallingPersonSet.AddOrUpdate(CurrentCaller);
                    App.database.SaveChanges();
                    //if (IncommingCall != null)
                    //{
                    //    IncommingCall.GetCallerData(Application.Current.Dispatcher);
                    //}
                }
                else
                {
                    if (CurrentCaller == null)
                    {
                        CurrentCaller = new CallingPerson();
                        CurrentCaller.Name = CallerName;
                        if (!string.IsNullOrWhiteSpace(Caller))
                            CurrentCaller.PhoneNumbers.Add(new PhoneNumber() { Number = Caller });
                        App.database.CallingPersonSet.Add(CurrentCaller);
                        App.database.SaveChanges();

                    }

                }
                if (IncommingCall != null)
                {
                    IncommingCall.GetCallerData(Application.Current.Dispatcher);
                }


            }

        }

        //private void Grid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        //{
        //    if (e.ClickCount == 2)
        //    {
        //        MenuItem_New(sender, e);
        //    }
        //}

        List<string> CallNumbers = new List<string>();//{ "6972992632", "2104171901", "2104122858", "6932204045" };


        private void LoadCallerFromPhoneNumber(string number)
        {
            try
            {
                if (App.database == null)
                {
                    App.KeepLogFile("[CALLER] Database is null");
                    return;
                }

                var phoneNumber = App.database.PhoneNumberSet
                    .Include(x => x.CallingPerson)
                    .FirstOrDefault(x => x.Number == number);

                if (phoneNumber == null)
                {
                    App.KeepLogFile($"[CALLER] Number not found: {number}");
                    return;
                }

                Contact = phoneNumber.CallingPerson;
                CurrentCaller = Contact;

                _CallerName = Contact?.Name ?? string.Empty;

                App.KeepLogFile($"[CALLER] Customer found: {_CallerName}");

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerName)));

                _ListOfCalls = null;

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListOfCalls)));
            }
            catch (Exception ex)
            {
                App.KeepLogFile($"[CALLER ERROR] {ex}");
            }
        }
        //private void LoadCallerFromPhoneNumber(string number)
        //{
        //    var phoneNumber =
        //        App.database.PhoneNumberSet
        //            .Include(x => x.CallingPerson)
        //            .FirstOrDefault(x => x.Number == number);

        //    if (phoneNumber == null)
        //        return;

        //    Contact = phoneNumber.CallingPerson;
        //    CurrentCaller = phoneNumber.CallingPerson;
        //    CallerName = phoneNumber.CallingPerson.Name;

        //    _ListOfCalls = null;

        //    OnPropertyChanged(nameof(ListOfCalls));

        //    LoadEvents();
        //}

        private async void CallBtn_Click(object sender, EventArgs e)
        {
            if (DialPadVisibility == true)
            {
                if (!string.IsNullOrWhiteSpace(m_phoneKeyboard.TypedCallNumber))
                {
                    Caller = m_phoneKeyboard.TypedCallNumber;
                    LoadCallerFromPhoneNumber(Caller);
                    Outgoing = true;
                    await Call(Caller);
                }
            }
            else if (CallNumbers.Count > 0)
            {
                Caller = CallNumbers.First();
                await Call(Caller);
                CallNumbers.RemoveAt(0);
            }

            //if (m_tabCtrl.SelectedIndex == 1)
            //{
            //    if (!string.IsNullOrWhiteSpace(m_phoneKeyboard.TypedCallNumber))
            //    {
            //        await Call(m_phoneKeyboard.TypedCallNumber);

            //    }
            //}
            //else
            //{
            //    if (CallNumbers.Count > 0)
            //    {

            //        Caller = CallNumbers.FirstOrDefault();

            //        await Call(Caller);
            //        CallNumbers.Remove(Caller);


            //    }


            //}
        }

        private int _callGeneration = 0;
        public void SetIncomingCall(ICall call, string phone)
        {
            if (call == null)
                return;

            if (!MainThread.IsMainThread)
            {
                MainThread.BeginInvokeOnMainThread(
                    () => SetIncomingCall(call, phone));
                return;
            }

            long generation = BeginCallUiSession();
            // Clear the previous call's summary.
            ConversationSummary = string.Empty;
            RaisePropertyChanged(nameof(ConversationSummary));

            App.KeepLogFile($"[INCOMING] Call={call.CallID}, Phone={phone}");

            // 1. Associate SIP call immediately.
            SipCall = call;
            currCall = call;
            call.CallAudioMediaStream = this;

            Outgoing = false;
            CallIsActive = false;

            // 2. Clear previous customer display.
            CurrentCaller = null;
            Contact = null;
            _CallerName = string.Empty;
            _ListOfCalls = null;

            // 3. Display the incoming number immediately.
            Caller = phone;

            // 4. Create the incoming call record.
            var callEntity = new CallerIDEntities.Call
            {
                CallingNumber = phone,
                CallUID = Guid.NewGuid().ToString("N"),
                PjSipCallId = call.CallID,
                CallDate = DateTime.Now
            };

            IncommingCall = new IncomingCallEntry
            {
                CallerId = phone,
                CallingTimestab = DateTime.Now.ToString(),
                Call = call,
                CallID = callEntity.CallUID,
                CallEntity = callEntity
            };

            // 5. IMMEDIATELY switch Call to Answer.
            AnswerVisibility = true;
            CallVisibility = false;
            EndOfCallVisibility = false;
            TransferCallVisibility = false;

            RaisePropertyChanged(nameof(ActionButtonCaption));
            RaisePropertyChanged(nameof(ActionButtonVisibility));
            RaisePropertyChanged(nameof(Caller));
            RaisePropertyChanged(nameof(CallerName));
            RaisePropertyChanged(nameof(ListOfCalls));

            RefreshDialPad();

            // 6. Customer identification comes AFTER the UI update.
            _ = IdentifyIncomingCustomerAsync(phone, generation);
        }
        private async Task IdentifyIncomingCustomerAsync(string phone, long generation)
        {
            try
            {
                // Yield so the Answer button can render first.
                await Task.Yield();

                if (!IsCurrentCallUiSession(generation))
                    return;

                // Existing customer identification.
                LoadCallerFromPhoneNumber(phone);

                if (!IsCurrentCallUiSession(generation))
                    return;

                RaisePropertyChanged(nameof(CallerName));
                RaisePropertyChanged(nameof(ListOfCalls));
            }
            catch (Exception ex)
            {
                App.KeepLogFile($"[CALLER IDENTIFICATION ERROR] {ex}");
            }
        }
        //public void SetIncomingCall(ICall call, string phone)
        //{
        //    if (call == null)
        //        return;

        //    MainThread.BeginInvokeOnMainThread(() =>
        //    {
        //        int generation = ++_callGeneration;

        //        SipCall = call;
        //        currCall = call;
        //        call.CallAudioMediaStream = this;

        //        Outgoing = false;
        //        CallIsActive = false;

        //        // Clear previous customer
        //        CurrentCaller = null;
        //        Contact = null;
        //        _CallerName = string.Empty;
        //        _ListOfCalls = null;

        //        // Show number immediately
        //        Caller = phone;

        //        var callEntity = new CallerIDEntities.Call
        //        {
        //            CallingNumber = phone,
        //            CallUID = Guid.NewGuid().ToString("N"),
        //            PjSipCallId = call.CallID,
        //            CallDate = DateTime.Now
        //        };

        //        IncommingCall = new IncomingCallEntry
        //        {
        //            CallerId = phone,
        //            CallingTimestab = DateTime.Now.ToString(),
        //            Call = call,
        //            CallID = callEntity.CallUID,
        //            CallEntity = callEntity
        //        };

        //        // FIRST: Show Answer immediately
        //        AnswerVisibility = true;
        //        CallVisibility = false;
        //        EndOfCallVisibility = false;
        //        TransferCallVisibility = false;

        //        RaisePropertyChanged(nameof(ActionButtonCaption));
        //        RaisePropertyChanged(nameof(CallerName));
        //        RaisePropertyChanged(nameof(ListOfCalls));

        //        RefreshDialPad();

        //        // SECOND: Customer lookup
        //        _ = Task.Run(() =>
        //        {
        //            try
        //            {
        //                // Query only on background thread.
        //                // Use a separate EF context here if App.database
        //                // is shared with the UI thread.
        //                var customer = App.database.PhoneNumberSet
        //                    .AsNoTracking()
        //                    .Where(x => x.Number == phone)
        //                    .Select(x => new
        //                    {
        //                        Name = x.CallingPerson.Name
        //                    })
        //                    .FirstOrDefault();

        //                MainThread.BeginInvokeOnMainThread(() =>
        //                {
        //                    if (generation != _callGeneration ||
        //                        SipCall?.CallID != call.CallID)
        //                        return;

        //                    _CallerName = customer?.Name ?? string.Empty;
        //                    RaisePropertyChanged(nameof(CallerName));
        //                });
        //            }
        //            catch (Exception ex)
        //            {
        //                App.KeepLogFile("[CALLER LOOKUP] " + ex);
        //            }
        //        });
        //    });
        //}

        //public void SetIncomingCall(ICall call, string phone)
        //{
        //    if (call == null)
        //        return;

        //    App.KeepLogFile($"[SoftPhone] Incoming call {call.CallID} from {phone}");

        //    // Associate the incoming SIP call.
        //    SipCall = call;
        //    currCall = call;
        //    call.CallAudioMediaStream = this;

        //    // Set incoming-call mode.
        //    Outgoing = false;
        //    CallIsActive = false;

        //    Caller = phone;

        //    // Clear previous caller information.
        //    CurrentCaller = null;
        //    Contact = null;
        //    _CallerName = string.Empty;
        //    _ListOfCalls = null;

        //    // Look up the incoming number in the database.
        //    LoadCallerFromPhoneNumber(phone);

        //    // Notify the UI.
        //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerName)));

        //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListOfCalls)));


        //    var callEntity = new CallerIDEntities.Call
        //    {
        //        CallingNumber = phone,
        //        CallUID = Guid.NewGuid().ToString("N"),
        //        PjSipCallId = call.CallID,
        //        CallDate = DateTime.Now
        //    };

        //    IncommingCall = new IncomingCallEntry
        //    {
        //        CallerId = phone,
        //        CallingTimestab = DateTime.Now.ToString(),
        //        Call = call,
        //        CallID = callEntity.CallUID,
        //        CallEntity = callEntity
        //    };

        //    // Switch buttons.
        //    AnswerVisibility = true;
        //    CallVisibility = false;
        //    EndOfCallVisibility = false;
        //    TransferCallVisibility = false;

        //    // Refresh caller information.
        //    PropertyChanged?.Invoke(
        //        this,
        //        new PropertyChangedEventArgs(nameof(Caller)));

        //    PropertyChanged?.Invoke(
        //        this,
        //        new PropertyChangedEventArgs(nameof(ActionButtonCaption)));

        //    RefreshDialPad();

        //    App.KeepLogFile("[SoftPhone] Ready to answer incoming call");
        //}

        public string CoachNext { get; private set; }
        public string CoachReason { get; private set; }
        //public List<string> CoachMissing { get; private set; }


        public ObservableCollection<string> CoachMissing { get; private set; } = new ObservableCollection<string>();

        private async void PendingTasks_Tapped(object sender, TappedEventArgs e)
        {
            try
            {
                await Navigation.PushModalAsync(
                    new CallingTasksWindow());
            }
            catch (Exception ex)
            {
                App.KeepLogFile("[PENDING TASKS NAVIGATION ERROR] " + ex);
            }
        }

        private CancellationTokenSource _pendingTasksTimerCts;
        protected override void OnDisappearing()
        {

            base.OnDisappearing();
            _pendingTasksTimerCts?.Cancel();
            if (Navigation.ModalStack.Count > 0)
            {
                App.KeepLogFile("[SoftPhone] Hidden by modal. Skipping cleanup.");
                return;
            }

            var app = App.Current as App;

            App.KeepLogFile($"SoftPhone closing. " + $"_callLifecycleCompleted={_callLifecycleCompleted}, " + $"_mediaStreamEnded={_mediaStreamEnded}");

            try
            {
                // Persist caller data
                EnsurePersistant(CurrentCaller);

                // Unsubscribe application events
                App.SoftPhoneMessage -= App_OnSoftPhoneMessage;

                if (app?.SIPPhone != null)
                {
                    app.SIPPhone.CallAnswered -= OnConsultAnswered;
                    app.SIPPhone.CallEnded -= OnConsultEnded;
                }

                // Unsubscribe media events
                if (SIPPhone != null)
                {
                    SIPPhone.MediaActive -= OnMediaActive;
                }

                // Cleanup active call resources
                //if (!_isTransferring)
                //{
                //    SIPPhone?.Reject(IncommingCall?.Call);

                //    SafeEndMediaStream();

                //    audioLoopCts?.Cancel();
                //}
            }
            catch (Exception ex)
            {
                App.KeepLogFile($"SoftPhone cleanup error: {ex}");
            }

            // Equivalent of OnClosed()
            //if (app != null)
            //{
            //    app.CurrentSoftPhone = null;
            //    app.OpenNextQueuedCall();
            //}

            //SoftPhone_Closed();


        }

        //protected override void OnClosed(EventArgs e)
        //{
        //    (App.Current as App).KeepLogFile("ONCLOSED");
        //    try
        //    {
        //        //(App.Current as App).SIPPhone.CallAnswered -= SIPPhone_CallAnswered;
        //        //(App.Current as App).SIPPhone.CallEnded -= SIPPhone_CallEnded;
        //        SIPPhone.MediaActive -= OnMediaActive;


        //    }
        //    catch (Exception error)
        //    {


        //    }
        //    (App.Current as App).CurrentSoftPhone = null;
        //    (App.Current as App).OpenNextQueuedCall();
        //    base.OnClosed(e);
        //}

        string TestCallingNumber = "6932204045";         // "6977075395";    //  "6932204045"; //"6972992632" //"6973773142";
        public async Task Call(string number)
        {
#if DEBUG
            number = TestCallingNumber;
#endif

            string uri = $"sip:{number}@{SipClientSettings.Current.SipServer}";

            try
            {
                SipCall = await SIPPhone.MakeCallAsync(uri, this);

                if (SipCall == null)
                {
                    App.KeepLogFile("Outgoing call failed: MakeCallAsync returned null.");

                    return;
                }

                currCall = SipCall;
                SipCall.CallAudioMediaStream = this;

                if (IncommingCall != null)
                    IncommingCall.Call = SipCall;

                VisibleButtonsOnCall(true);

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallVisibility)));

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EndOfCallVisibility)));
            }
            catch (Exception ex)
            {
                App.KeepLogFile($"Outgoing call exception: {ex}");
            }
        }

        //        public async Task Call(string number)
        //        {

        //#if DEBUG
        //            number = TestCallingNumber;
        //#endif
        //            //(App.Current as App).SIPPhone.SetAudioDevices(SipClientSettings.Current.AudioInDeviceIndex, SipClientSettings.Current.AudioOutDeviceIndex);

        //#if DEBUG
        //            //Console.WriteLine($"[C#] SetAudioDevices called: in={SipClientSettings.Current.AudioInDeviceIndex} out={SipClientSettings.Current.AudioOutDeviceIndex}");
        //#endif
        //            // 1. Dial through the global PjSipPhone instance
        //            SipCall = (App.Current as App).SIPPhone.MakeCall($"sip:{number}@{SipClientSettings.Current.SipServer}", this);

        //            currCall = SipCall;

        //            // 2. Attach audio stream
        //            SipCall.CallAudioMediaStream = this;

        //            // 3. Update CallCRM model if needed
        //            if (IncommingCall != null)
        //                IncommingCall.Call = SipCall;

        //            // 4. Subscribe to answered event
        //            //(App.Current as App).SIPPhone.CallAnswered -= SIPPhone_CallAnswered;
        //            //(App.Current as App).SIPPhone.CallAnswered += SIPPhone_CallAnswered;
        //            //(App.Current as App).SIPPhone.CallEnded -= SIPPhone_CallEnded;
        //            //(App.Current as App).SIPPhone.CallEnded += SIPPhone_CallEnded;

        //            //CallVisibility = Visibility.Collapsed;
        //            //EndOfCallVisibility = Visibility.Visible;

        //            VisibleButtonsOnCall(true);

        //            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallVisibility)));
        //            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EndOfCallVisibility)));
        //        }

        //private pj.AudioMedia mic;
        //private pj.AudioMedia speaker;
        //private pj.AudioMediaRecorder mic_recorder;
        //private pj.AudioMediaRecorder speaker_recorder;

        //        public async Task Call(string number)
        //        {
        //#if DEBUG
        //            number = TestCallingNumber;
        //#endif


        //            if (TransferCall != null)
        //            {
        //                if (_SIPPhone != null)
        //                    _SIPPhone.Stop();



        //                string sipServer = SipClientSettings.Current.SipServer;
        //                var sipServerParts = SipClientSettings.Current.SipServer.Split(':');

        //                var pjSipPhone = new PJSipPhone.SipPhone();
        //                _SIPPhone = pjSipPhone;
        //                pjSipPhone.Start(SipClientSettings.Current, sipServer, SipClientSettings.Current.SipUsername, SipClientSettings.Current.Password, SipClientSettings.Current.AuthneticationID, SipClientSettings.Current.AudioInDevice?.FriendlyName, SipClientSettings.Current.AudioOutDevice?.FriendlyName, SipClientSettings.Current.Codecs.Where(x => x.IsEnabled).OrderBy(x => x.Priority).OfType<ICodec>().ToList(), SipClientSettings.Current.CreateLogs/*, 5070, 5070*/);

        //            }






        //            SipCall = (App.Current as App).SIPPhone.MakeCall(number, this);
        //            currCall = SipCall;

        //            if (IncommingCall != null)
        //                IncommingCall.Call = SipCall;

        //            (App.Current as App).SIPPhone.CallAnswered -= SIPPhone_CallAnswered;
        //            (App.Current as App).SIPPhone.CallAnswered += SIPPhone_CallAnswered;

        //            CallVisibility = Visibility.Collapsed;
        //            EndOfCallVisibility = Visibility.Visible;

        //            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallVisibility)));
        //            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EndOfCallVisibility)));



        //            //            try
        //            //            {
        //            //                int port = 0;
        //            //                if (!int.TryParse(SipClientSettings.Current.TCPPort, out port))
        //            //                    port = 5006;

        //            //                var folder = AppDomain.CurrentDomain.BaseDirectory;

        //            //                Process[] processes = Process.GetProcessesByName("softphone");
        //            //                if (processes.Length == 0)
        //            //                {

        //            //                    //"net8.0-windows10.0.17763.0"


        //            //#if DEBUG
        //            //                    Process.Start(folder + @"net8.0-windows10.0.17763.0\SoftPhone.exe", $"minimized tcpport={port}");
        //            //#else

        //            //                    //MessageBox.Show($"Starting SoftPhone... at {folder + @"SoftPhone.exe"}");
        //            //                    Process.Start(folder + @"dialer\SoftPhone.exe", $"minimized tcpport={port}");
        //            //#endif

        //            //                    SoftPhoneStream = null;
        //            //                }

        //            //                Dictionary<string, string> messageDictionary = null;
        //            //                if (App.SoftPhoneTcpClient == null || !App.SoftPhoneTcpClient.Connected)
        //            //                {
        //            //                    App.SoftPhoneTcpClient = new TcpClient();




        //            //                    messageDictionary = new Dictionary<string, string>();

        //            //                    messageDictionary["Command"] = "init";
        //            //                    //messageDictionary["Number"] = TestCallingNumber;// "6972992632";//  "6932204045";

        //            //                    messageDictionary["SIPUsername"] = SipClientSettings.Current.SipUsername;
        //            //                    messageDictionary["SIPAuthUsername"] = SipClientSettings.Current.AuthneticationID;



        //            //                    messageDictionary["SIPPassword"] = SipClientSettings.Current.Password;
        //            //                    messageDictionary["SIPServer"] = SipClientSettings.Current.SipServer;


        //            //                    await App.SoftPhoneTcpClient.ConnectAsync("127.0.0.1", port); // Connect to the server


        //            //                    string _message = Newtonsoft.Json.JsonConvert.SerializeObject(messageDictionary);

        //            //                    byte[] _data = Encoding.UTF8.GetBytes(_message);

        //            //                    if (SoftPhoneStream == null)
        //            //                        SoftPhoneStream = App.SoftPhoneTcpClient.GetStream();

        //            //                    // Send message to the server
        //            //                    await SoftPhoneStream.WriteAsync(_data, 0, _data.Length);

        //            //                    System.Threading.Thread.Sleep(2000); // Wait for the server to process the init command

        //            //                }

        //            //                if (SoftPhoneStream == null)
        //            //                    SoftPhoneStream = App.SoftPhoneTcpClient.GetStream();


        //            //                messageDictionary = new Dictionary<string, string>();
        //            //                this.CallingNumber = number;
        //            //                messageDictionary["Command"] = "call";
        //            //#if DEBUG
        //            //                this.CallingNumber = TestCallingNumber;
        //            //                messageDictionary["Number"] = TestCallingNumber;// "6972992632";//  "6932204045";
        //            //#else
        //            //                messageDictionary["Number"] = number;// "6972992632";//  "6932204045";
        //            //#endif

        //            //                string message = Newtonsoft.Json.JsonConvert.SerializeObject(messageDictionary);


        //            //                byte[] data = Encoding.UTF8.GetBytes(message);

        //            //                // Send message to the server
        //            //                await SoftPhoneStream.WriteAsync(data, 0, data.Length);


        //            //                CallVisibility = Visibility.Collapsed;
        //            //                EndOfCallVisibility = Visibility.Visible;

        //            //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallVisibility)));
        //            //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EndOfCallVisibility)));


        //            //                //// Receive response from the server
        //            //                //byte[] buffer = new byte[1024];
        //            //                //while (true)
        //            //                //{

        //            //                //    int bytesRead = await SoftPhoneStream.ReadAsync(buffer, 0, buffer.Length);
        //            //                //    string response = Encoding.UTF8.GetString(buffer, 0, bytesRead);
        //            //                //    try
        //            //                //    {
        //            //                //        if (string.IsNullOrWhiteSpace(response))
        //            //                //            break;
        //            //                //        messageDictionary = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(response);

        //            //                //        string answer = null;
        //            //                //        messageDictionary.TryGetValue("Answer", out answer);


        //            //                //        string incomingCall = null;
        //            //                //        messageDictionary.TryGetValue("IncomingCall", out incomingCall);


        //            //                //        if (answer == true.ToString())
        //            //                //        {

        //            //                //            string callId = null;
        //            //                //            messageDictionary.TryGetValue("CallId", out callId);


        //            //                //            if (callId != null)
        //            //                //            {
        //            //                //                IncommingCall.CallEntity.CallUID = callId;

        //            //                //                IncommingCall.CallEntity.CallingNumber = number;
        //            //                //                IncommingCall.Αnswered = true;

        //            //                //                TransferCallVisibility = Visibility.Visible;

        //            //                //            }
        //            //                //        }


        //            //                //        if (incomingCall == true.ToString())
        //            //                //        {
        //            //                //            string callId = null;
        //            //                //            messageDictionary.TryGetValue("CallId", out callId);

        //            //                //            string callingPhone = null;
        //            //                //            messageDictionary.TryGetValue("CallingPhone", out callingPhone);


        //            //                //            (App.Current as App).OnIncommingCall(callingPhone, callId);

        //            //                //        }

        //            //                //    }
        //            //                //    catch (Exception error)
        //            //                //    {
        //            //                //    }

        //            //                //}

        //            //            }
        //            //            catch (Exception error)
        //            //            {
        //            //                App.SoftPhoneTcpClient = null;


        //            //            }


        //        }

        //private void SIPPhone_CallAnswered(ICall arg)
        //{
        //    CallAnswered(arg);
        //    //return true;
        //}

        //private bool isCallFullyReady = false;


        private bool _canMakeCall = false;

        public bool CanMakeCall
        {
            get => _canMakeCall;
            set
            {
                if (_canMakeCall == value)
                    return;

                _canMakeCall = value;

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(CanMakeCall)));
            }
        }


        private void SIPPhone_CallAnswered(ICall arg)
        {
            if (SipCall == null)
                return;

            if (arg.CallID != SipCall.CallID)
                return;

            App.KeepLogFile($"CallAnswered window={GetHashCode()} call={arg.CallID}");
            MainThread.BeginInvokeOnMainThread(() =>
            {

                App.KeepLogFile("✅ Call CONFIRMED (state=5)");
                App.KeepLogFile("🔥 EVENT FIRED: CallAnswered");

                VisibleButtonsOnCall(true);


                mainCall = arg;//?? currCall ?? SipCall;
                currCall = mainCall;
                originalCall = mainCall;
                CallIsActive = true;
                _mainCallMediaReady = true; // ✅ reset


            });

            // ✅ keep your external event if needed
            CallAnswered(arg);
        }


        private async Task HangUp()
        {

            CallIsActive = false;
            audioLoopCts?.Cancel();
            App.KeepLogFile("Audio loop cancelled");

            if (IncommingCall?.Call != null)
                (App.Current as App).SIPPhone.Hangup(IncommingCall.Call);
            else
            {
                if (SipCall != null)
                    (App.Current as App).SIPPhone.Hangup(SipCall);
            }
            try
            {
                IncommingCall.Call = null;
                SipCall = null;

            }
            catch (Exception error)
            {


            }
            //(App.Current as App).SIPPhone.CallAnswered -= SIPPhone_CallAnswered;


        }

        string consultUri = null;
        private void OnConsultAnswered(ICall call)
        {
            if (consultCall == null)
                return;

            consultUri = consultCall.CallNumber;

            if (call.CallID != consultCall.CallID)
                return;

            App.KeepLogFile("✅ Consult call answered");

            // 🔥 ΤΩΡΑ κάνεις hold τον πελάτη
            //SIPPhone.Hold(currCall ?? SipCall);

            //  SIPPhone.CompleteTransfer();


            warmTransferActive = true;
        }
        private void OnConsultEnded(ICall call)
        {
            if (consultCall == null)
                return;

            if (call.CallID != consultCall.CallID)
                return;

            App.KeepLogFile("❌ Consult call ended / not answered");

            consultCall = null;

            VisibleButtonsOnCall(true);

            // ✅ επιστροφή στον πελάτη
            SafeSip(() => SIPPhone.Unhold(currCall ?? SipCall));

            warmTransferActive = false;

            // ✅ unsubscribe για να μην μπερδευτείς μετά
            (App.Current as App).SIPPhone.CallAnswered -= OnConsultAnswered;
            (App.Current as App).SIPPhone.CallEnded -= OnConsultEnded;
        }



        void StartConsultCall(string number)
        {
            if (!number.StartsWith("sip:"))
                number = $"sip:{number}@{SipClientSettings.Current.SipServer}";

            App.KeepLogFile($"📞 Calling: {number}");
            consultCall = SIPPhone.MakeCall(number, null);



            (App.Current as App).SIPPhone.CallAnswered += OnConsultAnswered;
            (App.Current as App).SIPPhone.CallEnded += OnConsultEnded;

        }
        private bool isConsultActive = false;
        private bool IsCallReady(ICall call)
        {
            return call != null && CallIsActive;
        }
        private bool isMainCallHeld = false;

        private ICall mainCall;      // ✅ ONLY THIS matters


        private async Task<bool> SafeHoldRobust(ICall call)
        {
            if (call == null)
                return false;

            int callId = call.CallID;


            return await Task.Run(async () =>
            {
                try
                {
                    await SipSafe(async () =>
                    {
                        int res = PjWrapperApi.pj_hold_call(callId);

                        if (res != 0)
                            throw new Exception("Hold failed");

                        App.KeepLogFile("✅ HOLD SUCCESS");
                    });

                    return true;
                }
                catch (AccessViolationException)
                {
                    App.KeepLogFile("💥 HOLD crashed (blocked by SIP sync)");
                    return false;
                }
            });

        }

        private async void TransferBtn_Click(object sender, EventArgs e)
        {
            if (!isConsultActive)
            {

                //var call = originalCall;


                if (mainCall == null)
                {
                    // fallback
                    mainCall = currCall ?? SipCall;
                }


                if (mainCall == null)
                {
                    App.KeepLogFile("❌ No main call");
                    return;
                }

                App.KeepLogFile($"👉 TRANSFER mainCall ID={mainCall.CallID}");


                if (!_mainCallMediaReady)
                {
                    App.KeepLogFile("❌ HOLD blocked — media not ready");
                    return;
                }

                // ✅ HOLD BEFORE dialog (safe)
                await SafeHoldRobust(mainCall);

                await Task.Delay(200);

                var dialog = new EnterTransferToNumberPage();
                ////dialog.Owner = this;

                //if (dialog.ShowDialog() == true)
                await Navigation.PushModalAsync(dialog);

                bool result = await dialog.ResultTask;

                if (result)
                {
                    string phoneNum = dialog.TypedCallNumber;
#if DEBUG
                    phoneNum = "6932204045"; //"6977075395"; // "6932204045"
#endif
                    StartConsultCall(phoneNum);

                    isConsultActive = true;
                    warmTransferActive = true;
                }
                else
                {
                    // ✅ restore if cancelled
                    App.KeepLogFile("❌ TRANSFER cancelled");
                    SafeSip(() => SIPPhone.Unhold(mainCall));
                }

                return;
            }
            else
            {
                CompleteWarmTransfer();
            }
        }


        private bool _isTransferring = false;
        private void EnsureThread()
        {
            PjWrapperApi.pj_register_current_thread();
        }


        public bool DialPadVisibility => true;
        //{
        //    get
        //    {
        //        if (IncommingCall != null)
        //            return false;

        //        if (CallingTask != null)
        //            return false;

        //        return true;
        //    }
        //}
        public bool IsManualDialMode
        {
            get
            {
                return CallingTask == null
                    && IncommingCall == null
                    && string.IsNullOrWhiteSpace(Caller);
            }
        }


        private void m_redirectButton_Click(object sender, EventArgs e)
        {

        }

        //private async void m_tabCtrl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        //{
        //    if (m_tabCtrl.SelectedIndex == 1)
        //    {

        //        m_phoneKeyboard.IsFocused = true;
        //    }
        //    else
        //    {
        //        PhoneNumber phoneNumber = null;
        //        if (m_phoneKeyboard.IsFocused)
        //        {
        //            m_phoneKeyboard.IsFocused = false;
        //            Caller = m_phoneKeyboard.TypedCallNumber;

        //            phoneNumber = (from PhoneNumber in App.database.PhoneNumberSet
        //                           where PhoneNumber.Number == m_phoneKeyboard.TypedCallNumber
        //                           select PhoneNumber).FirstOrDefault();

        //            if (phoneNumber != null)
        //            {
        //                IncommingCall = new IncomingCallEntry(phoneNumber);
        //                this.Contact = phoneNumber.CallingPerson;

        //                var calendarId = SipClientSettings.Current.Calendar.Id; // Ensure this is the correct property for the calendar's ID
        //                try
        //                {

        //                    List<Microsoft.Graph.Models.Event> events = (await App.GraphClient.Me.Calendars[calendarId].Events.GetAsync(requestConfiguration =>
        //                    {
        //                        requestConfiguration.QueryParameters.Filter = $"start/dateTime ge '{DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss")}' and subject eq '{Contact.Name}'";

        //                    })).Value;

        //                    this.Contact.Events = events;

        //                    foreach (var m_event in events)
        //                    {
        //                        //await App.GraphClient.Me.Calendars[calendarId].Events[m_event.Id].DeleteAsync();
        //                    }

        //                }
        //                catch (Exception error)
        //                {

        //                }

        //                this.CurrentCaller = phoneNumber.CallingPerson; ;
        //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerName)));

        //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Caller)));
        //                _CallerName = null;
        //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerName)));
        //                _Address = null;
        //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Address)));

        //                _Email = null;
        //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Email)));

        //                _Company = null;
        //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Company)));

        //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallID)));
        //                _ListOfCalls = null;
        //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListOfCalls)));

        //                phoneTab.Visibility = Visibility.Collapsed;

        //            }

        //        }


        //    }

        //}

        internal void VisibleButtonsOnCall(bool onCall)
        {
            if (!MainThread.IsMainThread)
            {
                MainThread.BeginInvokeOnMainThread(
                    () => VisibleButtonsOnCall(onCall));
                return;
            }

            if (onCall)
            {
                // Connected call
                AnswerVisibility = false;
                CallVisibility = false;

                EndOfCallVisibility = true;
                TransferCallVisibility = true;
            }
            else
            {
                // Idle
                AnswerVisibility = false;
                CallVisibility = true;

                EndOfCallVisibility = false;
                TransferCallVisibility = false;
            }

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionButtonVisibility)));

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionButtonCaption)));
        }


        //internal void VisibleButtonsOnCall(bool onCall)
        //{
        //    if (onCall)
        //    {
        //        //AnswerVisibility = Visibility.Collapsed;
        //        //CallVisibility = Visibility.Collapsed;
        //        //  ActionButtonVisibility = Visibility.Collapsed;
        //        EndOfCallVisibility = true;
        //        TransferCallVisibility = true;

        //    }
        //    else
        //    {
        //        //AnswerVisibility = Visibility.Visible;
        //        //CallVisibility = Visibility.Visible;
        //        //ActionButtonVisibility = Visibility.Visible;
        //        EndOfCallVisibility = false;
        //        TransferCallVisibility = false;

        //    }
        //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionButtonVisibility)));

        //}


        //protected override void OnSourceInitialized(EventArgs e)
        //{
        //    base.OnSourceInitialized(e);
        //    WindowHandleCreated?.Invoke(this, EventArgs.Empty);
        //}

        internal void CallEnded(ICall arg)
        {





            //AnswerVisibility = Visibility.Collapsed;
            //EndOfCallVisibility = Visibility.Collapsed;
            //TransferCallVisibility = Visibility.Collapsed;
            ////endRecord();
            //CallVisibility = Visibility.Visible;
            if (CallingTask != null && CallNumbers.Count > 0)
            {
                Caller = CallNumbers.FirstOrDefault();
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Caller)));
            }

        }


        private void SafeEndMediaStream()
        {

            App.KeepLogFile("SafeEndMediaStream ENTER");
            if (_mediaStreamEnded)
            {
                App.KeepLogFile("SafeEndMediaStream SKIPPED");
                return;
            }
            _callLifecycleCompleted = true;

            _mediaStreamEnded = true;

            App.KeepLogFile("Calling EndOfMediaStream()");
            EndOfMediaStream();
        }

        private string _completedCustomerName;
        private string _completedPhoneNumber;
        public void HandleCallEnded(ICall call)
        {
            if (call == null || SipCall?.CallID != call.CallID)
                return;

            App.KeepLogFile($"[SOFTPHONE CALL ENDED] CallID={call.CallID}");

            CallIsActive = false;

            _completedCustomerName = _CallerName;
            _completedPhoneNumber = Caller;

            // Start post-call AI processing.
            SafeEndMediaStream();

            // Reset only the visible call controls.
            long generation = Interlocked.Read(ref _callUiGeneration);
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (!IsCurrentCallUiSession(generation))
                    return;
                ResetCallControls();
            });
        }

        //public void HandleCallEnded(ICall call)
        //{
        //    if (call == null || SipCall?.CallID != call.CallID)
        //        return;

        //    App.KeepLogFile(
        //        $"[SOFTPHONE CALL ENDED] CallID={call.CallID}");

        //    CallIsActive = false;

        //    // Start post-call processing.
        //    SafeEndMediaStream();

        //    // Do not clear customer information yet.
        //    // Do not reset the screen yet.
        //}

        private AudioCaptureHelper micHelper;
        private SpeakerCaptureHelper speakerHelper;
        private CancellationTokenSource audioLoopCts;

        public ICall currCall { get; set; }
        public CallerData CallerData { get; private set; }
        public bool CallIsActive = false;
        bool RecordCall = false;
        internal void CallAnswered(ICall arg)
        {


            App.KeepLogFile($"[CALL START] CallAnswered window={GetHashCode()} call={arg.CallID} ");

            EnsureOrchestrator();

            //SIPPhone.CallAnswered -= SIPPhone_CallAnswered; 
            //SIPPhone.CallAnswered += SIPPhone_CallAnswered; 
            //SIPPhone.CallEnded -= SIPPhone_CallEnded; 
            //SIPPhone.CallEnded += SIPPhone_CallEnded;

            _callLifecycleCompleted = false;

            VisibleButtonsOnCall(true);
            _recognitionStopped = false;
            _mediaStreamEnded = false;
            CallIsActive = true;
            currCall = arg;


            // ✅ Start Azure STT (you already do this)
            App.KeepLogFile($"[CALL ANSWERED] CallID={arg.CallID}, " + $"SpeechTime={SipClientSettings.Current.SpeechTime}");

            if (SipClientSettings.Current.SpeechTime > 0)
            {
                _ = StartMediaStreamSafeAsync();
            }
            else
            {
                App.KeepLogFile("[STT] Disabled: SpeechTime <= 0");
            }
            //if (SipClientSettings.Current.SpeechTime > 0)
            //{
            //    _ = StartMediaStream();
            //}

            // ✅ Create audio capture helpers
            string inDeviceName = SipClientSettings.Current.AudioInDevice?.name;
            string outDeviceName = SipClientSettings.Current.AudioOutDevice?.name;

            //(App.Current as App).KeepLogFile($"MIC_HELPER CREATE {GetHashCode()}");
            //micHelper = new AudioCaptureHelper(inDeviceName);

            //(App.Current as App).KeepLogFile($"SPEAKER_HELPER CREATE {GetHashCode()}");
            //speakerHelper = new SpeakerCaptureHelper(outDeviceName);


            micHelper = new AudioCaptureHelper(inDeviceName);
            try
            {
                speakerHelper = new SpeakerCaptureHelper(outDeviceName);
            }
            catch (Exception ex)
            {

                App.KeepLogFile(ex.ToString());
            }



            // ✅ Start audio pumping loop
            audioLoopCts = new CancellationTokenSource();
            var ct = audioLoopCts.Token;

            Task.Run(async () =>
            {
                try
                {
                    while (!ct.IsCancellationRequested && CallIsActive)
                    {
                        try
                        {
                            var micChunk = micHelper?.GetNextChunk();
                            if (micChunk != null)
                            {
                                WriteAgentStream(micChunk);
                            }

                            var speakerChunk = speakerHelper?.GetNextChunk();
                            if (speakerChunk != null)
                            {
                                WriteCustomerStream(speakerChunk);
                            }
                        }
                        catch (Exception ex)
                        {

                            App.KeepLogFile("[AUDIO LOOP ERROR] " + ex.Message);
                        }

                        await Task.Delay(10, ct); // low latency
                    }
                }
                catch (Exception error)
                {

                    App.KeepLogFile("[AUDIO LOOP] cancelled");
                }
                finally
                {
                    App.KeepLogFile("AUDIO LOOP EXIT");
                }
            }, ct);



            if (!string.IsNullOrWhiteSpace(SipClientSettings.Current.CalendarID))
            {
                MainThread.BeginInvokeOnMainThread(() => ShowCalendarFirstAvailable());
            }


            //MessageBox.Show("Call answered");
            string callId = arg?.CallID.ToString();
            string number = arg?.CallNumber;

            if (callId != null)
            {

                if (IncommingCall != null)
                {
                    //IncommingCall.CallEntity.CallUID = callId;
                    IncommingCall.CallEntity.PjSipCallId = arg.CallID;
                    if (string.IsNullOrEmpty(IncommingCall.CallEntity.CallingNumber))
                        IncommingCall.CallEntity.CallingNumber = number;
                    IncommingCall.CallerId = number;
                    IncommingCall.Αnswered = true;
                }
                //TransferCallVisibility = Visibility.Visible;




            }


        }

        // Pseudocode plan:
        // 1. Override OnSourceInitialized in the SoftPhone class (Window).
        // 2. Raise a custom event or call a method when the window handle is created.
        // 3. Optionally, provide an event for external subscribers.

        public event EventHandler WindowHandleCreated;

        private async Task StartMediaStreamSafeAsync()
        {
            try
            {
                App.KeepLogFile("[STT] START REQUESTED");

                await StartMediaStream();

                App.KeepLogFile("[STT] START COMPLETED");
            }
            catch (Exception ex)
            {
                App.KeepLogFile("[STT START ERROR] " + ex);

                lock (_mediaLock)
                {
                    _sttStarted = false;
                }
            }
        }

        private async void EventsBtn_Click(object sender, EventArgs e)
        {

            //try
            //{
            //    var calendar = await(App.Current as App).GetCalendar(this);

            //    var calendarId = calendar.Id;

            //    DateSelectorWindow.Test(calendarId);
            //}
            //catch (Exception error)
            //{


            //}



            var events = this.Contact.Events as List<CalendarEvent>;
            if (events?.Count > 0)
            {
                var callerData = CallerData;
                if (CallerData == null)
                    callerData = new CallerData() { CallerPhoneNumber = Caller };
                var page = new CalendarEvents(callerData, Contact)
                {
                    calendarId = calendarId,
                    Events = events
                };

                await Application.Current.MainPage.Navigation.PushModalAsync(page);


                //CalendarEvents calendarEventsWindow = new CalendarEvents(callerData, Contact);
                //calendarEventsWindow.calendarId = calendarId;
                //calendarEventsWindow.Events = events;


                //calendarEventsWindow.Owner = this;
                //calendarEventsWindow.ShowInTaskbar = false;
                //calendarEventsWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;

                //calendarEventsWindow.ShowDialog();

            }
        }
        private readonly SemaphoreSlim _sipSync = new SemaphoreSlim(1, 1);
        private async Task SipSafe(Func<Task> action)
        {
            await _sipSync.WaitAsync();

            try
            {
                PjWrapperApi.pj_register_current_thread();

                await action();
            }
            finally
            {
                _sipSync.Release();
            }
        }
        private void SafeSip(Action action)
        {
            if (MainThread.IsMainThread)
            {
                // ✅ already on UI thread → DO NOT Invoke again
                EnsureThread();
                action();
            }
            else
            {
                // ✅ coming from background/SIP thread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    EnsureThread();
                    action();
                });
            }
        }
        //        private void HoldMainCall()
        //        {
        //            var mainCall = currCall;

        //            if (mainCall == null)
        //            {
        //#if DEBUG
        //                Console.WriteLine("❌ No active call");
        //#endif
        //                return;
        //            }

        //            try
        //            {



        //                SafeSip(() =>
        //                {
        //#if DEBUG
        //                    Console.WriteLine($"⏸️ HOLD call {mainCall.CallID}");
        //#endif
        //                    SIPPhone.Hold(mainCall);
        //                });



        //                _ = Task.Run(async () =>
        //                {
        //                    await Task.Delay(200);
        //                    Console.WriteLine("✅ HOLD requested");
        //                });

        //            }
        //            catch (Exception ex)
        //            {
        //                Console.WriteLine("❌ HOLD failed: " + ex.Message);
        //            }
        //        }


        private async void CancelWarmTransfer()
        {
            try
            {
                if (!warmTransferActive)
                    return;

                if (consultCall != null)
                {
                    var callB = consultCall;
                    consultCall = null;
                    SafeSip(() => SIPPhone.Hangup(callB));
                }
                // Return to the customer
                SafeSip(() =>
                {
                    warmTransferActive = false;
                    isConsultActive = false;
                    SIPPhone.Unhold(currCall);
                    VisibleButtonsOnCall(true);


                });


                warmTransferActive = false;

                //TransferCallVisibility = Visibility.Collapsed;

                App.KeepLogFile("❌ Transfer cancelled");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Cancel transfer error: {ex.Message}", "OK");
            }
        }


        private async void CompleteWarmTransfer()
        {
            try
            {
                if (mainCall == null || consultCall == null)
                    return;
                App.KeepLogFile("✅ Completing transfer");

                var CallA = mainCall;
                var CallB = consultCall;
                _isTransferring = true;

                SIPPhone.CompleteTransfer(consultUri);



                consultCall = null;
                VisibleButtonsOnCall(false);
                warmTransferActive = false;
                isConsultActive = false;

                TransferCallVisibility = false;
            }
            catch (Exception ex)
            {
                //MessageBox.Show("Complete transfer error: " + ex.Message);
                await DisplayAlert("Error", $"Complete transfer error: {ex.Message}", "OK");
            }
            finally
            {

                _isTransferring = false;


                App.KeepLogFile("✅ TRANSFER FLOW COMPLETED");

            }

        }
        //private void WarmTransfer(ICall currCall)
        //{
        //    // 1. HOLD στο τρέχον call
        //    SIPPhone.Hold(currCall);
        //    warmTransferActive = true;

        //    // 2. Άνοιγμα νέου SoftPhone dialog για το consult call
        //    SoftPhone transferDialog = new SoftPhone(currCall);
        //    transferDialog.Owner = this;
        //    transferDialog.ShowInTaskbar = false;
        //    transferDialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;

        //    bool? result = transferDialog.ShowDialog();

        //    if (result == false)
        //    {
        //        // Agent pressed CANCEL
        //        SIPPhone.Unhold(currCall);
        //        warmTransferActive = false;
        //    }
        //    else
        //    {
        //        // Agent pressed COMPLETE transfer
        //        this.Close(); // close current softphone, transferDialog handles xfer
        //    }
        //}

        //        private void WarmTransfer(ICall currCall)
        //        {
        //            pj.CallOpParam param = new pj.CallOpParam(true);
        //            (currCall as pj.Call)?.setHold(param);


        //            SoftPhone warmTransferSoftPhone = new SoftPhone(currCall);
        //            warmTransferSoftPhone.Owner = this;
        //            warmTransferSoftPhone.ShowInTaskbar = false;
        //            warmTransferSoftPhone.WindowStartupLocation = WindowStartupLocation.CenterOwner;


        //            if (warmTransferSoftPhone.ShowDialog() == false)
        //            {

        //                var info = (currCall as pj.Call).getInfo();
        //#if DEBUG
        //                Console.WriteLine(info.remoteContact);
        //                Console.WriteLine(info.media[0].status);
        //#endif

        //                //if (info.mediaStatus == pj.pjmedia_call_media_status.PJSUA_CALL_MEDIA_LOCAL_HOLD)
        //                //{
        //                //    // Proceed to unhold
        //                //}


        //                //(currCall as pj.Call)?.updateMedia();
        //                try
        //                {

        //                    //var info = (currCall as pj.Call).getInfo();

        //                    AnswerVisibility = Visibility.Collapsed;
        //                    EndOfCallVisibility = Visibility.Visible;
        //                    TransferCallVisibility = Visibility.Visible;

        //                    ResumeCall(currCall as pj.Call);



        //                }
        //                catch (Exception ex)
        //                {
        //#if DEBUG
        //                    Console.WriteLine("Failed to resume call: " + ex.Message);
        //#endif
        //                }
        //            }
        //            else
        //            {
        //                Close();
        //            }


        //        }

        //        public static bool ResumeCall(pj.Call call)
        //        {
        //            try
        //            {
        //                var info = call.getInfo();

        //                // Check if any media stream is locally held
        //                bool isHeld = info.media.Any(m => m.status == pj.pjsua_call_media_status.PJSUA_CALL_MEDIA_LOCAL_HOLD);

        //                if (!isHeld)
        //                {
        //#if DEBUG
        //                    Console.WriteLine("[ResumeCall] Call is not in LOCAL_HOLD state.");
        //#endif
        //                    return false;
        //                }

        //                // Prepare CallOpParam with default media settings
        //                var param = new pj.CallOpParam(true); // true = use default media config

        //                // Optional: explicitly set UNHOLD flag if your binding supports it
        //                param.opt.flag = (uint)pj.pjsua_call_flag.PJSUA_CALL_UNHOLD;

        //                // Send re-INVITE to resume media
        //                call.reinvite(param);


        //#if DEBUG
        //                Console.WriteLine("[ResumeCall] Sent re-INVITE to resume call.");
        //#endif
        //                return true;
        //            }
        //            catch (Exception ex)
        //            {
        //#if DEBUG
        //                Console.WriteLine($"[ResumeCall] Error resuming call: {ex.Message}");
        //#endif
        //                return false;
        //            }
        //        }


        public string CallerLink
        {
            get
            {
                return CallerData?.CallerDataUrl;
            }
            set { }
        }
        public string CallerExtraInfo { get => CallerData?.CallerInfoText; set { } }

        public PushAudioInputStream AgentStream { get; private set; }
        public PushAudioInputStream CustomerStream { get; private set; }
        public string InitialSystemText { get; private set; }
        public double ConsumingTimeInSeconds { get; private set; }
        private StringBuilder ConversationText = new StringBuilder();
        public string ConversationSummary { get; private set; }
        public string calendarId { get; private set; }

        private SpeechRecognizer agentRecognizer;
        private SpeechRecognizer customerRecognizer;


        private async void Hyperlink_RequestNavigate(object sender, EventArgs e)
        {

            //Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            //e.Handled = true;

            if (CallerData == null || CallerData.CallerPhoneNumber != Caller)
            {
                CallerData = await App.CallerIDPlugin.GetCallerID(Caller);
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerExtraInfo)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerLink)));
            }

            if (CallerData != null)
            {
                string identity = CallingTask?.Identity;
                //App.CallerIDPlugin.CreateEvent(this, DateTime.Now, ref identity, CallerName, CallerData);
                //return;

                if (!string.IsNullOrWhiteSpace(CallerData.CallerDataUrl))
                {
                    //ProcessStartInfo psi = new ProcessStartInfo
                    //{
                    //    FileName = CallerData.CallerDataUrl,
                    //    UseShellExecute = true
                    //};
                    //Process.Start(psi);
                    await Launcher.Default.OpenAsync(CallerData.CallerDataUrl);
                }
                else
                {
                    await Navigation.PushModalAsync(new CallerDataPage(CallerData.CallerDataTable));


                    //Window callerDataWindow = new Views.CallerDataWindow(CallerData.CallerDataTable);
                    //callerDataWindow.Show();
                }
            }






        }

        private async void ShowCallerDataBtn_Click(object sender, EventArgs e)
        {
            if (CallerData == null || CallerData.CallerPhoneNumber != Caller)
            {
                CallerData = await App.CallerIDPlugin.GetCallerID(Caller);
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerExtraInfo)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerLink)));
            }

            if (CallerData != null)
            {
                string identity = CallingTask?.Identity;
                //App.CallerIDPlugin.CreateEvent(this, DateTime.Now, ref identity, CallerName, CallerData);
                //return;

                if (!string.IsNullOrWhiteSpace(CallerData.CallerDataUrl))
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = CallerData.CallerDataUrl,
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                }
                else
                {
                    var callerDataWindow = new Views.CallerDataPage(CallerData.CallerDataTable);
                    //callerDataWindow.Show();
                    await Navigation.PushAsync(callerDataWindow);
                }
            }

        }






        private CancellationTokenSource _llmCtsAgent = new CancellationTokenSource();


        // 2) Live LLM streaming to Ollama (cancelable), used for agent’s live answers
        // 2) Live LLM streaming to Ollama (cancelable), used for agent’s live answers
        //private async Task LiveAnswerFromOllamaAsync(string role, string userText)
        //{
        //    // cancel previous streaming to avoid queueing
        //    _llmCtsAgent.Cancel();
        //    _llmCtsAgent = new CancellationTokenSource();
        //    var ct = _llmCtsAgent.Token;

        //    HttpRequestMessage req = null;
        //    HttpResponseMessage resp = null;
        //    Stream stream = null;
        //    StreamReader reader = null;

        //    try
        //    {



        //        if (_ollamaMode == OllamaMode.Chat)
        //        {
        //            var payload = new
        //            {
        //                model = _liveModel,
        //                messages = new[] { new { role = "user", content = userText ?? " " } },
        //                stream = true,
        //                options = new { temperature = 0.3, top_p = 0.9, num_predict = 128, seed = 42, keep_alive = "10m" }
        //            };
        //            req = new HttpRequestMessage(HttpMethod.Post, "http://127.0.0.1:11434/api/chat")
        //            {
        //                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        //            };
        //        }
        //        else
        //        {
        //            // Fallback (and default): /api/generate with "prompt"
        //            var payload = new
        //            {
        //                model = _liveModel,
        //                prompt = userText ?? " ",
        //                stream = true,
        //                options = new { temperature = 0.3, top_p = 0.9, num_predict = 128, seed = 42, keep_alive = "10m" }
        //            };
        //            req = new HttpRequestMessage(HttpMethod.Post, "http://127.0.0.1:11434/api/generate")
        //            {
        //                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        //            };
        //        }

        //        // Console.WriteLine("OLLAMA REQUEST TO: " + req.RequestUri);
        //        // Console.WriteLine("OLLAMA BODY: " + await req.Content.ReadAsStringAsync());
        //        resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        //        resp.EnsureSuccessStatusCode();

        //        stream = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false);
        //        reader = new StreamReader(stream, Encoding.UTF8);

        //        var sb = new StringBuilder();
        //        string line;

        //        // Replace this block in LiveAnswerFromOllamaAsync:
        //        while (!reader.EndOfStream && !ct.IsCancellationRequested && (line = await reader.ReadLineAsync()) != null)
        //        {
        //            if (string.IsNullOrWhiteSpace(line))
        //                continue;

        //            JsonDocument doc = null;
        //            try
        //            {
        //                doc = JsonDocument.Parse(line);

        //                // Handle: { "message": { "role": "...", "content": "..." }, "done": false }
        //                if (doc.RootElement.TryGetProperty("message", out var msgNode) &&
        //                    msgNode.TryGetProperty("content", out var contentNode))
        //                {
        //                    var piece = contentNode.GetString();

        //                    if (!string.IsNullOrEmpty(piece))
        //                    {
        //                        sb.Append(piece);

        //                        lock (_streamBuffer)
        //                            _streamBuffer.Append(piece);

        //                        _uiStreamDebounce.Run(() =>
        //                        {
        //                            string toFlush;
        //                            lock (_streamBuffer)
        //                            {
        //                                toFlush = _streamBuffer.ToString();
        //                                _streamBuffer.Clear();
        //                            }

        //                            Application.Current.Dispatcher.BeginInvoke(
        //                                new Action(() => SipCall_OnAiChatResponse_ThrottledAppend(toFlush)),
        //                                DispatcherPriority.Render
        //                            );

        //                            return Task.CompletedTask;
        //                        });
        //                    }
        //                }

        //                // Handle: final marker  { "done": true }
        //                if (doc.RootElement.TryGetProperty("done", out var doneNode) &&
        //                    doneNode.GetBoolean() == true)
        //                {
        //                    break;
        //                }
        //            }
        //            catch (Exception ex)
        //            {
        //                 Console.WriteLine("Streaming JSON parse error: " + ex.Message);
        //                // do not swallow silently
        //            }
        //            finally
        //            {
        //                doc?.Dispose();
        //            }
        //        }

        //        // Final flush & checklist rebuild once
        //        var finalText = sb.ToString();
        //        Application.Current.Dispatcher.BeginInvoke(new Action(() =>
        //        {
        //            // Ensure any pending delta is painted
        //            SipCall_OnAiChatResponse_ThrottledAppend(string.Empty);
        //            // Now do the heavy step once
        //            SipCall_OnAiChatResponse(finalText, true);
        //        }), System.Windows.Threading.DispatcherPriority.Render);
        //    }
        //    catch (OperationCanceledException) { /* normal cancel */ }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine("Ollama streaming error: " + ex.Message);
        //    }
        //    finally
        //    {
        //        reader?.Dispose();
        //        stream?.Dispose();
        //        resp?.Dispose();
        //        req?.Dispose();
        //    }
        //}

        private enum OllamaMode { Unknown, Chat, Generate }
        private OllamaMode _ollamaMode = OllamaMode.Unknown;
        //private async Task DetectOllamaModeAsync(CancellationToken ct)
        //{
        //    // 1) Server reachable & log version (optional)
        //    using (var ping = await _http.GetAsync("http://127.0.0.1:11434/api/version", ct))
        //    {
        //        ping.EnsureSuccessStatusCode(); // throws if server isn’t up
        //        var version = await ping.Content.ReadAsStringAsync();
        //         Console.WriteLine($"[Ollama] Version: {version}");
        //    }

        //    // 2) Probe /api/chat (404 → fallback to /api/generate)
        //    var probe = new
        //    {
        //        model = _liveModel,
        //        messages = new[] { new { role = "user", content = "ping" } },
        //        stream = false
        //    };

        //    var req = new HttpRequestMessage(HttpMethod.Post, "http://127.0.0.1:11434/api/chat")
        //    {
        //        Content = new StringContent(JsonSerializer.Serialize(probe), Encoding.UTF8, "application/json")
        //    };

        //    using (var resp = await _http.SendAsync(req, ct))
        //    {
        //        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
        //        {
        //            _ollamaMode = OllamaMode.Generate;   // no /api/chat on this server → use /api/generate
        //             Console.WriteLine("[Ollama] Using /api/generate");
        //            return;
        //        }
        //        resp.EnsureSuccessStatusCode();
        //        _ollamaMode = OllamaMode.Chat;
        //         Console.WriteLine("[Ollama] Using /api/chat");
        //    }
        //}

        private Dictionary<string, string> _acronymMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Build a simple lookup like: alias -> canonical word (e.g., "κτίριο" -> "κτεο")
        private void BuildAcronymMapFromDomain(Domain domain)
        {
            _acronymMap.Clear();
            if (domain?.Acronyms == null) return;

            foreach (var ac in domain.Acronyms)
            {
                if (string.IsNullOrWhiteSpace(ac.Word)) continue;
                var canonical = ac.Word.Trim().ToLowerInvariant();
                foreach (var alias in ac.Aliases ?? Enumerable.Empty<string>())
                {
                    var a = (alias ?? "").Trim().ToLowerInvariant();
                    if (a.Length == 0) continue;
                    // Avoid overwriting if the same alias appears twice
                    if (!_acronymMap.ContainsKey(a))
                        _acronymMap[a] = canonical;
                }
            }
        }

        private bool ShouldIgnoreUtterance(SpeechRecognitionEventArgs e, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return true;

            string s = text.Trim();

            // ✅ Accept ALL normal Greek short words (ναι, όχι, έλα, παρακαλώ)
            // These are legitimate speech units and MUST NOT be filtered.
            if (s.Length >= 2 && s.All(char.IsLetter))
                return false;

            // ✅ Accept if it contains ANY space (multi-word always legit)
            if (s.Contains(" "))
                return false;

            // ✅ Accept digits or mixed alphanumerics (plates etc)
            if (s.Any(char.IsDigit))
                return false;

            // ✅ Accept anything with duration > 150ms
            if (e.Result.Duration.TotalMilliseconds > 150)
                return false;

            // ❌ Only reject truly empty or <80ms noise
            return e.Result.Duration.TotalMilliseconds < 80;
        }

        private double ComputeRms(byte[] buffer)
        {
            if (buffer == null || buffer.Length == 0) return 0;

            double sumSquares = 0;
            for (int i = 0; i < buffer.Length; i += 2)  // 16-bit audio
            {
                short sample = BitConverter.ToInt16(buffer, i);
                double normalized = sample / 32768.0;
                sumSquares += normalized * normalized;
            }

            return Math.Sqrt(sumSquares / (buffer.Length / 2));
        }

        private string FixAcronyms(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text;
            // Work on lower-case (you already normalize Greek elsewhere)
            var t = text.ToLowerInvariant();

            // Replace every alias that appears in the text with its canonical word
            foreach (var kv in _acronymMap)
            {
                // kv.Key = alias, kv.Value = canonical (e.g., "κτίριο" => "κτεο")
                if (t.Contains(kv.Key))
                    t = t.Replace(kv.Key, kv.Value);
            }

            return t;
        }


        public void FlushAgentBuffer()
        {
            if (_agentWritePos > 0)
            {

                // Create trimmed array of exactly the valid size
                var finalData = new byte[_agentWritePos];
                Buffer.BlockCopy(_agentRing, 0, finalData, 0, _agentWritePos);

                AgentStream.Write(finalData);   // ✔ Azure PushAudioInputStream API
                _agentWritePos = 0;

            }
        }

        public void FlushCustomerBuffer()
        {
            if (_customerWritePos > 0)
            {

                var finalData = new byte[_customerWritePos];
                Buffer.BlockCopy(_customerRing, 0, finalData, 0, _customerWritePos);

                CustomerStream.Write(finalData);   // ✔ correct stream
                _customerWritePos = 0;

            }
        }

        private bool _sttStarted = false;
        private static readonly byte[] Silence20ms16k = new byte[640]; // 20ms @16kHz mono PCM16

        void WireRecognizerDiagnostics(SpeechRecognizer r, string tag)
        {
            r.SessionStarted += (_, __) =>
            {

                App.KeepLogFile($"{tag} session started");
            };
            r.SessionStopped += (_, __) =>
            {
                App.KeepLogFile($"{tag} session stopped");
            };
            r.Canceled += (_, e) =>
            {
                App.KeepLogFile($"***** {tag} WireRecognizerDiagnostics - CANCELED *****");

                App.KeepLogFile($"WireRecognizerDiagnostics Reason={e.Reason}");

                App.KeepLogFile($"WireRecognizerDiagnostics ErrorCode={e.ErrorCode}");

                App.KeepLogFile($"WireRecognizerDiagnostics Details={e.ErrorDetails}");
            };
        }

        private bool _recognizersAttached = false;
        // Toggle to fully disable the legacy Extractor path
        //private const bool UseExtractor = false;


        //// ===== TURN ASSEMBLER (groups micro‑UTTs into coherent turns) =====
        //private sealed class TurnAssembler
        //{
        //    // If same speaker continues within this gap, we merge as one turn
        //    private readonly TimeSpan _maxGap = TimeSpan.FromMilliseconds(350);
        //    // Safety flush window so an open turn won't linger forever
        //    private readonly TimeSpan _maxHold = TimeSpan.FromMilliseconds(1200);

        //    private string _currSpeaker = null;
        //    private readonly System.Text.StringBuilder _buff = new System.Text.StringBuilder();

        //    public bool HasOpenTurn => _currSpeaker != null && _buff.Length > 0;

        //    private long _turnStartSample = 0;
        //    private long _lastSamplePos = 0;
        //    public (string speaker, string text, long startSample, long endSample)? Add(UtteranceEvent ev)
        //    {
        //        // Speaker normalization
        //        var spk = ev.Speaker?.ToLowerInvariant();

        //        // CASE 1: Agent → Customer immediate handoff (forced boundary)
        //        if (_currSpeaker != null &&
        //            _currSpeaker.Equals("agent", StringComparison.OrdinalIgnoreCase) &&
        //            spk == "customer")
        //        {
        //            // close agent turn
        //            var complete = (_currSpeaker, _buff.ToString(), _turnStartSample, _lastSamplePos);

        //            _currSpeaker = spk;
        //            _turnStartSample = ev.SamplePos;
        //            _lastSamplePos = ev.SamplePos;
        //            _buff.Clear().Append(ev.Text);

        //            return complete;
        //        }
        //        // ✅ CASE 1B: Customer → Agent immediate handoff (forced boundary)
        //        if (_currSpeaker != null &&
        //            _currSpeaker.Equals("customer", StringComparison.OrdinalIgnoreCase) &&
        //            spk == "agent")
        //        {
        //            var complete = (_currSpeaker, _buff.ToString(), _turnStartSample, _lastSamplePos);
        //            _currSpeaker = spk;
        //            _turnStartSample = ev.SamplePos;
        //            _lastSamplePos = ev.SamplePos;
        //            _buff.Clear().Append(ev.Text);
        //            return complete;
        //        }
        //        // CASE 2: First ever utterance
        //        if (_currSpeaker == null)
        //        {
        //            _currSpeaker = spk;
        //            _turnStartSample = ev.SamplePos;
        //            _lastSamplePos = ev.SamplePos;
        //            _buff.Clear().Append(ev.Text);
        //            return null;
        //        }

        //        // CASE 3: Same speaker?
        //        bool same = _currSpeaker.Equals(spk, StringComparison.OrdinalIgnoreCase);

        //        var gapSamples = ev.SamplePos - _lastSamplePos;
        //        var gapMs = (gapSamples / 16000.0) * 1000.0;

        //        if (same && gapMs <= _maxGap.TotalMilliseconds)
        //        {
        //            _buff.Append(' ').Append(ev.Text);
        //            _lastSamplePos = ev.SamplePos;
        //            return null;
        //        }

        //        // CASE 4: Speaker changed or gap too large → close turn
        //        var completed = (_currSpeaker, _buff.ToString(), _turnStartSample, _lastSamplePos);

        //        _currSpeaker = spk;
        //        _turnStartSample = ev.SamplePos;
        //        _lastSamplePos = ev.SamplePos;
        //        _buff.Clear().Append(ev.Text);

        //        return completed;
        //    }

        //    /// <summary>
        //    /// Add a time-ordered utterance (must come after sorting by StartUtc).
        //    /// Returns a completed turn when a boundary is detected; otherwise null.
        //    /// </summary>
        //    //public (string speaker, string text, long startSample, long endSample)? Add(UtteranceEvent ev)
        //    //{
        //    //    if (_currSpeaker == "agent" && ev.Speaker == "customer")
        //    //    {
        //    //        // FORCE close agent turn
        //    //        var complete = (_currSpeaker, _buff.ToString(), _turnStart, _lastEnd);
        //    //        _currSpeaker = ev.Speaker;
        //    //        _turnStart = ev.EndUtc;
        //    //        _lastEnd = ev.EndUtc;
        //    //        _buff.Clear().Append(ev.Text);
        //    //        return complete;
        //    //    }

        //    //    if (_currSpeaker == null)
        //    //    {
        //    //        _currSpeaker = ev.Speaker;
        //    //        _turnStart = ev.EndUtc;
        //    //        _lastEnd = ev.EndUtc;
        //    //        _buff.Clear().Append(ev.Text);
        //    //        return null;
        //    //    }

        //    //    bool sameSpeaker = string.Equals(_currSpeaker, ev.Speaker, StringComparison.OrdinalIgnoreCase);
        //    //    var gap = ev.EndUtc - _lastEnd;
        //    //    gap = TimeSpan.Zero;

        //    //    if (sameSpeaker && gap <= _maxGap)
        //    //    {
        //    //        _buff.Append(' ').Append(ev.Text);
        //    //        _lastEnd = ev.EndUtc;
        //    //        return null;
        //    //    }

        //    //    // boundary → close current, then start new
        //    //    var completed = (_currSpeaker, _buff.ToString(), _turnStart, _lastEnd);

        //    //    _currSpeaker = ev.Speaker;
        //    //    _turnStart = ev.EndUtc;
        //    //    _lastEnd = ev.EndUtc;
        //    //    _buff.Clear().Append(ev.Text);

        //    //    return completed;
        //    //}

        //    /// <summary>
        //    /// Flush an open turn if it has been idle (> _maxHold).
        //    /// Call this periodically (e.g., each loop).
        //    /// </summary>
        //    //public (string speaker, string text, DateTime startUtc, DateTime endUtc)? ForceFlush(DateTime nowUtc)
        //    //{
        //    //    if (!HasOpenTurn) return null;
        //    //    if (nowUtc - _lastEnd >= _maxHold)
        //    //    {
        //    //        var completed = (_currSpeaker, _buff.ToString(), _turnStart, _lastEnd);
        //    //        _currSpeaker = null;
        //    //        _buff.Clear();
        //    //        return completed;
        //    //    }
        //    //    return null;
        //    //}
        //    public (string speaker, string text, long startSample, long endSample)? ForceFlush(long nowSample)
        //    {
        //        if (!HasOpenTurn) return null;

        //        var gapSamples = nowSample - _lastSamplePos;
        //        var gapMs = (gapSamples / 16000.0) * 1000.0;

        //        if (gapMs >= _maxHold.TotalMilliseconds)
        //        {
        //            var completed = (_currSpeaker, _buff.ToString(), _turnStartSample, _lastSamplePos);
        //            _currSpeaker = null;
        //            _buff.Clear();
        //            return completed;
        //        }
        //        return null;
        //    }
        //    public (string speaker, string text, long startSample, long endSample)? FinalFlush()
        //    {
        //        if (!HasOpenTurn) return null;
        //        var completed = (_currSpeaker, _buff.ToString(), _turnStartSample, _lastSamplePos);
        //        _currSpeaker = null;
        //        _buff.Clear();
        //        return completed;
        //    }
        //    /// <summary>
        //    /// Final flush at shutdown/end-of-call.
        //    /// </summary>
        //    //public (string speaker, string text, DateTime startUtc, DateTime endUtc)? FinalFlush()
        //    //{
        //    //    if (!HasOpenTurn) return null;
        //    //    var completed = (_currSpeaker, _buff.ToString(), _turnStart, _lastEnd);
        //    //    _currSpeaker = null;
        //    //    _buff.Clear();
        //    //    return completed;
        //    //}
        //}
        // --- Turn consumer lifecycle (ordering + turns) ---
        private CancellationTokenSource _turnCts;   // created in StartMediaStream, canceled in EndOfMediaStream
        private Task _turnConsumerTask;             // the background ordered-consumer task

        private readonly object _mediaLock = new object();
        private DateTime _lastStart = DateTime.MinValue;
        private readonly ConcurrentDictionary<long, byte> _idsPending = new ConcurrentDictionary<long, byte>();

        bool _mediaStarted = false;


        private string _agentStatus = "Stopped";
        public string AgentStatus
        {
            get => _agentStatus;
            set
            {
                _agentStatus = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(AgentStatus)));
            }
        }

        private string _customerStatus = "Stopped";
        public string CustomerStatus
        {
            get => _customerStatus;
            set
            {
                _customerStatus = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(CustomerStatus)));
            }
        }



        public async Task StartMediaStream()
        {
            if (SipClientSettings.Current.SpeechTime <= 0)
            {
                App.KeepLogFile($"[STT] Disabled because SpeechTime={SipClientSettings.Current.SpeechTime}");
                return;
            }
            _mediaStarted = true;
            App.KeepLogFile($"StartMediaStream window={GetHashCode()}");
            App.KeepLogFile($"[STT] StartMediaStream ENTER " + $"Window={GetHashCode()} " + $"Started={_mediaStarted}");


            // ✅ 1. Debounce FIRST (prevents rapid re-entry from transfer events)


            if ((DateTime.UtcNow - _lastStart).TotalMilliseconds < 500)
            {
                App.KeepLogFile("[STT] Ignoring rapid restart");
                return;
            }
            startCallTime = DateTime.Now;
            _lastStart = DateTime.UtcNow;

            lock (_mediaLock)
            {
                App.KeepLogFile($"[STT] LOCK ENTER " + $"Window={GetHashCode()} " + $"sttStarted={_sttStarted}");
                if (_sttStarted)
                {
                    App.KeepLogFile($"[STT] StartMediaStream() called again — SKIPPING (already started)");
                    return;
                }
                _sttStarted = true;
                App.KeepLogFile($"[STT] SET _sttStarted=true " + $"Window={GetHashCode()}");

            }
            var oldAgent = agentRecognizer;
            agentRecognizer = null;

            if (oldAgent != null)
            {
                try { await oldAgent.StopContinuousRecognitionAsync(); } catch { }

                try { oldAgent.Dispose(); App.KeepLogFile("AGENT DISPOSED"); } catch (Exception ex) { App.KeepLogFile("AGENT DISPOSE FAILED " + ex); }
            }


            var oldCustomer = customerRecognizer;
            customerRecognizer = null;

            if (oldCustomer != null)
            {
                try { await oldCustomer.StopContinuousRecognitionAsync(); } catch { }
                try { oldCustomer.Dispose(); App.KeepLogFile("CUSTOMER DISPOSED"); } catch (Exception ex) { App.KeepLogFile("CUSTOMER DISPOSE FAILED " + ex); }
            }

            //if (agentRecognizer != null)
            //{
            //    try { await agentRecognizer.StopContinuousRecognitionAsync(); } catch { }
            //    agentRecognizer.Dispose();
            //    agentRecognizer = null;
            //}

            //if (customerRecognizer != null)
            //{
            //    try { await customerRecognizer.StopContinuousRecognitionAsync(); } catch { }
            //    customerRecognizer.Dispose();
            //    customerRecognizer = null;
            //}


            //if (_sttStarted)
            //{
            //    (App.Current as App).KeepLogFile("[STT] StartMediaStream() called again — SKIPPING (already started)");
            //    _sttStarted = false;

            //}
            //_sttStarted = true;


            // 0) System prompt pulled exactly like you already do today
            InitialSystemText = SipClientSettings.Current.GetPropertyValue("InitiateAI");
            if (App.CallerIDPlugin != null)
                InitialSystemText = App.CallerIDPlugin.GetSettingsProperty("InitiateAI");



            App.KeepLogFile($"SpeechKey={AzureAIConfig.SpeechApiKey}");
            App.KeepLogFile($"Region={AzureAIConfig.SpeechRegion}");
            // CUSTOMER recognizer config (IVR + remote customer)
            var speechConfigCustomer = SpeechConfig.FromSubscription(AzureAIConfig.SpeechApiKey, AzureAIConfig.SpeechRegion);
            speechConfigCustomer.SpeechRecognitionLanguage = AzureAIConfig.SpeechRecognitionLanguage;
            speechConfigCustomer.SetProperty("SpeechServiceConnection_InitialSilenceTimeoutMs", "400");
            speechConfigCustomer.SetProperty("SpeechServiceConnection_EndSilenceTimeoutMs", "800");   // ✅ FIX FOR IVR
            speechConfigCustomer.SetProperty("SpeechServiceConnection_KeepConnectionOpen", "true");
            speechConfigCustomer.SetProperty("SpeechServiceResponse_StablePartialResultThreshold", "0");

            // AGENT recognizer config (microphone → fast segmentation)
            var speechConfigAgent = SpeechConfig.FromSubscription(AzureAIConfig.SpeechApiKey, AzureAIConfig.SpeechRegion);
            speechConfigAgent.SpeechRecognitionLanguage = AzureAIConfig.SpeechRecognitionLanguage;
            speechConfigAgent.SetProperty("SpeechServiceConnection_InitialSilenceTimeoutMs", "400");
            speechConfigAgent.SetProperty("SpeechServiceConnection_EndSilenceTimeoutMs", "100");     // ✅ FAST FOR AGENT
            speechConfigAgent.SetProperty("SpeechServiceConnection_KeepConnectionOpen", "true");
            speechConfigAgent.SetProperty("SpeechServiceResponse_StablePartialResultThreshold", "0");


            // 1) Azure Speech config — tuned for quick finalization
            //var speechConfig = SpeechConfig.FromSubscription("e16dce5bc6f1466fb5c8452ee3cecddf", "francecentral");
            //speechConfig.SpeechRecognitionLanguage = "el-GR";

            //// Lower segment end logic so finals arrive faster (tweak if needed)
            //speechConfig.SetProperty("SpeechServiceConnection_InitialSilenceTimeoutMs", "400");
            //speechConfig.SetProperty("SpeechServiceConnection_EndSilenceTimeoutMs", "250");      
            //////speechConfig.SetProperty("SpeechServiceConnection_SegmentationSilenceTimeoutMs", "200"); // 0.2s
            /////speechConfig.SetProperty("SpeechServiceConnection_EnableAudioLogging", "false");
            //speechConfig.SetProperty("SpeechServiceConnection_KeepConnectionOpen", "true");
            //speechConfig.SetProperty("SpeechServiceResponse_StablePartialResultThreshold", "0");


            // 2) Push streams in PCM16/16k/mono — matches your audio paths
            //var fmt = AudioStreamFormat.GetWaveFormatPCM(16000, 16, 1);
            //AgentStream = AudioInputStream.CreatePushStream(fmt);
            //CustomerStream = AudioInputStream.CreatePushStream(fmt);

            var agentFmt = AudioStreamFormat.GetWaveFormatPCM(16000, 16, 1);
            var customerFmt = AudioStreamFormat.GetWaveFormatPCM(48000, 16, 1);

            AgentStream = AudioInputStream.CreatePushStream(agentFmt);
            CustomerStream = AudioInputStream.CreatePushStream(customerFmt);



            var agentAudioConfig = AudioConfig.FromStreamInput(AgentStream);
            var customerAudioConfig = AudioConfig.FromStreamInput(CustomerStream);


            //var agentConfig = SpeechConfig.FromSubscription(AzureAIConfig.SpeechApiKey, AzureAIConfig.SpeechRegion);
            //var customerConfig = SpeechConfig.FromSubscription("e16dce5bc6f1466fb5c8452ee3cecddf", "francecentral");

            //agentConfig.SpeechRecognitionLanguage = "el-GR";
            //customerConfig.SpeechRecognitionLanguage = "el-GR";





            App.KeepLogFile($"[STT] CREATE CUSTOMER " + $"Window={GetHashCode()}");
            // For CUSTOMER recognizer:
            customerRecognizer = new SpeechRecognizer(speechConfigCustomer, customerAudioConfig);
            customerRecognizer.Recognizing += (s, e) =>
            {
                if (e.Result.Reason != ResultReason.RecognizingSpeech) return;

                var txt = e.Result.Text;
                if (string.IsNullOrWhiteSpace(txt)) return;

                // enqueue a visual-only partial (do NOT send to assembler/LLU)
                //_uiQueue.Enqueue(new UtteranceEvent
                //{
                //    Id = -1, // mark as transient/partial if you want
                //    Speaker = "CUSTOMER",
                //    Text = "[~] " + txt,      // visual cue it's partial
                //    StartUtc = DateTime.UtcNow,   // UI only
                //    EndUtc = DateTime.UtcNow
                //});

                App.KeepLogFile("[~ CUSTOMER] " + txt);


                // Remember the last partial with a timestamp (used for orphan window)
                //_custLastPartial = txt;
                //_custLastPartialUtc = DateTime.UtcNow;

                //// Only arm a promotion window for short, clean, letter-only partials
                //if (!IsPromotablePartial(txt)) return;

                //// Cancel any previous pending promotion and arm a new one
                //_custPartialCts?.Cancel();
                //_custPartialCts = new CancellationTokenSource();
                //var cts = _custPartialCts;
                //var seenAt = _custLastPartialUtc;
                //var candidate = _custLastPartial;

                //_ = Task.Run(async () =>
                //{
                //    try
                //    {
                //        // Wait a short window for a proper CUSTOMER final
                //        await Task.Delay(OrphanPartialWindow, cts.Token);

                //        // If a final arrived after the partial timestamp, do nothing.
                //        // (Your CustomerRecognizedHandler updates _lastCustomerTs.)
                //        if (_lastCustomerTs > seenAt) return;

                //        // No final arrived; promote once to UI ONLY (never to _utteranceQueue/LLU)
                //        _uiQueue.Enqueue(new UtteranceEvent
                //        {
                //            Id = Interlocked.Increment(ref _uttSeq),
                //            Speaker = "customer",
                //            Text = candidate
                //        });
                //    }
                //    catch (OperationCanceledException) { /* normal cancel */ }
                //    catch { /* non-critical */ }
                //}, cts.Token);



            };

            App.KeepLogFile($"[STT] CREATE AGENT " + $"Window={GetHashCode()}");
            // For AGENT recognizer (optional but recommended):
            agentRecognizer = new SpeechRecognizer(speechConfigAgent, agentAudioConfig);
            agentRecognizer.Recognizing += (s, e) =>
            {
                if (e.Result.Reason == ResultReason.RecognizingSpeech)
                {
                    var txt = e.Result.Text;
                    if (!string.IsNullOrWhiteSpace(txt))
                    {
                        //_uiQueue.Enqueue(new UtteranceEvent
                        //{
                        //    Id = -1,
                        //    Speaker = "AGENT",
                        //    Text = "[~] " + txt,
                        //    StartUtc = DateTime.UtcNow,
                        //    EndUtc = DateTime.UtcNow
                        //});


                        App.KeepLogFile("[~ AGENT] " + txt);

                    }
                }
            };


            // 3) Diagnostics (optional)

            WireRecognizerDiagnostics(customerRecognizer, "customer");
            await Task.Delay(50).ConfigureAwait(false);
            WireRecognizerDiagnostics(agentRecognizer, "agent");

            // 4) Fast partials → extractor & orchestrator (debounced, differential)
            var agentDebounce = new Debouncer(TimeSpan.FromMilliseconds(180));
            var custDebounce = new Debouncer(TimeSpan.FromMilliseconds(180));
            string agentLastPartial = string.Empty;
            string custLastPartial = string.Empty;

            // === SAFE ATTACH ===
            //            if (!_recognizersAttached)
            {
                //agentRecognizer.Recognized -= AgentRecognizedHandler;
                agentRecognizer.Recognized += AgentRecognizedHandler;

                //customerRecognizer.Recognized -= CustomerRecognizedHandler;
                customerRecognizer.Recognized += CustomerRecognizedHandler;
                _recognizersAttached = true;
                App.KeepLogFile("[STT] Recognized handlers ATTACHED once.");
            }


            var t0 = DateTime.UtcNow;
            _agentRecogStartUtc = t0;
            _customerRecogStartUtc = t0;


            Task startAgentTask = agentRecognizer.StartContinuousRecognitionAsync();
            Task startCustomerTask = customerRecognizer.StartContinuousRecognitionAsync();


            await Task.WhenAll(startAgentTask, startCustomerTask).ConfigureAwait(false);

            // ✅ PRIME CUSTOMER STREAM (VERY IMPORTANT)

            // Send ~100ms of silence so Azure STT "locks in" the audio stream
            for (int i = 0; i < 5; i++) // 5 × 20ms = 100ms
            {
                WriteCustomerStream(Silence20ms16k);
            }

            // Small delay to ensure recognizer is ready
            await Task.Delay(120);


            // =============================================================
            // ORDERED UTTERANCE CONSUMER (hold‑back + UI queue + turns)
            // =============================================================
            _turnCts?.Cancel();
            _turnCts = new CancellationTokenSource();
            var ct = _turnCts.Token;

            _turnConsumerTask = Task.Run(async () =>
            {
                //var pending = new List<UtteranceEvent>(128);
                //var holdback = TimeSpan.FromMilliseconds(120);
                //var assembler = new TurnAssembler();
                try
                {
                    while (!ct.IsCancellationRequested)
                    {
                        while (_utteranceQueue.TryDequeue(out var ev))
                        {
                            _uiQueue.Enqueue(ev);

                            if (ev.Speaker == "customer")
                            {
                                _ = SendCustomerTurnAsync(
                                    ev.Text,
                                    DateTime.UtcNow,
                                    DateTime.UtcNow,
                                    ct
                                );
                            }
                            else if (ev.Speaker == "agent")
                            {
                                _ = SendAgentTurnAsync(
                                    ev.Text,
                                    DateTime.UtcNow,
                                    DateTime.UtcNow,
                                    ct
                                );
                            }
                        }

                        await Task.Delay(10, ct);
                    }
                }
                catch (Exception ssad)
                {


                }

                //while (!ct.IsCancellationRequested)
                //{
                //    // 1) Drain newly enqueued utterances from the producer side
                //    while (_utteranceQueue.TryDequeue(out var dequeued))
                //        pending.Add(dequeued);

                //    if (pending.Count > 0)
                //    {
                //        // 2) Sort by acoustic start
                //        pending.Sort((a, b) => a.SamplePos.CompareTo(b.SamplePos));
                //        // ✅ STRICT ARRIVAL ORDER — no StartUtc sorting, no holdback logic
                //        //pending.Sort((a, b) => a.Id.CompareTo(b.Id));   // sort ONLY by arrival ID

                //        foreach (var ev in pending)
                //        {
                //            // push to UI
                //            _uiQueue.Enqueue(ev);

                //            // turn assembly: identify when a full turn finishes
                //            var turn = assembler.Add(ev);

                //            if (turn.HasValue)
                //            {
                //                var (speaker, text, s, e2) = turn.Value;

                //                if (speaker == "customer")
                //                {
                //                    _ = SendCustomerTurnAsync(
                //                        text,
                //                        DateTime.UtcNow,
                //                        DateTime.UtcNow,
                //                        ct
                //                    );
                //                }
                //                else if (speaker == "agent")
                //                {
                //                    _ = SendAgentTurnAsync(
                //                        text,
                //                        DateTime.UtcNow,
                //                        DateTime.UtcNow,
                //                        ct
                //                    );
                //                }
                //            }

                //        }

                //        // empty the pending list
                //        pending.Clear();

                //        // 5) Safety idle flush: μην αφήσεις ανοιχτό turn να αιωρείται
                //        var stale = assembler.ForceFlush(CurrentSamplePos);
                //        if (stale.HasValue)
                //        {
                //            var (speaker, text, sUtc, eUtc) = stale.Value;
                //            if (string.Equals(speaker, "customer", StringComparison.OrdinalIgnoreCase))
                //                _ = SendCustomerTurnAsync(text, DateTime.UtcNow, DateTime.UtcNow, ct);
                //        }
                //    }

                //    await Task.Delay(20, ct).ConfigureAwait(false);
                //}

                // Final flush όταν ζητηθεί ακύρωση (π.χ. τέλος κλήσης)
                //var final = assembler.FinalFlush();
                //if (final.HasValue)
                //{
                //    var (speaker, text, sUtc, eUtc) = final.Value;
                //    if (string.Equals(speaker, "customer", StringComparison.OrdinalIgnoreCase))
                //        _ = SendCustomerTurnAsync(text, DateTime.UtcNow, DateTime.UtcNow, CancellationToken.None);
                //}
            }, ct);








            MainThread.BeginInvokeOnMainThread(() => UpdateAgentProposalFromContext());

        }






        //private void UpdateUIFromBookingCtx()
        //{


        //    string dateText, timeText;
        //    Brush bg = Brushes.Transparent;


        //    string rawDate = bookingCtx.IsConfirmed
        //          ? bookingCtx.AppointmentDate
        //          : bookingCtx.IsProposed ? bookingCtx.ProposedDate : null;

        //    if (DateTime.TryParse(rawDate, out var dt))
        //    {
        //        var today = DateTime.Today;
        //        var tomorrow = today.AddDays(1);

        //        if (dt.Date == today)
        //        {
        //            bg = (Brush)new BrushConverter().ConvertFrom("#EAF7F0"); // green
        //            //dateText = "Σήμερα";
        //        }
        //        if (dt.Date == tomorrow)
        //        {
        //            bg = (Brush)new BrushConverter().ConvertFrom("#E67E22"); // orange
        //            //dateText = "Αύριο";
        //        }
        //        dateText = dt.ToString("yyyy-MM-dd");

        //    }
        //    else
        //    {
        //        dateText = "";
        //    }


        //    if (bookingCtx.IsConfirmed)
        //    {

        //        dateText = bookingCtx.AppointmentDate ?? "";
        //        timeText = bookingCtx.AppointmentTime ?? "";
        //    }
        //    else if (bookingCtx.IsProposed)
        //    {
        //        dateText = (bookingCtx.ProposedDate ?? "") + " (προτεινόμενο)";
        //        timeText = (bookingCtx.ProposedTime ?? "") + " (προτεινόμενο)";
        //    }
        //    else
        //    {
        //        dateText = "";
        //        timeText = "";
        //    }

        //    var dateField = BookingFields.First(f => f.Label == "Ημερομηνία");
        //    dateField.Background = bg;

        //    BookingFields.First(f => f.Label == "Ημερομηνία").Value = dateText;
        //    BookingFields.First(f => f.Label == "Ώρα").Value = timeText;
        //    BookingFields.First(f => f.Label == "Πινακίδα").Value = bookingCtx.VehiclePlate ?? "";
        //    BookingFields.First(f => f.Label == "Όνομα").Value = bookingCtx.CustomerName ?? "";
        //    BookingFields.First(f => f.Label == "Μάρκα").Value = bookingCtx.VehicleMake ?? "";
        //    BookingFields.First(f => f.Label == "Τύπος Ελέγχου").Value = bookingCtx.InspectionType ?? "";
        //    BookingFields.First(f => f.Label == "Τύπος Οχήματος").Value = bookingCtx.VehicleType ?? "";
        //}


        //private bool MentionsToday(string normalizedUtterance)
        //{
        //    if (_dateLexicon == null || _dateLexicon.TodayTokens.Count == 0)
        //        return false;

        //    foreach (var tok in Tokenize(normalizedUtterance))
        //        if (_dateLexicon.TodayTokens.Contains(tok))
        //            return true;

        //    return false;
        //}

        //private int? InferWeekdayIndexFromLexicon(string normalizedUtterance)
        //{
        //    if (_dateLexicon == null || _dateLexicon.WeekdayIndexByToken.Count == 0)
        //        return null;

        //    foreach (var tok in Tokenize(normalizedUtterance))
        //    {
        //        if (_dateLexicon.WeekdayIndexByToken.TryGetValue(tok, out var idx))
        //            return idx;
        //    }
        //    return null;
        //}


        private string _agentLastFinal = "";
        private DateTime _lastAgentTs = DateTime.MinValue;


        private string _customerLastFinal = "";
        private DateTime _lastCustomerTs = DateTime.MinValue;
        private static readonly TimeSpan FinalDedupWindow = TimeSpan.FromMilliseconds(600);


        private DateTime _lastAgentFlushUtc;
        private DateTime _lastCustomerFlushUtc;



        private ObservableCollection<BookingFieldVm> _bookingFields;

        public ObservableCollection<BookingFieldVm> BookingFields
        {
            get => _bookingFields;
            set
            {
                _bookingFields = value;

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BookingFields)));
            }
        }

        private async void ShowCalendarFirstAvailable()
        {
            // Determine the correct anchor for the search
            DateTime anchor;

            // 1) If orchestrator already proposed something → start from that
            if (DateTime.TryParse($"{bookingCtx.ProposedDate} {bookingCtx.ProposedTime}", out var proposed))
            {
                anchor = proposed;
            }
            // 2) Else if NLU has detected a date (only date, no time)
            else if (!string.IsNullOrEmpty(bookingCtx.AppointmentDate) &&
                     DateTime.TryParse(bookingCtx.AppointmentDate, out var dateOnly))
            {
                anchor = dateOnly;  // 00:00 of that day
            }
            // 3) Fallback: NOW
            else
            {
                anchor = DateTime.Now;
            }

            var slot = await TaskManager.GetFirstAvailableSlot(anchor);
            if (!slot.SlotTime.HasValue || slot == (null, 0))
                return;

            var start = slot.SlotTime.Value;

            //bookingCtx.BookingConfirmed = false;
            //bookingCtx.SetProposal(start);


            var today = DateTime.Today;

            string dayText =
            start.Date == today ? Properties.Resource.TodayText :
            start.Date == today.AddDays(1) ? Properties.Resource.TomorrowText :
            start.Date == today.AddDays(2) ? Properties.Resource.DayAfterTomorrowText :
            start.ToString("ddd");

            AssistantText = $"{Properties.Resource.FirstAvailableSlotText} {dayText} {start:dd MMMM yyyy HH:mm} - {Properties.Resource.BookingText} {slot.BookedCount}";

            //  UpdateUIFromBookingCtx();

            //_bookingOrchestrator?.MarkSlotAsProposed(start);

            CalendarOverlay.ShowPrimary(start, CallingTask, Contact, CallerData);
        }

        //private async void ShowCalendarAlternatives()
        //{
        //    var alts = await OutlookHelpers.GetAlternatives(App.GraphClient, calendarId, DateTime.Now, TimeSpan.FromMinutes(30), 5);
        //    CalendarOverlay.ShowAlternatives(alts, CallingTask, Contact, CallerData);
        //}

        //private async void ShowCalendarExact(DateTime start, DateTime end)
        //{


        //    bookingCtx.SetProposal(start);
        //    _bookingOrchestrator?.MarkSlotAsProposed(start);


        //    // Αν είναι ελεύθερο, δείξε αυτό, αλλιώς δώσε γειτονικές προτάσεις.
        //    if (await OutlookHelpers.IsFree(App.GraphClient, calendarId, start, end))
        //        CalendarOverlay.ShowPrimary(start, CallingTask, Contact, CallerData);
        //    else
        //        ShowCalendarAlternatives();
        //}

        public void UpdateAppointment(DateTime date)
        {

            if (bookingCtx.IsProposed && DateTime.TryParse($"{bookingCtx.ProposedDate} {bookingCtx.ProposedTime}", out var current) && current == date)
            {
                return; // already showing this slot
            }
            bookingCtx.SetProposal(date);
            //    UpdateUIFromBookingCtx();



            //bookingCtx.SetProposal(date);
            //UpdateUIFromBookingCtx();   // refresh στο 2‑column ListView
            //return;

        }


        //private async Task<string> SendToOpenAIAsync(string input, string commandToAI = "")
        //{
        //    return null;
        //    //string endpoint = "https://arionaiagent.openai.azure.com/";
        //    //string deploymentName = "gpt-4.1";
        //    //
        //    //string apiKey = Environment.GetEnvironmentVariable("6hLogUQPyeFQdKORwDnDSLfXUiTQ45v5e7aDI9uwPDasTtAjFVV9JQQJ99BHAC5RqLJXJ3w3AAABACOGqoJ2");


        //    AzureOpenAIClient azureClient = new AzureOpenAIClient(endpoint, new AzureKeyCredential(apiKey));
        //    var chatClient = azureClient.GetChatClient(deploymentName);

        //    var requestOptions = new ChatCompletionOptions()
        //    {
        //        MaxOutputTokenCount = 13107,
        //        Temperature = 1.0f,
        //        TopP = 1.0f,
        //        FrequencyPenalty = 0.0f,
        //        PresencePenalty = 0.0f,

        //    };


        //    ////3 και 5 πίσω 12.Επόμενο 22, φούρνο 26 πίσω.
        //    var messages = new ChatMessage[]
        //    {
        //    new SystemChatMessage(commandToAI), // "You are a helpful assistant that summarizes Greek speech."
        //    new UserChatMessage(input)
        //    };

        //    var response = chatClient.CompleteChat(messages, requestOptions);
        //    var summaryText = response.Value.Content[0].Text;

        //    var totalTokenCount = response.Value.Usage.TotalTokenCount;

        //    ConsumingTimeInSeconds += (totalTokenCount / 200) * 60;
        //    //var client = new AzureOpenAIClient(endpoint, new AzureKeyCredential(apiKey));

        //    //var chatCompletionsOptions = new ChatCompletionOptions()
        //    //{
        //    //    Temperature = 0.7f,
        //    //    MaxOutputTokenCount = 500

        //    //};
        //    //chatCompletionsOptions.Messages.Add(new ChatMessage(ChatRole.User, input));

        //    //Response<ChatCompletion> response = await client.GetChatCompletionsAsync(deploymentName, chatCompletionsOptions);
        //    //return response.Value.Choices[0].Message.Content;
        //    return summaryText;
        //}


        // Add near your other private fields:
        private readonly byte[] _agentRing = new byte[6400]; // ~200ms
        private int _agentWritePos = 0;

        private readonly object _agentLock = new object();
        private readonly object _customerLock = new object();

        public void WriteAgentStream(byte[] chunk)
        {
            if (chunk == null || chunk.Length == 0) return;

            lock (_agentLock) // ✅ ADD LOCK HERE
            {

                var now = DateTime.UtcNow;



                if (_agentWritePos < 0 || _agentWritePos >= _agentRing.Length)
                {
                    App.KeepLogFile($"[AUDIO FIX] Reset agentWritePos: {_agentWritePos}");
                    _agentWritePos = 0;
                }

                if (chunk.Length > _agentRing.Length)
                {
                    return; // skip invalid chunk
                }

                if (_agentWritePos + chunk.Length > _agentRing.Length)
                {
                    App.KeepLogFile("[AUDIO FIX] Agent buffer overflow — resetting");
                    _agentWritePos = 0;
                }




                // Append into ring
                Buffer.BlockCopy(chunk, 0, _agentRing, _agentWritePos, chunk.Length);
                _agentWritePos += chunk.Length;

                _agentSampleCounter += chunk.Length / BytesPerSample;

                const int FRAME = 640;

                // ✅ Flush all complete 20ms frames
                while (_agentWritePos >= FRAME)
                {
                    // Create exact 20ms frame
                    byte[] frame = new byte[FRAME];
                    Buffer.BlockCopy(_agentRing, 0, frame, 0, FRAME);

                    AgentStream?.Write(frame);

                    // Shift leftovers left
                    int leftover = _agentWritePos - FRAME;
                    if (leftover > 0)
                        Buffer.BlockCopy(_agentRing, FRAME, _agentRing, 0, leftover);

                    _agentWritePos = leftover;
                    _lastAgentFlushUtc = now;
                }

                // ✅ Time safety flush (20ms)
                if (_agentWritePos > 0 && (now - _lastAgentFlushUtc).TotalMilliseconds >= 20)
                {
                    byte[] partial = new byte[_agentWritePos];
                    Buffer.BlockCopy(_agentRing, 0, partial, 0, _agentWritePos);

                    AgentStream?.Write(partial);
                    _agentWritePos = 0;
                    _lastAgentFlushUtc = now;
                }
            }
        }



        //public void WriteAgentStream(byte[] chunk)
        //{
        //    if (chunk == null || chunk.Length == 0)
        //        return;

        //    var now = DateTime.UtcNow;

        //    // Prevent overflow
        //    if (_agentWritePos + chunk.Length > _agentRing.Length)
        //    {
        //        var flushed = new byte[_agentWritePos];
        //        Buffer.BlockCopy(_agentRing, 0, flushed, 0, _agentWritePos);
        //        AgentStream?.Write(flushed);
        //        _agentWritePos = 0;
        //        _lastAgentFlushUtc = now;
        //    }

        //    // Append new data
        //    Buffer.BlockCopy(chunk, 0, _agentRing, _agentWritePos, chunk.Length);
        //    _agentWritePos += chunk.Length;
        //    // Increment agent sample counter
        //    _agentSampleCounter += chunk.Length / BytesPerSample;


        //    // ✅ SIZE FLUSH (20ms)
        //    if (_agentWritePos >= 640)
        //    {
        //        var flushed = new byte[_agentWritePos];
        //        Buffer.BlockCopy(_agentRing, 0, flushed, 0, _agentWritePos);
        //        AgentStream?.Write(flushed);
        //        _agentWritePos = 0;
        //        _lastAgentFlushUtc = now;
        //        return;
        //    }

        //    // ✅ TIME FLUSH (40ms max)
        //    if (_agentWritePos > 0 &&
        //        (now - _lastAgentFlushUtc).TotalMilliseconds >= 40)
        //    {
        //        var flushed = new byte[_agentWritePos];
        //        Buffer.BlockCopy(_agentRing, 0, flushed, 0, _agentWritePos);
        //        AgentStream?.Write(flushed);
        //        _agentWritePos = 0;
        //        _lastAgentFlushUtc = now;
        //    }
        //}




        private static long _uttSeq; // atomic counter for utterance ids

        private readonly ConcurrentQueue<UtteranceEvent> _utteranceQueue = new ConcurrentQueue<UtteranceEvent>();
        public class UtteranceEvent
        {
            public long Id { get; set; }   // optional, for tracing
            //public DateTime StartUtc { get; set; }   // acoustic start (absolute)
            //public DateTime EndUtc { get; set; }   // acoustic end   (absolute)
            public long SamplePos { get; set; }
            public string Speaker { get; set; }
            public string Text { get; set; }
        }
        // Add near your other private fields:
        private readonly byte[] _customerRing = new byte[6400]; // ~200ms
        private int _customerWritePos = 0;


        public void WriteCustomerStream(byte[] chunk)
        {
            //Console.WriteLine($"CUSTOMER AUDIO {chunk?.Length}");

            if (chunk == null || chunk.Length == 0)
                return;
            //Console.WriteLine(    $"Customer RMS={ComputeRms(chunk)}");

            lock (_customerLock) // ✅ ADD LOCK HERE
            {


                var now = DateTime.UtcNow;




                if (_customerWritePos < 0 || _customerWritePos >= _customerRing.Length)
                {
                    _customerWritePos = 0;
                }

                if (chunk.Length > _customerRing.Length)
                {
                    return;
                }

                if (_customerWritePos + chunk.Length > _customerRing.Length)
                {
                    _customerWritePos = 0;
                }




                // Append to ring buffer
                //Buffer.BlockCopy(chunk, 0, _customerRing, _customerWritePos, chunk.Length);


                if (chunk == null || chunk.Length == 0)
                    return;

                if (_customerRing == null || _customerRing.Length == 0)
                    return;

                // ✅ RESET IF CORRUPTED
                if (_customerWritePos < 0 || _customerWritePos >= _customerRing.Length)
                {
                    _customerWritePos = 0;
                }

                // ✅ HANDLE OVERFLOW (VERY IMPORTANT)
                if (_customerWritePos + chunk.Length > _customerRing.Length)
                {
                    _customerWritePos = 0;
                }

                // ✅ SAFE WRITE
                Buffer.BlockCopy(chunk, 0, _customerRing, _customerWritePos, chunk.Length);

                _customerWritePos += chunk.Length;

                // Update PCM timeline
                _customerSampleCounter += chunk.Length / BytesPerSample;

                // 20ms = 640 bytes @ 16kHz mono PCM16
                const int FRAME = 640;

                // ✅ Flush ALL full 20ms frames immediately
                while (_customerWritePos >= FRAME)
                {
                    byte[] frame = new byte[FRAME];
                    Buffer.BlockCopy(_customerRing, 0, frame, 0, FRAME);

                    CustomerStream?.Write(frame);

                    int leftover = _customerWritePos - FRAME;
                    if (leftover > 0)
                        Buffer.BlockCopy(_customerRing, FRAME, _customerRing, 0, leftover);

                    _customerWritePos = leftover;
                    _lastCustomerFlushUtc = now;
                }

                // ✅ Time safety: flush remaining bytes every 20ms
                if (_customerWritePos > 0 && (now - _lastCustomerFlushUtc).TotalMilliseconds >= 20)
                {
                    byte[] partial = new byte[_customerWritePos];
                    Buffer.BlockCopy(_customerRing, 0, partial, 0, _customerWritePos);

                    CustomerStream?.Write(partial);
                    _customerWritePos = 0;
                    _lastCustomerFlushUtc = now;
                }
            }
        }


        //public void WriteCustomerStream(byte[] chunk)
        //{
        //    if (chunk == null || chunk.Length == 0)
        //        return;

        //    var now = DateTime.UtcNow;

        //    if (_customerWritePos + chunk.Length > _customerRing.Length)
        //    {
        //        var flushed = new byte[_customerWritePos];
        //        Buffer.BlockCopy(_customerRing, 0, flushed, 0, _customerWritePos);
        //        CustomerStream?.Write(flushed);
        //        _customerWritePos = 0;
        //        _lastCustomerFlushUtc = now;
        //    }

        //    Buffer.BlockCopy(chunk, 0, _customerRing, _customerWritePos, chunk.Length);
        //    _customerWritePos += chunk.Length;
        //    _customerSampleCounter += chunk.Length / BytesPerSample;


        //    // SIZE FLUSH
        //    if (_customerWritePos >= 640)
        //    {
        //        var flushed = new byte[_customerWritePos];
        //        Buffer.BlockCopy(_customerRing, 0, flushed, 0, _customerWritePos);
        //        CustomerStream?.Write(flushed);
        //        _customerWritePos = 0;
        //        _lastCustomerFlushUtc = now;
        //        return;
        //    }

        //    // TIME FLUSH
        //    if (_customerWritePos > 0 &&
        //        (now - _lastCustomerFlushUtc).TotalMilliseconds >= 40)
        //    {
        //        var flushed = new byte[_customerWritePos];
        //        Buffer.BlockCopy(_customerRing, 0, flushed, 0, _customerWritePos);
        //        CustomerStream?.Write(flushed);
        //        _customerWritePos = 0;
        //        _lastCustomerFlushUtc = now;
        //    }
        //}





        // === Nonsense Resolver state ===
        private List<string> _detectedNonsense = new List<string>();
        private string _lastTranscriptText = string.Empty;   // use the final ConvertationText

        // (optional) a local writable copy path if you later move away from the URL:
        //   private const string LocalDomainPath = "inspections.xml";


        public void ResetIncomingCall(ICall call)
        {
            if (call == null || SipCall?.CallID != call.CallID)
                return;

            App.KeepLogFile(
                $"[SoftPhone] Reset incoming call {call.CallID}");

            SipCall = null;
            currCall = null;
            IncommingCall = null;

            CallIsActive = false;
            Outgoing = false;

            AnswerVisibility = false;
            CallVisibility = true;
            EndOfCallVisibility = false;
            TransferCallVisibility = false;

            RefreshDialPad();

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionButtonCaption)));
        }

        private void ResetCallControls()
        {
            if (!MainThread.IsMainThread)
            {
                MainThread.BeginInvokeOnMainThread(ResetCallControls);
                return;
            }

            // Clear the customer information at the top.
            Caller = string.Empty;
            _CallerName = string.Empty;

            RaisePropertyChanged(nameof(CallerName));

            AssistantText = string.Empty;
            // Restore idle buttons.
            AnswerVisibility = false;
            CallVisibility = true;
            EndOfCallVisibility = false;
            TransferCallVisibility = false;

            RaisePropertyChanged(nameof(ActionButtonCaption));
            RaisePropertyChanged(nameof(ActionButtonVisibility));

            RefreshDialPad();

            App.KeepLogFile("[SoftPhone] Call controls reset");
        }

        public void ResetCallUI()
        {
            if (!MainThread.IsMainThread)
            {
                MainThread.BeginInvokeOnMainThread(ResetCallUI);
                return;
            }

            // Invalidate pending UI updates from the previous call.
            Interlocked.Increment(ref _callUiGeneration);

            // SIP references
            SipCall = null;
            currCall = null;
            mainCall = null;
            originalCall = null;
            IncommingCall = null;

            CallIsActive = false;
            Outgoing = false;

            // Customer information
            Caller = string.Empty;
            _CallerName = string.Empty;

            CurrentCaller = null;
            Contact = null;
            CallerData = null;
            CallingTask = null;

            _Email = string.Empty;
            _Address = string.Empty;
            _Company = string.Empty;
            _CallID = string.Empty;

            // Customer history
            _ListOfCalls = null;
            CallNumbers.Clear();

            // AI display
            AssistantText = string.Empty;
            ConversationSummary = string.Empty;
            agentProposal = string.Empty;

            // Conversation state
            ConversationText.Clear();
            _lastTranscriptText = string.Empty;

            // Booking display
            if (BookingFields != null)
            {
                foreach (var field in BookingFields)
                    field.Value = string.Empty;
            }

            EventsVisible = false;
            eventExists = false;

            // Buttons
            AnswerVisibility = false;
            CallVisibility = true;
            EndOfCallVisibility = false;
            TransferCallVisibility = false;

            RefreshDialPad();

            // Notify UI
            string[] properties =
            {
                    nameof(Caller),
                    nameof(CallerName),
                    nameof(Email),
                    nameof(Address),
                    nameof(Company),
                    nameof(CallID),
                    nameof(ListOfCalls),
                    nameof(CallerExtraInfo),
                    nameof(CallerLink),
                    nameof(TaskPropertiesVisibility),
                    nameof(IsManualDialMode),
                    nameof(ActionButtonCaption),
                    nameof(ActionButtonVisibility),
                    nameof(ConversationSummary),
                    nameof(agentProposal)
            };

            foreach (string property in properties)
                RaisePropertyChanged(property);

            App.KeepLogFile("[SoftPhone] IDLE SCREEN RESTORED");
        }

        //public void ResetCallUI()
        //{
        //    if (!MainThread.IsMainThread)
        //    {
        //        MainThread.BeginInvokeOnMainThread(ResetCallUI);
        //        return;
        //    }

        //    App.KeepLogFile("[SoftPhone] Resetting to Dial mode");

        //    SipCall = null;
        //    currCall = null;
        //    mainCall = null;
        //    IncommingCall = null;

        //    CallIsActive = false;
        //    Outgoing = false;

        //    AnswerVisibility = false;
        //    CallVisibility = true;
        //    EndOfCallVisibility = false;
        //    TransferCallVisibility = false;

        //    RefreshDialPad();

        //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionButtonCaption)));

        //    App.KeepLogFile("[SoftPhone] Dial mode restored");
        //}

        public string ActionButtonCaption
        {
            get
            {
                if (SipCall != null && IncommingCall != null && !IncommingCall.Αnswered)
                {
                    return Properties.Resource.SipPhoneAnswer;
                }

                return Properties.Resource.SipPhoneCall;
            }
        }
        //public string ActionButtonCaption
        //{
        //    get
        //    {
        //        //MessageBox.Show($"SipCall={SipCall != null}\n" + $"Incoming={IncommingCall != null}\n" + $"Answered={IncommingCall?.Αnswered}");

        //        if (SipCall != null && IncommingCall != null)// && IncommingCall.Αnswered)
        //        {
        //            return Properties.Resource.SipPhoneAnswer;
        //        }

        //        return Properties.Resource.SipPhoneCall;
        //    }
        //}

        DateTime startCallTime;
        DateTime endCallTime;

        private bool _recognitionStopped = false;


        private void EnsureOrchestrator()
        {
            if (_bookingOrchestrator != null)
                return;

            var nlu = new AzureBookingNLU(AzureAIConfig.Endpoint, AzureAIConfig.ApiKey, AzureAIConfig.DeploymentName, AzureAIConfig.ApiVersion);

            _bookingOrchestrator = new BookingOrchestrator(nlu, (App.Current as App)._kteoDomain, bookingCtx);

            _bookingOrchestrator.BookingConfirmed += BookingOrchestrator_BookingConfirmed;

            App.KeepLogFile($"[ORCH CREATED] {_bookingOrchestrator.GetHashCode()}");
        }


        public async void EndOfMediaStream()
        {
            App.KeepLogFile("EndOfMediaStream ENTER");

            endCallTime = DateTime.Now;

            //SIPPhone.CallAnswered -= SIPPhone_CallAnswered; 
            //SIPPhone.CallEnded -= SIPPhone_CallEnded;


            try
            {
                audioLoopCts?.Cancel();
                audioLoopCts?.Dispose();
                audioLoopCts = null;
            }
            catch { }

            try
            {
                App.KeepLogFile("Stopping microphone");

                micHelper?.Stop();

                App.KeepLogFile("Microphone stopped");
                micHelper?.Dispose();
                micHelper = null;
            }
            catch { }

            try
            {
                App.KeepLogFile("Stopping speaker");

                speakerHelper?.Stop();
                //speakerHelper?.Dispose();
                speakerHelper = null;

                App.KeepLogFile("Speaker stopped");
            }
            catch (Exception ex)
            {
                App.KeepLogFile(ex.ToString());
            }

            // 0) Detach streams
            PushAudioInputStream agentStream = null;
            PushAudioInputStream customerStream = null;
            lock (this)
            {
                agentStream = AgentStream;
                customerStream = CustomerStream;
                AgentStream = null;
                CustomerStream = null;
            }
            try
            {

                // 1) CLOSE audio streams first (Azure expects this)
                agentStream?.Close();
                customerStream?.Close();

            }
            catch { }



            if (!_recognitionStopped)
            {
                _recognitionStopped = true;
                App.KeepLogFile("Stopping recognizers");

                if (agentRecognizer != null)
                {
                    try
                    {
                        await agentRecognizer.StopContinuousRecognitionAsync().ConfigureAwait(false);
                    }
                    catch { /* ignore */ }
                }

                if (customerRecognizer != null)
                {
                    try
                    {
                        await customerRecognizer.StopContinuousRecognitionAsync().ConfigureAwait(false);
                    }
                    catch { /* ignore */ }

                }
                try { agentRecognizer?.Dispose(); } catch { }
                try { customerRecognizer?.Dispose(); } catch { }


                //agentRecognizer = null;
                //customerRecognizer = null;
                //agentRecognizer = null;

                agentRecognizer = null;
                customerRecognizer = null;
                _recognizersAttached = false;

                App.KeepLogFile("Recognizers stopped");
            }


            //// 1) Stop recognizers
            //if (agentRecognizer != null)
            //    await agentRecognizer.StopContinuousRecognitionAsync().ConfigureAwait(false);
            //if (customerRecognizer != null)
            //    await customerRecognizer.StopContinuousRecognitionAsync().ConfigureAwait(false);

            //agentStream?.Close();
            //customerStream?.Close();

            // 2) Read final transcript from UI thread (thread-safe)
            string transcript = await Dispatcher.DispatchAsync(() => ConversationText.ToString() ?? string.Empty);
            _lastTranscriptText = transcript;

            // 3) Optional: dump transcript safely
            if (SipClientSettings.Current.DebugAIInfo)
            {
                try
                {
                    var baseDir = System.IO.Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "arionsoftware", "callcrm");
                    Directory.CreateDirectory(baseDir);

                    string safeCallId = string.IsNullOrWhiteSpace(CallID)
                        ? Guid.NewGuid().ToString("N")
                        : string.Join("_",
                            (CallID ?? "").Split(Path.GetInvalidFileNameChars(),
                            StringSplitOptions.RemoveEmptyEntries));


                    App.KeepLogFile(transcript + Environment.NewLine);
                }
                catch (Exception ex)
                {

                    App.KeepLogFile("Transcript write failed: " + ex.Message);
                }
            }

            // 4) Are we in UI session?
            bool userPresent = await Dispatcher.DispatchAsync(() => this.IsVisible);

            // 5) Domain-mode nonsense + alias mining (off-UI)
            List<AliasCandidate> merged = new List<AliasCandidate>();
            List<string> detectedNonsense = new List<string>();


            // code below commented out to keep the method simple and fast to execute 
            //            try
            //            {
            //                // 5a) Load domain (from your current source)
            //                var domain = await Task.Run(() =>
            //                    KteoDomainLoader.Load(SipClientSettings.Current.ProductsXmlSasUrl, SipClientSettings.Current.DomainSasUrl)
            //                ).ConfigureAwait(false);

            //                // 5b) Build canonical domain vocabulary (aliases only) — industry-agnostic
            //                var knownDomainWords = domain.Inspections
            //                    .SelectMany(i => i.Aliases ?? new List<string>())
            //                    .Select(a => GreekText.Canonicalize(a))
            //                    .Where(a => !string.IsNullOrWhiteSpace(a))
            //                    .ToHashSet();

            //                // 5c) Build domain-mode trigger vocabulary from Aliases + Descriptions (no hard-coded words)
            //                var domainVocab = domain.Inspections
            //                    .SelectMany(i =>
            //                        (i.Aliases ?? new List<string>())
            //                        .Concat(new[] { i.Description ?? "" })
            //                    )
            //                    .SelectMany(s => GreekText.Tokenize(s))
            //                    .Select(GreekText.Canonicalize)
            //                    .Where(t => t.Length > 2)
            //                    .ToHashSet();

            //                // 5d) Canonicalize transcript and detect if we ever entered "business talk"
            //                var canonicalTranscript = GreekText.Canonicalize(_lastTranscriptText);
            //                var transcriptTokens = GreekText.Tokenize(_lastTranscriptText).Select(GreekText.Canonicalize).ToList();

            //                //bool domainMode = transcriptTokens.Any(t => domainVocab.Contains(t));
            //                bool domainMode = true;  // ALWAYS use domain-mode for KTEO calls

            //                // 5e) Nonsense detection runs ONLY in domain-mode AND only if the user is present
            //                if (userPresent && domainMode)
            //                {
            //                    detectedNonsense = await Task.Run(() =>
            //                        NonsenseDetector.DetectNonsense(canonicalTranscript, knownDomainWords)
            //                    ).ConfigureAwait(false);
            //                }
            //                else
            //                {
            //                    detectedNonsense = new List<string>();
            //                }

            //                // 5f) Alias mining (unchanged)
            //                merged = await Task.Run(() =>
            //                {
            //                    var gen = new AliasGenerator(new AliasGeneratorOptions
            //                    {
            //                        MinFrequency = 1,
            //                        MinConfidence = 0.58,
            //                        MaxEditDistance = 2,
            //                        MaxSuggestionsPerInspection = 6,
            //                        UseLLM = false
            //                    });

            //                    var mined = gen.SuggestFromTranscript(_lastTranscriptText, domain);
            //                    return AliasGenerator.MergeAndRescore(mined, new List<AliasCandidate>(), domain, null);
            //                }).ConfigureAwait(false);
            //            }
            //            catch (Exception ex)
            //            {
            //#if DEBUG
            //                Console.WriteLine("EndOfMediaStream pipeline failed: " + ex.Message);
            //#endif
            //                merged = new List<AliasCandidate>();
            //                detectedNonsense = new List<string>();
            //            }

            // 6) UI update + summary gating (UI thread)
            //await Dispatcher.InvokeAsync(async () =>
            //{
            long generation = Interlocked.Read(ref _callUiGeneration);
            string completedCustomerName = _CallerName;
            string completedPhoneNumber = Caller;

            try
            {
                App.KeepLogFile("[SUMMARY] Starting");

                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await RunSummaryAsync();
                });

                App.KeepLogFile("[SUMMARY] Completed");

                // Display the summary and keep it visible briefly.
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    if (!IsCurrentCallUiSession(generation))
                        return;

                    string summary = ConversationSummary;

                    ConversationSummary = $"{_completedCustomerName}-{_completedPhoneNumber} - {summary}";


                    RaisePropertyChanged(nameof(ConversationSummary));
                });

                //await Task.Delay(SummaryDisplayMilliseconds);

                //await MainThread.InvokeOnMainThreadAsync(() =>
                //{
                //    if (!IsCurrentCallUiSession(generation))
                //        return;

                //    ResetCallUI();
                //});
            }
            catch (Exception ex)
            {
                App.KeepLogFile("[SUMMARY ERROR] " + ex);
            }
            finally
            {
                _callLifecycleCompleted = true;

                lock (_mediaLock)
                {
                    _sttStarted = false;
                }
            }

            //try
            //{
            //    App.KeepLogFile("[SUMMARY] Starting");

            //    await MainThread.InvokeOnMainThreadAsync(async () =>
            //    {
            //        await RunSummaryAsync();
            //    });

            //    App.KeepLogFile("[SUMMARY] Completed");
            //}
            //catch (Exception ex)
            //{
            //    App.KeepLogFile("[SUMMARY ERROR] " + ex);
            //}
            //finally
            //{
            //    _callLifecycleCompleted = true;

            //    lock (_mediaLock)
            //    {
            //        _sttStarted = false;
            //    }
            //}

            //try
            //{
            //    App.KeepLogFile("Before RunSummaryAsync");
            //    if (SipCall != null || IncommingCall != null)
            //    {
            //        await MainThread.InvokeOnMainThreadAsync(async () =>
            //        {
            //            await RunSummaryAsync();
            //        });
            //    }
            //    App.KeepLogFile("After RunSummaryAsync");

            //    //// Remember which call owns the current screen.
            //    //long generation = Interlocked.Read(ref _callUiGeneration);

            //    //// Keep the completed summary visible.
            //    //await Task.Delay(SummaryDisplayMilliseconds);

            //    //// Reset only if another call has not arrived.
            //    //await MainThread.InvokeOnMainThreadAsync(() =>
            //    //{
            //    //    if (!IsCurrentCallUiSession(generation))
            //    //        return;

            //    //    ResetCallUI();
            //    //});
            //}
            //finally
            //{
            //    _callLifecycleCompleted = true;
            //    lock (_mediaLock)
            //    {
            //        _sttStarted = false;
            //    }
            //}

            // Code below is commented out to skip these buttons created and summery always run
            //_detectedNonsense = detectedNonsense;
            //_pendingAliases = merged;

            //// refresh alias-approval visibility (binding)
            //NotifyAliasButton();

            //bool hasNonsense = _detectedNonsense.Count > 0;
            //bool hasPendingAliases = _pendingAliases?.Any() == true;

            //if (!hasNonsense && !hasPendingAliases)
            //{
            //    // clean path → auto summary
            //    await RunSummaryAsync();
            //}
            //else
            //{
            //    // reveal the controls so agent chooses order
            //    if (this.FindName("ResolveUnknownWordsButton") is Button resolveBtn)
            //        resolveBtn.Visibility = hasNonsense ? Visibility.Visible : Visibility.Collapsed;

            //    if (this.FindName("AliasApprovalButton") is Button aliasBtn)
            //        aliasBtn.Visibility = hasPendingAliases ? Visibility.Visible : Visibility.Collapsed;

            //    if (this.FindName("RunSummaryButton") is Button runBtn)
            //        runBtn.Visibility = Visibility.Visible; // always available in this branch
            //}
            //});
            //_sttStarted = false;


        }


        private bool _callLifecycleCompleted = true;

        private bool _mediaStreamEnded;



        //private Domain _kteoDomain;

        //private async void ResolveUnknownWordsButton_Click(object sender, RoutedEventArgs e)
        //{
        //    if (_detectedNonsense == null || _detectedNonsense.Count == 0)
        //    {
        //        (sender as Button).Visibility = Visibility.Collapsed;
        //        return;
        //    }

        //    // 1. SAS URL from settings
        //    var sasUri = new Uri(SipClientSettings.Current.ProductsXmlSasUrl);

        //    // 2. Load XML + ETag
        //    ETag etag;
        //    var xmlDoc = KteoXmlSync.LoadWithEtag(sasUri, out etag);

        //    foreach (var raw in _detectedNonsense.ToList())
        //    {
        //        // 3. AI suggestions (use customer last final)
        //        var suggestions = await AiSemanticProcessor.GetCanonicalSuggestionsAsync(
        //            raw,
        //            _lastTranscriptText,     // ✔ correct! already exists
        //            _kteoDomain        // ✔ correct domain instance
        //        );

        //        // 4. Open dialog
        //        var vm = new ResolveUnknownWordsDialogViewModel(raw, suggestions);
        //        var dlg = new ResolveUnknownWordsDialog
        //        {
        //            Owner = this,
        //            DataContext = vm,
        //            WindowStartupLocation = WindowStartupLocation.CenterOwner
        //        };

        //        bool? ok = dlg.ShowDialog();
        //        if (ok == true)
        //        {
        //            string canonical = vm.FinalSelection;
        //            if (!string.IsNullOrWhiteSpace(canonical))
        //            {
        //                // 5. Add normalization
        //                KteoXmlSync.AddNormalization(xmlDoc, raw, canonical);

        //                // 6. Upload with merge + ETag
        //                etag = KteoXmlSync.UploadWithMergeLoop(xmlDoc, sasUri, etag);
        //            }

        //            _detectedNonsense.Remove(raw);
        //        }
        //    }

        //(sender as Button).Visibility = _detectedNonsense.Count == 0
        //    ? Visibility.Collapsed
        //    : Visibility.Visible;
        //}


        //private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        //{
        //    (sender as TextBox)?.ScrollToEnd();
        //}

        private async Task FinishCallUiAsync(CompletedCallData completedCall, string summary)
        {
            long generation = completedCall.UiGeneration;

            if (!IsCurrentCallUiSession(generation))
                return;

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (!IsCurrentCallUiSession(generation))
                    return;

                ConversationSummary = summary ?? string.Empty;

                RaisePropertyChanged(nameof(ConversationSummary));
            });

            // Keep the summary visible for one second.
            await Task.Delay(SummaryDisplayMilliseconds);

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                // A newer call may have arrived during the delay.
                if (!IsCurrentCallUiSession(generation))
                    return;

                ResetCallUI();
            });
        }

        //private async Task RunSummaryAsync(CompletedCallData completedCall)
        private async Task RunSummaryAsync()
        {

            //(App.Current as App).KeepLogFile($"RunSummaryAsync ENTER [SUMMARY] orchestrator={_bookingOrchestrator.GetHashCode()}");



            if (string.IsNullOrWhiteSpace(_lastTranscriptText))
                _lastTranscriptText = ConversationText.ToString() ?? string.Empty;

            App.KeepLogFile($"_lastTranscriptText = {_lastTranscriptText}");
            App.KeepLogFile($"endcalltime = {endCallTime:o} - startcalltime = {startCallTime:o}");
            var duration = (endCallTime - startCallTime).TotalSeconds;
            ConsumingTimeInSeconds = (int)Math.Max(0, duration);
            if (double.IsNaN(duration) || double.IsInfinity(duration))
            {
                ConsumingTimeInSeconds = 0;
            }
            else
            {
                ConsumingTimeInSeconds = (int)Math.Max(0, (endCallTime - startCallTime).TotalSeconds);
            }

            if (IncommingCall == null)
            {
                var entities = new CallerIDEntities.Call();
                entities.CallDate = DateTime.Now;
                entities.CallingPerson = Contact;
                entities.User = (App.Current as App).CurrentUser;
                entities.Notes = "";
                if (!string.IsNullOrEmpty(_lastTranscriptText))
                    entities.Notes = $"{CallingTask?.Identity}";

                entities.SpeechRecognitionText = _lastTranscriptText;
                entities.SpeechRecognitionSummary = "";
                entities.ResultId = 0;
                entities.Result_description = "";
                entities.Confidence = 0;
                entities.Tome = "";
                entities.CallBack = false;
                entities.totalDurationSec = (int)ConsumingTimeInSeconds;

                entities.CallUID = Guid.NewGuid().ToString("N");


                IncommingCall = new IncomingCallEntry()
                {
                    CallerId = Regex.Match(SipCall.CallNumber, @"\d+").Value,
                    CallingTimestab = DateTime.Now.ToString(),
                    Call = null,
                    CallID = Guid.NewGuid().ToString("N"),
                    CallEntity = entities
                };
            }

            if (string.IsNullOrEmpty(_lastTranscriptText))
            {
                //SaveToDatabase(null); // Save empty summary to DB
                //ConsumingTimeInSeconds = 0;
                //await Dispatcher.InvokeAsync(() =>
                //{
                //    if (this.FindName("RunSummaryButton") is Button runBtn)
                //        runBtn.Visibility = Visibility.Collapsed;
                //});
                return;
            }
            try
            {
                var result = await CallSpeechToText.GetTextSummary(_lastTranscriptText, ConsumingTimeInSeconds);

                ConsumingTimeInSeconds = (int)result.consumingTime;


                if (_bookingOrchestrator != null)
                {
                    var report = _bookingOrchestrator.BuildConversationReport();
                }
                // Update state and DB (same as your existing code)

                var analysis = System.Text.Json.JsonSerializer.Deserialize<ConversationAnalysis>(result.summary);
                ConversationSummary = analysis?.summary ?? string.Empty;

                App.KeepLogFile($"[SUMMARY] appointment_datetime={analysis.appointment_datetime}");

                if (!string.IsNullOrEmpty(analysis.appointment_datetime))
                {
                    DateTime.TryParse(analysis.appointment_datetime, out DateTime booking);

                    if (_bookingOrchestrator != null)
                    {
                        App.KeepLogFile($"[SUMMARY] Raising BookingConfirmed booking={booking}");
                        _bookingOrchestrator.RaiseBookingConfirmed(booking, true);
                    }
                    else
                    {
                        App.KeepLogFile($"[SUMMARY] Raising BookingConfirmed failed cause _bookingOrchestrator is NULL **** PROBLEM ****");

                    }
                }
                if (!string.IsNullOrWhiteSpace(analysis.callback_required))
                {
                    DateTime? dueDate = await TaskManager.ResolveCallbackDateAsync(analysis.callback_required);

                    if (dueDate.HasValue)
                    {
                        analysis.callback_required = dueDate.Value.ToString("yyyy-MM-dd");
                    }
                }

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ConversationSummary)));



                SaveToDatabase(analysis);



                ConsumingTimeInSeconds = 0;

                // Hide the Run Summary button after successful run (optional)
                //await MainThread.InvokeOnMainThreadAsync(() =>
                //{
                //    if (this.FindName("RunSummaryButton") is Button runBtn)
                //        runBtn.IsVisible = false;
                //});
            }
            catch (Exception ex)
            {

                App.KeepLogFile($"RunSummaryAsync failed:  {ex}");
                // keep the button visible for retry
            }
        }

        private void SaveToDatabase(ConversationAnalysis analysis)
        {
            try
            {
                IncommingCall.CallEntity.totalDurationSec = (int)ConsumingTimeInSeconds;
                App.KeepLogFile($"IncommingCall.CallEntity.totalDurationSec = {IncommingCall.CallEntity.totalDurationSec}");

                IncommingCall.CallEntity.SpeechRecognitionText = _lastTranscriptText;
                App.KeepLogFile($"IncommingCall.CallEntity.SpeechRecognitionText = {IncommingCall.CallEntity.SpeechRecognitionText}");

                IncommingCall.CallEntity.SpeechRecognitionSummary = analysis?.summary ?? "";
                App.KeepLogFile($"IncommingCall.CallEntity.SpeechRecognitionSummary = {IncommingCall.CallEntity.SpeechRecognitionSummary}");

                IncommingCall.CallEntity.ResultId = analysis?.result_id ?? 0;
                App.KeepLogFile($"IncommingCall.CallEntity.ResultId = {IncommingCall.CallEntity.ResultId}");

                IncommingCall.CallEntity.Result_description = analysis?.result_description ?? "";
                App.KeepLogFile($"IncommingCall.CallEntity.Result_description = {IncommingCall.CallEntity.Result_description}");

                IncommingCall.CallEntity.Confidence = analysis?.confidence ?? 0;
                App.KeepLogFile($"IncommingCall.CallEntity.Confidence = {IncommingCall.CallEntity.Confidence}");

                IncommingCall.CallEntity.Tome = analysis?.tone ?? "";
                App.KeepLogFile($"IncommingCall.CallEntity.Tome = {IncommingCall.CallEntity.Tome}");


                if (analysis.callback_required != null)
                {
                    IncommingCall.CallEntity.CallBack = true;
                    IncommingCall.CallEntity.CallUID = null;
                    DateTime.TryParse(analysis.callback_required, out DateTime dueDate);
                    CallingTask.DueDate = dueDate.Date;
                    App.database.CallerTask.AddOrUpdate(CallingTask);
                }
                else
                    IncommingCall.CallEntity.CallBack = false;

                App.KeepLogFile($"IncommingCall.CallEntity.CallBack = {IncommingCall.CallEntity.CallBack}");

                //IncommingCall.CallEntity.Notes += IncommingCall.CallEntity.totalDurationSec > 0 ? " AI " : "";
                IncommingCall.CallEntity.Notes += (IncommingCall.CallEntity.totalDurationSec > 0) ? $" AI - {CallingTask?.Identity}" : "";
                App.KeepLogFile($"IncommingCall.CallEntity.Notes = {IncommingCall.CallEntity.Notes}");



                IncommingCall.CallEntity.CallingPerson = Contact;
                App.KeepLogFile($"IncommingCall.CallEntity.CallingPerson = {IncommingCall.CallEntity.CallingPerson}");

                IncommingCall.CallEntity.User = (App.Current as App).CurrentUser;
                App.KeepLogFile($"IncommingCall.CallEntity.User = {IncommingCall.CallEntity.User}");

                IncommingCall.CallEntity.Answered = true;
                App.KeepLogFile($"IncommingCall.CallEntity.Answered = {IncommingCall.CallEntity.Answered}");



            }
            catch (Exception ex)
            {
                App.KeepLogFile($"Not all data properly added {ex}");
            }

            try
            {
                App.database.CallSet.AddOrUpdate(IncommingCall.CallEntity);
                App.KeepLogFile($"CallEntity.Id = {IncommingCall.CallEntity.Id}");
                App.KeepLogFile($"DB TYPE = {App.database.GetType().FullName}");
                var affected = App.database.SaveChanges();
                App.KeepLogFile($"DB TYPE = {App.database.GetType().FullName}");
            }
            catch (Exception ex)
            {
                App.KeepLogFile($"error saving database  {ex}");
            }
        }

        private async void RunSummaryButton_Click(object sender, EventArgs e)
        {
            //await RunSummaryAsync();
        }



        // Inspections.xml sas Url = "https://asfameazure.blob.core.windows.net/applications/CallCRM/KTEO/inspections.xml?sv=2025-07-05&spr=https&st=2026-02-25T07%3A44%3A03Z&se=2026-02-26T07%3A44%3A03Z&sr=b&sp=rw&sig=aT3MhsxCMWfuRImFy%2BHdvLcWNbvgsEl4wD8mkUs8ly4%3D"


        private void NotifyAliasButton()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasPendingAliases)));
        }

        private List<AliasCandidate> _pendingAliases = new List<AliasCandidate>();
        public bool HasPendingAliases => _pendingAliases?.Any() == true;



        private async void AliasApprovalButton_Click(object sender, EventArgs e)
        {
            //try
            //{
            //    if (_pendingAliases == null || !_pendingAliases.Any())
            //        return;

            //    // Δείξε το dialog έγκρισης
            //    var approved = AliasApprovalPage.ShowDialog(this, _pendingAliases);
            //    if (!approved.Any())
            //        return;

            //    // 1) Φόρτωσε το τρέχον XML από το SAS URL ΚΑΙ πάρε το ETag (για αισιόδοξη σύγκλιση)
            //    var sas = new Uri(SipClientSettings.Current.ProductsXmlSasUrl);
            //    ETag etag;
            //    var xml = KteoXmlSync.LoadWithEtag(sas, out etag);

            //    // 2) Πρόσθεσε ΟΛΑ τα εγκεκριμένα aliases στο σωστό <Inspection id="…">/<Aliases>
            //    foreach (var cand in approved)
            //    {
            //        // AliasCandidate έχει InspectionId + Alias (όχι Input/Output)
            //        KteoXmlSync.AddInspectionAlias(xml, cand.InspectionId, cand.Alias);
            //    }

            //    // 3) Κάνε upload με If-Match = αρχικό ETag.
            //    //    Αν άλλαξε ο blob στο μεταξύ → 412 → αυτόματα reload/merge/retry μέσα στη μέθοδο
            //    etag = KteoXmlSync.UploadWithMergeLoop(xml, sas, etag);

            //    // 4) (Προαιρετικό) Φρεσκάρισμα τρέχοντος domain στη μνήμη από το XDocument
            //    // αν έχεις helper:
            //    // var domain = KteoDomainLoader.FromXDocument(xml);

            //    // Καθάρισε τις εκκρεμότητες & κλείσε το κουμπί
            //    _pendingAliases.Clear();
            //    NotifyAliasButton();
            //}
            //catch (Exception ex)
            //{

            //    (App.Current as App).KeepLogFile("[AliasApprovalButton_Click] " + ex);
            //    //MessageBox.Show("Αποτυχία ενημέρωσης XML στο Blob: " + ex.Message, Properties.Resource.ErrorText, MessageBoxButton.OK, MessageBoxImage.Error);
            //}
        }

        private static string CanonicalForDedup(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            var t = s.Trim().ToLowerInvariant();

            // Συμπίεση πολλαπλών τελειών/εισαγωγικών/διαλυτικών στο τέλος → “.”
            t = System.Text.RegularExpressions.Regex.Replace(t, @"[\.·…]+$", ".");
            // Συμπίεση πολλαπλών κενών
            t = System.Text.RegularExpressions.Regex.Replace(t, @"\s+", " ");
            return t;
        }

        // Global zero for each recognizer
        private DateTime _agentRecogStartUtc;
        private DateTime _customerRecogStartUtc;

        // --- Orphan short partial promotion (CUSTOMER only) ---
        // UI-only; never sent to LLU/_utteranceQueue. No words/phrases in code.
        private string _custLastPartial = string.Empty;
        private DateTime _custLastPartialUtc = DateTime.MinValue;
        //private CancellationTokenSource _custPartialCts;
        private static readonly TimeSpan OrphanPartialWindow = TimeSpan.FromMilliseconds(800);
        private const int OrphanPartialMaxChars = 14;   // heuristic: short tokens only
        private const int OrphanPartialMaxWords = 2;    // one or two words max

        // Shape-based check: short, no digits, letter-only (per word), 1–2 words
        //private bool IsPromotablePartial(string s)
        //{
        //    if (string.IsNullOrWhiteSpace(s)) return false;

        //    var words = s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        //    if (words.Length == 0 || words.Length > OrphanPartialMaxWords) return false;

        //    var len = s.Length;
        //    if (len < 2 || len > OrphanPartialMaxChars) return false;

        //    if (s.Any(char.IsDigit)) return false;

        //    // Require letter-only words; you already have IsGreekWord(...) in this file.
        //    // If you prefer language-agnostic, replace IsGreekWord(w) with w.All(char.IsLetter).
        //    if (!words.All(GreekText.IsGreekWord)) return false;   // uses your existing IsGreekWord(...)
        //    return true;
        //}

        private readonly StringBuilder _pendingConversation = new StringBuilder();
        private readonly IDispatcherTimer _conversationTimer;
        private const int MaxTranscriptChars = 16000; // choose 8k–32k
                                                      // Audio timeline counters (sample‑accurate across the call)
        private long _agentSampleCounter = 0;
        private long _customerSampleCounter = 0;

        // Audio sample rate (16kHz mono, PCM16 = 16-bit)
        private const int SampleRate = 16000;
        private const int BytesPerSample = 2; // PCM16
        private long CurrentSamplePos => Math.Max(_agentSampleCounter, _customerSampleCounter);
        private async void AgentRecognizedHandler(object sender, SpeechRecognitionEventArgs e)
        {
            if (!CallIsActive)
                return;

            if (e.Result.Reason != ResultReason.RecognizedSpeech)
                return;

            var text = e.Result.Text?.Trim();

            ConversationText.AppendLine($"Agent: {text}");

            if (string.IsNullOrWhiteSpace(text))
                return;
            Interlocked.Increment(ref _agentUtteranceCount);
            App.KeepLogFile("[AGENT FINAL] " + text);

            var id = Interlocked.Increment(ref _uttSeq);

            _utteranceQueue.Enqueue(new UtteranceEvent
            {
                Id = id,
                SamplePos = CurrentSamplePos,
                Speaker = "agent",
                Text = text
            });
        }
        //        private async void AgentRecognizedHandler(object sender, SpeechRecognitionEventArgs e)
        //        {
        //            DateTime eventTimestamp = DateTime.UtcNow;
        //            if (!CallIsActive)
        //                return;

        //            if (e.Result.Reason != ResultReason.RecognizedSpeech)
        //                return;
        //            long samplePos = CurrentSamplePos;


        //            //var sentenceRaw = GreekText.Normalize(e.Result.Text);
        //            //if (string.IsNullOrWhiteSpace(sentenceRaw))
        //            //    return;

        //            var raw = e.Result.Text;                     // RAW for assembler
        //            var normalized = GreekText.Normalize(raw);   // normalized ONLY for NLU


        //            // 3) Filter Azure hallucinations / noise
        //            if (ShouldIgnoreUtterance(e, raw))
        //            {
        //#if DEBUG
        //                Console.WriteLine("⚠️ Azure STT AGENT hallucination ignored: " + raw);
        //#endif
        //                return;
        //            }

        //            var sentence = raw.Trim();




        //            bool endsWithPunct = System.Text.RegularExpressions.Regex.IsMatch(sentence, @"[\.!\?…;；;]+$"); // also Greek ‘;’
        //            bool looksShortFinal = CountWords(sentence) <= 4 || sentence.Length <= 24;
        //            // Accept if punctuated OR short-final; otherwise accept if it’s at least 3 words (more natural speech)
        //            if (!(endsWithPunct || looksShortFinal))
        //            {
        //                if (CountWords(sentence) < 3)
        //                {
        //#if DEBUG
        //                    Console.WriteLine("✔ Accepted: no punct but < 3 words: " + sentence);
        //#endif
        //                    // fall through (do NOT return)
        //                    //return;

        //                }
        //                //else
        //                //{
        //                //    LogSuppressed("FINAL", "no-punct-and-too-short", sentence);
        //                //    return;
        //                //}
        //            }

        //            // Normalize any trailing punctuation to a single dot for consistency
        //            sentence = System.Text.RegularExpressions.Regex.Replace(sentence, @"[\.!\?…]+$", ".");





        //            // 5) Azure may emit duplicate finals — deduplicate based on content + time
        //            var now = DateTime.UtcNow;

        //            var canon = CanonicalForDedup(sentence);
        //            var canonLast = CanonicalForDedup(_agentLastFinal);

        //            if (canon == canonLast && (now - _lastAgentTs) < FinalDedupWindow)
        //            {
        //#if DEBUG
        //                LogSuppressed("FINAL agent", "dedup-window", sentence);
        //#endif
        //                //return;
        //            }

        //            //if (sentence == _agentLastFinal &&
        //            //    (now - _lastAgentTs) < FinalDedupWindow)
        //            //{
        //            //     Console.WriteLine("⚠️ AGENT FINAL DUPLICATE BLOCKED: " + sentence);
        //            //    return;
        //            //}





        //            var looksLikeDateOrTime =
        //                   Regex.IsMatch(sentence, @"\b([0-2]?\d|3[01])\b")                         // 1-31
        //                || Regex.IsMatch(sentence, @"\b(στις|στη|το|του μηνα)\b", RegexOptions.IgnoreCase)
        //                || Regex.IsMatch(sentence, @"\b([01]?\d|2[0-3]):[0-5]\d\b")                 // HH:mm
        //                || Regex.IsMatch(sentence, @"\b(δευτερα|δευτέρα|τριτη|τρίτη|τεταρτη|τετάρτη|"
        //                                            + @"πεμπτη|πέμπτη|παρασκευη|παρασκευή|"
        //                                            + @"σαββατο|σάββατο|κυριακη|κυριακή)\b",
        //                                 RegexOptions.IgnoreCase);



        //            if (looksLikeDateOrTime && _bookingOrchestrator != null)
        //            {
        //                try
        //                {
        //                    await _bookingOrchestrator.FeedSentenceAsync("agent", normalized);
        //                }
        //                catch { /* non-blocking */ }
        //            }






        //            // Accept once
        //            _agentLastFinal = sentence;
        //            _lastAgentTs = now;

        //            var endUtc = DateTime.UtcNow;

        //            var startUtc = endUtc;

        //#if DEBUG
        //            Console.WriteLine("AGENT_HANDLER_CALLED");
        //            Console.WriteLine($" ----- agent recognized {sentence}. -----------");
        //            Console.WriteLine($"[TIMING] delta={(now - startUtc).TotalMilliseconds}ms");
        //#endif


        //            var id = Interlocked.Increment(ref _uttSeq);
        //            _idsPending.TryAdd(id, 0);
        //            _utteranceQueue.Enqueue(new UtteranceEvent
        //            {
        //                Id = id,
        //                //StartUtc = startUtc,
        //                //SamplePos = _agentSampleCounter,
        //                SamplePos = CurrentSamplePos,

        //                Speaker = "agent",
        //                Text = sentence
        //            });

        //            _uiQueue.Enqueue(new UtteranceEvent
        //            {
        //                Id = id,
        //                //StartUtc = startUtc,
        //                SamplePos = samplePos,
        //                Speaker = "agent",
        //                Text = sentence
        //            });
        //            //Dispatcher.BeginInvoke(new Action(() =>
        //            //{
        //            //    ConvTextBox.AppendText($"A: {sentence}\n");
        //            //    ConvTextBox.ScrollToEnd();
        //            //}));


        //            try
        //            {
        //                // stop feeding agent to NLU (customer-only NLU reduces latency & cost)
        //                //// await _bookingOrchestrator.FeedSentenceAsync("agent", sentence);

        //            }
        //            catch (Exception ex)
        //            {
        //#if DEBUG
        //                Console.WriteLine($"ORCH ERROR: {ex}");
        //#endif
        //            }
        //        }

        private readonly ConcurrentQueue<UtteranceEvent> _uiQueue = new ConcurrentQueue<UtteranceEvent>();

        private static int CountWords(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0;
            // Split on whitespace; language-agnostic and robust to multiple spaces
            return s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        // ===== Forensics / Diagnostics =====
        private void LogSuppressed(string tag, string reason, string text)
        {
            var line = $"{DateTime.Now:HH:mm:ss.fff} [{tag}] SUPPRESSED ({reason}): {text}";
#if DEBUG
            Console.WriteLine(line);
#endif
            try
            {
                var baseDir = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "arionsoftware", "callcrm");
                Directory.CreateDirectory(baseDir);
                var safeCallId = string.IsNullOrWhiteSpace(CallID) ? "no_callid" : CallID;
                var forensicPath = System.IO.Path.Combine(baseDir, $"forensics_{safeCallId}.log");
                File.AppendAllText(forensicPath, line + Environment.NewLine, Encoding.UTF8);
            }
            catch { /* non-blocking */ }
        }
        private int _agentUtteranceCount;
        private int _customerUtteranceCount;
        private async void CustomerRecognizedHandler(object sender, SpeechRecognitionEventArgs e)
        {

            App.KeepLogFile("CUSTOMER_HANDLER_CALLED");
            if (!CallIsActive)
                return;

            if (e.Result.Reason != ResultReason.RecognizedSpeech)
                return;

            var text = e.Result.Text?.Trim();

            if (string.IsNullOrWhiteSpace(text))
                return;

            Interlocked.Increment(ref _customerUtteranceCount);

            ConversationText.AppendLine($"Customer: {text}");

            App.KeepLogFile("[CUSTOMER FINAL] " + text);

            var id = Interlocked.Increment(ref _uttSeq);

            _utteranceQueue.Enqueue(new UtteranceEvent
            {
                Id = id,
                SamplePos = CurrentSamplePos,
                Speaker = "customer",
                Text = text
            });
        }
        //        private async void CustomerRecognizedHandler(object sender, SpeechRecognitionEventArgs e)
        //        {
        //            DateTime eventTimestamp = DateTime.UtcNow;
        //            if (!CallIsActive)
        //                return;

        //            if (e.Result.Reason != ResultReason.RecognizedSpeech)
        //                return;

        //            return;

        //            //var sentenceRaw = GreekText.Normalize(e.Result.Text);
        //            //if (string.IsNullOrWhiteSpace(sentenceRaw))
        //            //    return;

        //            long samplePos = CurrentSamplePos;
        //            var raw = e.Result.Text;
        //            var normalized = GreekText.Normalize(raw);

        //            var sentence = raw.Trim();     // assembler


        //            // 3) Filter Azure hallucinations / noise
        //            if (ShouldIgnoreUtterance(e, sentence))
        //            {
        //#if DEBUG
        //                Console.WriteLine("⚠️ Azure STT CUSTOMER hallucination ignored: " + raw);
        //#endif
        //                return;
        //            }



        //            bool endsWithPunct = System.Text.RegularExpressions.Regex.IsMatch(sentence, @"[\.!\?…;；;]+$"); // also Greek ‘;’
        //            bool looksShortFinal = CountWords(sentence) <= 4 || sentence.Length <= 24;
        //            // Accept if punctuated OR short-final; otherwise accept if it’s at least 3 words (more natural speech)
        //            if (!(endsWithPunct || looksShortFinal))
        //            {
        //                if (CountWords(sentence) < 3)
        //                {
        //#if DEBUG
        //                    Console.WriteLine("✔ Accepted: no punct but ≥3 words: " + sentence);
        //#endif
        //                    // fall through (do NOT return)
        //                    //return;
        //                }
        //                //else
        //                //{
        //                //    LogSuppressed("FINAL", "no-punct-and-too-short", sentence);
        //                //    return;
        //                //}
        //            }

        //            // Normalize any trailing punctuation to a single dot for consistency
        //            sentence = System.Text.RegularExpressions.Regex.Replace(sentence, @"[\.!\?…]+$", ".");






        //            // 5) Azure may emit duplicate finals — deduplicate based on content + time
        //            var now = DateTime.UtcNow;
        //            var canon = CanonicalForDedup(sentence);
        //            var canonLast = CanonicalForDedup(_customerLastFinal);

        //            if (canon == canonLast && (now - _lastCustomerTs) < FinalDedupWindow)
        //            {
        //#if DEBUG
        //                LogSuppressed("FINAL Customer ", "dedup-window", sentence);
        //#endif
        //                //return;
        //            }




        //            //if (sentence == _customerLastFinal &&(now - _lastCustomerTs) < FinalDedupWindow)
        //            //{
        //            //     Console.WriteLine("⚠️ CUSTOMER FINAL DUPLICATE BLOCKED: " + sentence);
        //            //    return;
        //            //}


        //            // Accept once
        //            _customerLastFinal = sentence;
        //            _lastCustomerTs = now;

        //            var endUtc = DateTime.UtcNow;
        //            var startUtc = endUtc;

        //#if DEBUG
        //            Console.WriteLine("CUSTOMER_HANDLER_CALLED");
        //            Console.WriteLine($" ----- customer recognized {sentence}. -----------");
        //            Console.WriteLine($"[TIMING] delta={(now - startUtc).TotalMilliseconds}ms");
        //#endif



        //            var id = Interlocked.Increment(ref _uttSeq);
        //            _idsPending.TryAdd(id, 0);
        //            _utteranceQueue.Enqueue(new UtteranceEvent
        //            {
        //                Id = id,
        //                //StartUtc = startUtc,
        //                //SamplePos = _customerSampleCounter,
        //                SamplePos = CurrentSamplePos,

        //                Speaker = "customer",
        //                Text = sentence
        //            });

        //            _uiQueue.Enqueue(new UtteranceEvent
        //            {
        //                Id = id,
        //                //StartUtc = startUtc,
        //                SamplePos = samplePos,
        //                Speaker = "customer",
        //                Text = sentence
        //            });
        //            //Dispatcher.BeginInvoke(new Action(() =>
        //            //{
        //            //    ConvTextBox.AppendText($"C: {sentence}\n");
        //            //    ConvTextBox.ScrollToEnd();
        //            //}));
        //        }


        //private static ScrollViewer GetScrollViewer(DependencyObject d)
        //{
        //    if (d == null) return null;
        //    if (d is ScrollViewer sv) return sv;
        //    for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
        //    {
        //        var child = VisualTreeHelper.GetChild(d, i);
        //        var res = GetScrollViewer(child);
        //        if (res != null) return res;
        //    }
        //    return null;
        //}

        //private void ConvTextBox_TextChanged(object sender, TextChangedEventArgs e)
        //{

        //    // Only auto-scroll if near the bottom; else let the agent read history
        //    var sv = GetScrollViewer(ConvTextBox);
        //    if (sv == null || IsNearEnd(sv))
        //        ConvTextBox.ScrollToEnd();

        //}
    }



    public class PropertyVM
    {
        public string Name { get; set; }
        public string Value { get; set; }

    }

    public class CallViewModel : INotifyPropertyChanged
    {
        public readonly Call Call;
        public CallViewModel(Call call)
        {
            Call = call;
        }
        public string UserName
        {
            //get => Call.User?.UserName;
            get
            {
                string tmpUsername = Call.User?.UserName;
                if (!string.IsNullOrWhiteSpace(tmpUsername))
                {
                    if (tmpUsername.IndexOf('@') != -1)
                        tmpUsername = tmpUsername.Substring(0, tmpUsername.IndexOf('@'));
                }
                return tmpUsername;
            }


        }

        public bool CallBack
        {
            get => Call.CallBack;
            set
            {
                Call.CallBack = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallBack)));
            }
        }

        public string CallingNumber
        {
            get => Call.CallingNumber;
            set
            {
                Call.CallingNumber = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallingNumber)));
            }
        }

        public string NotesOneLine => (Call.Notes ?? "").Replace("\r\n", " -- ").Replace("\n", " -- ").Replace("\r", " -- ");

        public string Notes
        {
            get => Call.Notes;
            set
            {
                Call.Notes = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Notes)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(NotesOneLine)));
            }
        }

        public string Summary
        {
            get => Call.SpeechRecognitionSummary;
            set
            {
                Call.SpeechRecognitionSummary = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Summary)));
            }
        }

        public string CallDateText
        {
            get
            {

                return CallDate.ToString("dd/MM/yy HH:mm");
            }
        }

        public DateTime CallDate
        {
            get => Call.CallDate; set
            {
                Call.CallDate = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallDate)));
            }
        }
        public virtual CallingPerson CallingPerson
        {
            get => Call.CallingPerson;
            set
            {
                Call.CallingPerson = value;
                Call.RefreshCallingPerson();
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallingPerson)));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }



}

