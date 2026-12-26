using CallerIDEntities;
using SipPhones;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Microsoft.Maui.ApplicationModel;


namespace CallCRM_Maui
{
    public partial class CallsWindow : ContentPage
    {
        //private readonly Dictionary<Call, IncomingCallEntry> callEntries = new();

        //private List<IncomingCallEntry> allLoadedCalls = new();



        private DateTime _fromDate = DateTime.Today.AddDays(-7);
        private DateTime _toDate = DateTime.Today;

        private bool _eventsReady;
        //private bool _updatingFilters;

        //public ObservableCollection<IncomingCallEntry> Calls { get; } = new();
        private ObservableCollection<IncomingCallEntry> _calls = new();
        public ObservableCollection<IncomingCallEntry> Calls
        {
            get => _calls;
            private set
            {
                _calls = value;
                OnPropertyChanged();
            }
        }

        public IncomingCallEntry SelectedCall { get; set; }

        public DateTime FromDate
        {
            get => _fromDate;
            set
            {
                if (_fromDate == value)
                    return;

                _fromDate = value;
                OnPropertyChanged();
                //ApplyFilters();
            }
        }

        public DateTime ToDate
        {
            get => _toDate;
            set
            {
                if (_toDate == value)
                    return;

                _toDate = value;
                OnPropertyChanged();
                //ApplyFilters();
            }
        }

        public CallsWindow()
        {
            InitializeComponent();

            BindingContext = this;

            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                var culture = System.Globalization.CultureInfo
                    .GetCultureInfo(SipClientSettings.Current.Culture);

                System.Threading.Thread.CurrentThread.CurrentCulture = culture;
                System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
            }

            _eventsReady = true;

            //LoadCallsAsync();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            App.CallsHistory.incomingCallChanged -= CallsHistory_incomingCallChanged;

            App.CallsHistory.incomingCallChanged += CallsHistory_incomingCallChanged;

            if (App.database != null)
            {
                App.database.CallingPersonDeleted -= Database_CallingPersonDeleted;

                App.database.CallingPersonDeleted += Database_CallingPersonDeleted;
            }

            await Task.Yield();

            await LoadCallsAsync(reset: true);
        }

        protected override void OnDisappearing()
        {
            App.CallsHistory.incomingCallChanged -=
                CallsHistory_incomingCallChanged;

            if (App.database != null)
            {
                App.database.CallingPersonDeleted -=
                    Database_CallingPersonDeleted;
            }

            base.OnDisappearing();
        }




        private const int PageSize = 50;
        private int _loadedCount = 0;
        private bool _isLoading = false;
        private bool _hasMoreCalls = true;

        private string filterString = string.Empty;

        private CancellationTokenSource _loadCancellation = new();

        private int _loadVersion;

        private readonly SemaphoreSlim _loadLock = new(1, 1);


        // ------------------------------------
        // LOAD CALLS
        // ------------------------------------
        private async Task LoadCallsAsync(bool reset = false)
        {
            if (App.database == null)
                return;

            if (reset)
            {
                _loadCancellation.Cancel();
                _loadCancellation = new CancellationTokenSource();

                _loadVersion++;
                _loadedCount = 0;
                _hasMoreCalls = true;

                Calls.Clear();
            }

            int version = _loadVersion;
            var token = _loadCancellation.Token;

            await _loadLock.WaitAsync();

            try
            {
                if (token.IsCancellationRequested || !_hasMoreCalls)
                    return;

                _isLoading = true;

                DateTime from = FromDate.Date;
                DateTime to = ToDate.Date.AddDays(1);

                string search = filterString.Trim();
                int skip = _loadedCount;

                var totalTimer = System.Diagnostics.Stopwatch.StartNew();

                var results = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();

                    var dbTimer = System.Diagnostics.Stopwatch.StartNew();

                    using var db = App.database.NewDBContext();

                    System.Diagnostics.Debug.WriteLine(
                        $"CALLS DB CONTEXT: {dbTimer.ElapsedMilliseconds} ms");

                    var query = db.CallSet
                        .Where(x =>
                            x.CallDate >= from &&
                            x.CallDate < to);

                    // DATABASE SEARCH

                    if (search.Length >= 3)
                    {
                        query = query.Where(x =>
                            (x.CallingNumber != null &&
                             x.CallingNumber.Contains(search)) ||

                            (x.Notes != null &&
                             x.Notes.Contains(search)) ||

                            (x.SpeechRecognitionSummary != null &&
                             x.SpeechRecognitionSummary.Contains(search)) ||

                            (x.CallingPerson != null &&
                             x.CallingPerson.Name.Contains(search)) ||

                            (x.User != null &&
                             x.User.UserName.Contains(search)));
                    }

                    // OPTIMIZED QUERY

                    var sqlTimer = System.Diagnostics.Stopwatch.StartNew();

                    var rows = query
                        .OrderByDescending(x => x.CallDate)
                        .ThenByDescending(x => x.Id)
                        .Skip(skip)
                        .Take(PageSize)
                        .Select(x => new
                        {
                            x.Id,
                            x.CallingPersonId,
                            x.CallingNumber,
                            x.CallDate,
                            x.CallUID,
                            x.Notes,
                            x.SpeechRecognitionSummary,
                            x.Answered,

                            CallerName = x.CallingPerson != null
                                ? x.CallingPerson.Name
                                : null,

                            UserName = x.User != null
                                ? x.User.UserName
                                : null
                        })
                        .ToList();

                    sqlTimer.Stop();
                    // Get distinct contacts from the current page.
                    var countTimer = System.Diagnostics.Stopwatch.StartNew();
                    var personIds = rows
                        .Where(x => x.CallingPersonId.HasValue)
                        .Select(x => x.CallingPersonId.Value)
                        .Distinct()
                        .ToList();

                    // Count all calls for these contacts.
                    var callCounts = db.CallSet
                        .Where(x =>
                            x.CallingPersonId.HasValue &&
                            personIds.Contains(x.CallingPersonId.Value))
                        .GroupBy(x => x.CallingPersonId.Value)
                        .Select(g => new
                        {
                            CallingPersonId = g.Key,
                            Count = g.Count()
                        })
                        .ToDictionary(
                            x => x.CallingPersonId,
                            x => x.Count);

                    countTimer.Stop();
                    System.Diagnostics.Debug.WriteLine($"CALLS COUNT QUERY: {countTimer.ElapsedMilliseconds} ms");
                    System.Diagnostics.Debug.WriteLine($"CALLS SQL QUERY: {sqlTimer.ElapsedMilliseconds} ms");

                    token.ThrowIfCancellationRequested();

                    // CREATE DISPLAY ENTRIES

                    var entries = rows.Select(x =>
                    {
                        var call = new Call
                        {
                            Id = x.Id,
                            CallingNumber = x.CallingNumber,
                            CallDate = x.CallDate,
                            CallUID = x.CallUID,
                            Notes = x.Notes,
                            SpeechRecognitionSummary =
                                x.SpeechRecognitionSummary,
                            Answered = x.Answered
                        };

                        return new IncomingCallEntry
                        {
                            CallerId = x.CallingNumber,
                            CallerName = x.CallerName,
                            CallingTimestab = x.CallDate.ToString(),

                            CallEntity = call,
                            CallID = x.CallUID,


                            CallsCount =
                                x.CallingPersonId.HasValue &&
                                callCounts.TryGetValue(
                                    x.CallingPersonId.Value,
                                    out int count)
                                    ? count
                                    : 0,

                            UserName = x.UserName,

                            SearchText =
                                $"{x.CallingNumber} " +
                                $"{x.CallerName} " +
                                $"{x.Notes} " +
                                $"{x.SpeechRecognitionSummary} " +
                                $"{x.UserName}"
                        };

                    }).ToList();

                    return entries;

                }, token);

                // IGNORE OUTDATED RESULTS

                if (token.IsCancellationRequested ||
                    version != _loadVersion)
                    return;

                // UPDATE UI

                var uiTimer = System.Diagnostics.Stopwatch.StartNew();
                if (skip == 0)
                {
                    Calls = new ObservableCollection<IncomingCallEntry>(results);
                }
                else
                {
                    foreach (var entry in results)
                        Calls.Add(entry);
                }
                //foreach (var entry in results)
                //{
                //    Calls.Add(entry);
                //}

                uiTimer.Stop();

                _loadedCount += results.Count;

                _hasMoreCalls = results.Count == PageSize;

                totalTimer.Stop();

                System.Diagnostics.Debug.WriteLine(
                    $"CALLS UI UPDATE: {uiTimer.ElapsedMilliseconds} ms");

                System.Diagnostics.Debug.WriteLine(
                    $"CALLS TOTAL LOAD: {totalTimer.ElapsedMilliseconds} ms");

                System.Diagnostics.Debug.WriteLine(
                    $"CALLS LOADED: {_loadedCount}");
            }
            catch (OperationCanceledException)
            {
                // Search or date range changed.
            }
            catch (Exception ex)
            {
                App.KeepLogFile(
                    $"[CALL HISTORY ERROR] {ex}");

                System.Diagnostics.Debug.WriteLine(ex);
            }
            finally
            {
                _isLoading = false;
                _loadLock.Release();
            }
        }
        //private async Task LoadCallsAsync(bool reset = false)
        //{
        //    if (App.database == null)
        //        return;

        //    if (reset)
        //    {
        //        _loadCancellation.Cancel();
        //        _loadCancellation = new CancellationTokenSource();

        //        _loadVersion++;

        //        _loadedCount = 0;
        //        _hasMoreCalls = true;

        //        Calls.Clear();
        //    }

        //    int version = _loadVersion;
        //    var token = _loadCancellation.Token;

        //    await _loadLock.WaitAsync();

        //    try
        //    {
        //        if (token.IsCancellationRequested || !_hasMoreCalls)
        //            return;

        //        _isLoading = true;

        //        DateTime from = FromDate.Date;
        //        DateTime to = ToDate.Date.AddDays(1);

        //        string search = filterString.Trim();
        //        int skip = _loadedCount;

        //        var results = await Task.Run(() =>
        //        {
        //            token.ThrowIfCancellationRequested();

        //            using var db = App.database.NewDBContext();

        //            var query = db.CallSet
        //                .Where(x =>
        //                    x.CallDate >= from &&
        //                    x.CallDate < to);

        //            // Search all matching database records.
        //            if (search.Length >= 3)
        //            {
        //                query = query.Where(x =>
        //                    (x.CallingNumber != null &&
        //                     x.CallingNumber.Contains(search)) ||

        //                    (x.Notes != null &&
        //                     x.Notes.Contains(search)) ||

        //                    (x.SpeechRecognitionSummary != null &&
        //                     x.SpeechRecognitionSummary.Contains(search)) ||

        //                    (x.CallingPerson != null &&
        //                     x.CallingPerson.Name.Contains(search)) ||

        //                    (x.User != null &&
        //                     x.User.UserName.Contains(search)));
        //            }

        //            // Project related data while context is alive.
        //            var rows = query
        //                .OrderByDescending(x => x.CallDate)
        //                .ThenByDescending(x => x.Id)
        //                .Skip(skip)
        //                .Take(PageSize)
        //                .Select(x => new
        //                {
        //                    Call = x,

        //                    CallerName = x.CallingPerson != null
        //                        ? x.CallingPerson.Name
        //                        : null,

        //                    CallsCount = x.CallingPerson != null
        //                        ? x.CallingPerson.Calls.Count()
        //                        : 0,

        //                    UserName = x.User != null
        //                        ? x.User.UserName
        //                        : null
        //                })
        //                .ToList();

        //            token.ThrowIfCancellationRequested();

        //            return rows.Select(x => new IncomingCallEntry
        //            {
        //                CallerId = x.Call.CallingNumber,
        //                CallerName = x.CallerName,
        //                CallingTimestab = x.Call.CallDate.ToString(),
        //                CallEntity = x.Call,
        //                CallID = x.Call.CallUID,
        //                CallsCount = x.CallsCount,
        //                UserName = x.UserName,

        //                SearchText =
        //                    $"{x.Call.CallingNumber} " +
        //                    $"{x.CallerName} " +
        //                    $"{x.Call.Notes} " +
        //                    $"{x.Call.SpeechRecognitionSummary} " +
        //                    $"{x.UserName}"
        //            }).ToList();

        //        }, token);

        //        // Ignore results from an obsolete search or date range.
        //        if (token.IsCancellationRequested ||
        //            version != _loadVersion)
        //            return;

        //        foreach (var entry in results)
        //        {
        //            Calls.Add(entry);
        //        }

        //        _loadedCount += results.Count;

        //        _hasMoreCalls = results.Count == PageSize;
        //    }
        //    catch (OperationCanceledException)
        //    {
        //        // Expected when filters change.
        //    }
        //    catch (Exception ex)
        //    {
        //        App.KeepLogFile(
        //            $"[CALL HISTORY ERROR] {ex}");

        //        System.Diagnostics.Debug.WriteLine(ex);
        //    }
        //    finally
        //    {
        //        _isLoading = false;
        //        _loadLock.Release();
        //    }
        //}

        private async void CallsCollection_RemainingItemsThresholdReached(object sender, EventArgs e)
        {
            await LoadCallsAsync();
        }


        //private void LoadCalls()
        //{
        //    if (!_eventsReady || App.database == null)
        //        return;

        //    var rawCalls = App.database.CallSet
        //        .Where(x =>
        //            x.CallDate >= FromDate.Date &&
        //            x.CallDate < ToDate.Date.AddDays(1))
        //        .OrderByDescending(x => x.CallDate)
        //        .ToList();

        //    allLoadedCalls = rawCalls
        //        .Select(GetIncomingCallEntryFor)
        //        .Where(x => x != null)
        //        .ToList()!;

        //    ApplyFilters();
        //}

        //private void LoadCalls()
        //{
        //    if (!_eventsReady)
        //        return;

        //    if (App.database == null)
        //        return;

        //    if (CallsWithNotes.IsChecked)
        //    {
        //        LoadCallsWithNotes();
        //    }
        //    else if (AllCalls.IsChecked)
        //    {
        //        LoadAllCalls();
        //    }
        //    else
        //    {
        //        LoadRecentCalls();
        //    }

        //    ApplyFilters();
        //}

        //private void LoadAllCalls()
        //{
        //    var rawCalls = App.database.CallSet
        //        .OrderByDescending(x => x.CallDate)
        //        .Take(1000)
        //        .ToList();

        //    allLoadedCalls = rawCalls
        //        .Select(GetIncomingCallEntryFor)
        //        .Where(x => x != null)
        //        .ToList()!;
        //}

        //private void LoadRecentCalls()
        //{
        //    allLoadedCalls =
        //        App.CallsHistory.IncommingCalls.ToList();
        //}

        //private void LoadCallsWithNotes()
        //{
        //    var rawCalls = App.database.CallSet
        //        .Where(x =>
        //            x.CallDate >= FromDate.Date &&
        //            x.CallDate < ToDate.Date.AddDays(1) &&
        //            x.Notes != null &&
        //            x.Notes != "")
        //        .OrderByDescending(x => x.CallDate)
        //        .ToList();

        //    allLoadedCalls = rawCalls
        //        .Select(GetIncomingCallEntryFor)
        //        .Where(x => x != null)
        //        .ToList()!;
        //}

        // ------------------------------------
        // CONVERT DATABASE CALL TO ENTRY
        // ------------------------------------

        //private IncomingCallEntry GetIncomingCallEntryFor(Call call)
        //{
        //    if (call == null)
        //        return null;

        //    if (!callEntries.TryGetValue(call, out var entry))
        //    {
        //        entry = new IncomingCallEntry()
        //        {
        //            CallerId = call.CallingNumber,
        //            CallerName = call.CallingPerson?.Name,
        //            CallingTimestab = call.CallDate.ToString(),
        //            CallEntity = call,
        //            CallID = call.CallUID,
        //            CallsCount = call.CallingPerson?.Calls.Count,
        //            UserName = call.User?.UserName
        //        };

        //        callEntries[call] = entry;
        //    }

        //    entry.SearchText =
        //        $"{call.CallingNumber} " +
        //        $"{call.CallingPerson?.Name} " +
        //        $"{call.Notes} " +
        //        $"{call.SpeechRecognitionSummary} " +
        //        $"{call.User?.UserName}";

        //    return entry;
        //}

        // ------------------------------------
        // FILTERING
        // ------------------------------------

        //private void ApplyFilters()
        //{
        //    if (!_eventsReady)
        //        return;

        //    var filtered = allLoadedCalls
        //        .Where(FazySearch)
        //        .ToList();

        //    Calls.Clear();

        //    foreach (var call in filtered)
        //        Calls.Add(call);
        //}

        //private bool FazySearch(IncomingCallEntry entry)
        //{
        //    if (entry == null)
        //        return false;

        //    if (!string.IsNullOrWhiteSpace(filterString))
        //    {
        //        if (filterString.Length >= 3)
        //        {
        //            if (entry.SearchText?.IndexOf(
        //                filterString,
        //                StringComparison.OrdinalIgnoreCase) < 0)
        //            {
        //                return false;
        //            }
        //        }
        //    }

        //    if (entry.CallEntity?.CallDate != null)
        //    {
        //        var date = entry.CallEntity.CallDate;

        //        if (date < FromDate.Date)
        //            return false;

        //        if (date >= ToDate.Date.AddDays(1))
        //            return false;
        //    }

        //    return true;
        //}




        // ------------------------------------
        // SEARCH
        // ------------------------------------
        private CancellationTokenSource _searchCancellation;
        private async void SearchField_TextChanged(object sender, TextChangedEventArgs e)
        {
            filterString = e.NewTextValue ?? string.Empty;

            _searchCancellation?.Cancel();
            _searchCancellation?.Dispose();

            _searchCancellation = new CancellationTokenSource();

            var token = _searchCancellation.Token;

            try
            {
                await Task.Delay(300, token);

                if (token.IsCancellationRequested)
                    return;

                await LoadCallsAsync(reset: true);
            }
            catch (OperationCanceledException)
            {
                // User continued typing.
            }
        }

        // ------------------------------------
        // DATE FILTER
        // ------------------------------------
        private async void DateFilter_Changed(object sender, DateChangedEventArgs e)
        {
            if (!_eventsReady)
                return;

            await LoadCallsAsync(reset: true);
        }
        //private void DateFilter_Changed(            object sender,            DateChangedEventArgs e)
        //{
        //    if (!_eventsReady)
        //        return;

        //    LoadCalls();
        //}

        // ------------------------------------
        // ALL CALLS CHECKBOX
        // ------------------------------------

        //private void AllCalls_CheckedChanged(object sender, CheckedChangedEventArgs e)
        //{
        //    if (!_eventsReady || _updatingFilters)
        //        return;

        //    if (e.Value)
        //    {
        //        _updatingFilters = true;
        //        CallsWithNotes.IsChecked = false;
        //        _updatingFilters = false;
        //    }

        //    LoadCalls();
        //}

        // ------------------------------------
        // CALLS WITH NOTES CHECKBOX
        // ------------------------------------

        //private void CallsWithNotes_CheckedChanged(object sender, CheckedChangedEventArgs e)
        //{
        //    if (!_eventsReady || _updatingFilters)
        //        return;

        //    if (e.Value)
        //    {
        //        _updatingFilters = true;
        //        AllCalls.IsChecked = false;
        //        _updatingFilters = false;
        //    }

        //    LoadCalls();
        //}

        // ------------------------------------
        // LIVE CALL HISTORY UPDATE
        // ------------------------------------

        private void CallsHistory_incomingCallChanged(object sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await LoadCallsAsync(reset: true);
            });
        }

        // ------------------------------------
        // CONTACT DELETED
        // ------------------------------------

        private void Database_CallingPersonDeleted(object sender, CallingPerson e)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                //callEntries.Clear();
                await LoadCallsAsync();
            });
        }

        // ------------------------------------
        // DOUBLE TAP
        // ------------------------------------

        private async void Call_DoubleTapped(object sender, TappedEventArgs e)
        {
            if (sender is BindableObject element && element.BindingContext is IncomingCallEntry call)
            {
                SelectedCall = call;

                await OpenCallAsync(call);
            }
        }

        // ------------------------------------
        // CALL BUTTON
        // ------------------------------------

        private async void CallButton_Clicked(object sender, EventArgs e)
        {
            if (sender is Button button && button.CommandParameter is IncomingCallEntry call)
            {
                SelectedCall = call;

                await MakeCallAsync(call);
            }
        }

        // ------------------------------------
        // CONTACT BUTTON
        // ------------------------------------

        private async void ContactButton_Clicked(object sender, EventArgs e)
        {
            if (sender is Button button && button.CommandParameter is IncomingCallEntry call)
            {
                SelectedCall = call;

                await OpenContactAsync(call);
            }
        }

        // ------------------------------------
        // OPEN CALL DETAILS
        // ------------------------------------

        private Task OpenCallAsync(IncomingCallEntry call)
        {
            // Connect to the MAUI SoftPhone page.
            // Navigation depends on your existing SoftPhone implementation.

            return Task.CompletedTask;
        }

        // ------------------------------------
        // MAKE SIP CALL
        // ------------------------------------
        private bool _openingHistoryPhone = false;

        private async Task MakeCallAsync(IncomingCallEntry call)
        {
            if (_openingHistoryPhone)
                return;

            string number = call?.CallerId?.Trim();

            if (string.IsNullOrWhiteSpace(number))
            {
                await DisplayAlert("CallCRM", "No telephone number available.", "OK");

                return;
            }

            var app = Application.Current as App;

            if (app == null)
                return;

            // SIP must be available.
            if (app.SIPPhone?.Online != true)
            {
                await DisplayAlert("CallCRM", "SIP is not connected.", "OK");

                return;
            }

            // Do not interrupt another call or temporary SoftPhone.
            var previousPhone = app.CurrentSoftPhone;

            if (previousPhone?.DisplayMode == SoftPhoneDisplayMode.CallingTask ||
                previousPhone?.CallIsActive == true ||
                previousPhone?.EndOfCallVisibility == true)
            {
                await DisplayAlert("CallCRM", "Another call or temporary SoftPhone is active.", "OK");

                return;
            }

            var navigation = Application.Current.MainPage.Navigation;

            if (navigation.ModalStack.Count > 0)
            {
                await DisplayAlert("CallCRM", "Close the current dialog before calling.", "OK");

                return;
            }

            _openingHistoryPhone = true;

            SoftPhone temporaryPhone = null;
            bool opened = false;

            try
            {
                // Create a new temporary SoftPhone.
                temporaryPhone = new SoftPhone();

                // Configure it for Calls History.
                temporaryPhone.ConfigureCallHistoryMode(previousPhone, number, call.CallerName);

                // Open the SoftPhone.
                await navigation.PushModalAsync(temporaryPhone);

                opened = true;

                // Keep the main SoftPhone unchanged.
                app.CurrentSoftPhone = temporaryPhone;

                App.KeepLogFile(
                    $"[CALL HISTORY] Temporary SoftPhone opened: {number}");

                // Wait until the user presses Close.
                await temporaryPhone.WaitForUserCloseAsync();

                // Restore the previous SoftPhone.
                await app.RequestSoftPhoneDismissalAsync(temporaryPhone);
            }
            catch (Exception ex)
            {
                App.KeepLogFile(
                    $"[CALL HISTORY ERROR] {ex}");

                if (opened && temporaryPhone != null)
                {
                    await app.RequestSoftPhoneDismissalAsync(temporaryPhone);
                }
                else if (ReferenceEquals(app.CurrentSoftPhone, temporaryPhone))
                {
                    app.CurrentSoftPhone = previousPhone;
                }

                await DisplayAlert(
                    "CallCRM",
                    "Unable to open the SoftPhone.",
                    "OK");
            }
            finally
            {
                _openingHistoryPhone = false;
            }
        }
        //private async Task MakeCallAsync(IncomingCallEntry call)
        //{
        //    if (call == null || string.IsNullOrWhiteSpace(call.CallerId))
        //        return;

        //    var app = Application.Current as App;

        //    if (app == null)
        //        return;

        //    if (app.SIPPhone?.Online != true)
        //    {
        //        await DisplayAlert("CallCRM", "SIP is not connected.", "OK");

        //        return;
        //    }

        //    // Do not open another phone during an active call.
        //    var current = app.CurrentSoftPhone;

        //    if (current?.SipCall != null || current?.CallIsActive == true)
        //    {
        //        await DisplayAlert("CallCRM", "Another call is currently active.", "OK");

        //        return;
        //    }

        //    string number = call.CallerId.Trim();

        //    try
        //    {
        //        var previousPhone = app.CurrentSoftPhone;

        //        var temporaryPhone = new SoftPhone();

        //        // Reuse the existing temporary SoftPhone mode.
        //        temporaryPhone.ConfigureCallingTaskMode(previousPhone);

        //        // Only the selected telephone number.
        //        temporaryPhone.ConfigureTaskNumbers(
        //            new[] { number });

        //        // Keep the main SoftPhone untouched.
        //        app.CurrentSoftPhone = temporaryPhone;

        //        // Open without automatically dialing.
        //        await Navigation.PushModalAsync(temporaryPhone);

        //        App.KeepLogFile(                    $"[CALL HISTORY] Temporary SoftPhone opened: {number}");
        //        // Wait until the user closes the temporary phone.
        //        await temporaryPhone.WaitForUserCloseAsync();

        //        // Use the existing safe dismissal mechanism.
        //        await app.RequestSoftPhoneDismissalAsync(temporaryPhone);
        //    }
        //    catch (Exception ex)
        //    {
        //        App.KeepLogFile($"[CALL HISTORY PHONE ERROR] {ex}");
        //        await DisplayAlert("CallCRM", $"Unable to open SoftPhone: {ex.Message}",
        //            "OK");
        //    }
        //}

        // ------------------------------------
        // OPEN CONTACT
        // ------------------------------------

        private Task OpenContactAsync(IncomingCallEntry call)
        {
            // Connect to the MAUI contact/notes page.

            return Task.CompletedTask;
        }
    }
}