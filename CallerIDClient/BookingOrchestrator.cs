
using CallerIDClient;
using Microsoft.Graph.DeviceAppManagement.ManagedAppRegistrations.Item.IntendedPolicies;
using Microsoft.Recognizers.Text;
using Microsoft.Recognizers.Text.Matcher;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace RealtimeBooking
{
    public sealed class BookingOrchestrator
    {
        //private readonly OllamaBookingNLU _nlu;
        private readonly AzureBookingNLU _nlu;
        //private readonly string[] _allowedInspectionTypes;
        private readonly TimeSpan _windowSpan = TimeSpan.FromSeconds(10);
        private readonly Queue<(DateTime ts, string text)> _chunks = new Queue<(DateTime ts, string text)>();
        private readonly StringBuilder _window = new StringBuilder();
        private DateTime _lastCall = DateTime.MinValue;
        private string _lastStage = "none";
        private int _emergingCount = 0;
        private int _activeCount = 0;
        private readonly BookingContext _ctx;

        // Expose latest result / collected entities
        public Entities CollectedEntities { get; } = new Entities();

        // UI events you can bind in WPF
        public event Action<DateTime, int> ShowFirstAvailableSlot;
        //public event Action ShowAlternatives;
        //public event Action<DateTime, DateTime> SuggestExact;
        // BookingOrchestrator.cs
        public event Action<DateTime> ProposedStart;  // optional, start-only event

        public enum ConversationState
        {
            SmallTalk,
            Transition,
            Business
        }

        private ConversationState _convState = ConversationState.SmallTalk;
        private double _stateScore = 0;

        private void AppendTranscript(BookingNLUResult res, string text)
        {
            var item = new TranscriptItem
            {
                ts = DateTime.UtcNow,
                speaker = res?.speaker ?? "",
                text = text ?? "",
                topic_relevance = res?.topic_relevance ?? "",
                intent_stage = res?.intent_stage ?? "",
                state = _convState // state *before* we change it with current signals
            };
            lock (_txLock)
            {
                _transcript.Add(item);
            }
        }

        private void UpdateQualityMetrics(BookingNLUResult res)
        {
            // Measure elapsed time since last NLU return
            var seconds = (DateTime.UtcNow - _lastSegmentTime).TotalSeconds;
            _lastSegmentTime = DateTime.UtcNow;

            // If you already do this elsewhere, keep one implementation only.
            switch (res?.topic_relevance)
            {
                case "useful":
                    _usefulSeconds += seconds;
                    break;
                case "generic":
                case "offtopic":
                    _rubbishSeconds += seconds;
                    break;
            }
        }

        private readonly Domain _domain;

        //public BookingOrchestrator(OllamaBookingNLU nlu, KteoDomain domain)
        public BookingOrchestrator(AzureBookingNLU nlu, Domain domain, BookingContext ctx)
        {
            _domain = domain;
            _nlu = nlu;
            //_domain = domain ?? throw new ArgumentNullException(nameof(domain));
            _ctx = ctx;


            try
            {
                if (GlobalSemanticMap.Current == null)
                {

                    GlobalSemanticMap.LoadFromFile("https://asfameazure.blob.core.windows.net/applications/CallCRM/global.xml");

                    (App.Current as App).KeepLogFile("[Semantic] GlobalSemantic.xml loaded from " + "https://asfameazure.blob.core.windows.net/applications/CallCRM/global.xml");
                }
            }
            catch (Exception ex)
            {
                (App.Current as App).KeepLogFile("[Semantic] Load failed: " + ex.Message);
            }

            _nluWorkerTimer = new System.Timers.Timer(450);  // it was 300ms debounce
            _nluWorkerTimer.Elapsed += async (_, __) => await ProcessNluQueueAsync();
            _nluWorkerTimer.AutoReset = true;
            _nluWorkerTimer.Start();

        }

        private DateTime? BuildAnchorDate(DateIntent di)
        {
            if (di == null)
                return null;

            DateTime? date = null;
            TimeSpan? time = null;

            if (!string.IsNullOrWhiteSpace(di.Date))
            {
                if (DateTime.TryParse(di.Date, out var d))
                    date = d.Date;
            }

            if (!string.IsNullOrWhiteSpace(di.Time))
            {
                if (TimeSpan.TryParse(di.Time, out var ts))
                    time = ts;
            }

            // date + time
            if (date.HasValue && time.HasValue)
            {
                return date.Value.Date + time.Value;
            }

            // date only
            if (date.HasValue)
            {
                return date.Value.Date;
            }

            // time only
            if (time.HasValue)
            {
                if (_pendingStartUtc.HasValue)
                {
                    var baseDate = _pendingStartUtc.Value.ToLocalTime().Date;
                    return baseDate + time.Value;
                }

                return DateTime.Today + time.Value;
            }

            return null;
        }



        private static DateTime ResolveWeekday(string weekday)
        {
            weekday = weekday.Trim().ToLowerInvariant();

            DayOfWeek target;

            switch (weekday)
            {
                case "monday":
                    target = DayOfWeek.Monday;
                    break;

                case "tuesday":
                    target = DayOfWeek.Tuesday;
                    break;

                case "wednesday":
                    target = DayOfWeek.Wednesday;
                    break;

                case "thursday":
                    target = DayOfWeek.Thursday;
                    break;

                case "friday":
                    target = DayOfWeek.Friday;
                    break;

                case "saturday":
                    target = DayOfWeek.Saturday;
                    break;

                case "sunday":
                    target = DayOfWeek.Sunday;
                    break;

                default:
                    return DateTime.Today;
            }

            var d = DateTime.Today;

            while (d.DayOfWeek != target)
                d = d.AddDays(1);

            return d;
        }

        private void ApplyNluSignals(BookingNLUResult res)
        {
            // Stabilize
            _stateScore *= 0.85;

            // Topic relevance signal
            switch (res.topic_relevance)
            {
                case "useful": _stateScore += 1.0; break;
                case "generic": _stateScore += 0.0; break;
                case "offtopic": _stateScore -= 1.0; break;
            }

            // Intent stage signal
            switch (res.intent_stage)
            {
                case "active": _stateScore += 1.0; break;
                case "emerging": _stateScore += 0.5; break;
                case "none": _stateScore -= 0.25; break;
            }

            // State thresholds
            if (_stateScore >= 2.0)
                _convState = ConversationState.Business;
            else if (_stateScore <= -2.0)
                _convState = ConversationState.SmallTalk;
            else
                _convState = ConversationState.Transition;
        }



        //private async Task ProcessNluResult(ConversationIntent res, DateIntent dateIntent, string text)
        //{


        //    (App.Current as App).KeepLogFile($"[ORCH] enter ProcessNluResult {DateTime.Now:HH:mm:ss.fff}");

        //    if (res == null)
        //        return;

        //    if (dateIntent != null)
        //    {
        //        (App.Current as App).KeepLogFile("[PROCESS DATE INTENT] " + Newtonsoft.Json.JsonConvert.SerializeObject(dateIntent));
        //    }

        //    if (res.requested_time == null)
        //        res.requested_time = new RequestedTime();

        //    if (res.intent_stage == null)
        //        res.intent_stage = "";


        //    var semantic = GlobalSemanticMap.Current;

        //    if (semantic != null && semantic.IsNegativeExpression(text))
        //    {
        //        (App.Current as App).KeepLogFile("[ORCH FIX] Negative detected (from semantic map) — ignoring time");
        //        return;
        //    }



        //    // ✅ AI-FIRST: trust NLU only
        //    DateTime? dateOnlyLocal = null;
        //    TimeSpan? clock = null;
        //    string daypartKey = !string.IsNullOrWhiteSpace(res?.daypart) ? res.daypart.ToLowerInvariant() : null;



        //    // ✅ Date + time from NLU
        //    if (!string.IsNullOrWhiteSpace(res?.requested_time?.iso_start))
        //    {

        //        (App.Current as App).KeepLogFile($"[NLU RAW ISO_START] [{res.requested_time.iso_start}]");

        //        DayOfWeek? semanticWeekday = null;

        //        if (GlobalSemanticMap.Current.TryGetWeekday(GlobalSemanticMap.Current.NormalizeText(text), out var wd))
        //        {
        //            semanticWeekday = wd;

        //            (App.Current as App).KeepLogFile($"[ORCH FIX] Semantic weekday → {semanticWeekday}");
        //        }


        //        if (DateTime.TryParse(res.requested_time.iso_start, out var parsedv))
        //        {

        //            // ✅ FIX: validate weekday vs semantic intent
        //            if (semanticWeekday.HasValue)
        //            {
        //                if (parsedv.DayOfWeek != semanticWeekday.Value)
        //                {
        //                    (App.Current as App).KeepLogFile($"[ORCH FIX] Weekday mismatch: {parsedv:dddd} → fixing to {semanticWeekday}");

        //                    // reuse your own logic from SemanticMap ✅
        //                    int todayIndex = (int)DateTime.Today.DayOfWeek;
        //                    if (todayIndex == 0) todayIndex = 7;

        //                    int targetIndex = semanticWeekday.Value == DayOfWeek.Sunday ? 7 : (int)semanticWeekday.Value;

        //                    int delta = targetIndex - todayIndex;
        //                    if (delta <= 0) delta += 7;

        //                    var correctedDate = DateTime.Today.AddDays(delta);

        //                    parsedv = new DateTime(
        //                        correctedDate.Year,
        //                        correctedDate.Month,
        //                        correctedDate.Day,
        //                        parsedv.Hour,
        //                        parsedv.Minute,
        //                        0
        //                    );


        //                    (App.Current as App).KeepLogFile($"[ORCH FIX] Corrected date → {parsedv:yyyy-MM-dd HH:mm}");
        //                }
        //            }

















        //            // ✅ FIX YEAR (THIS IS THE REAL SOLUTION)
        //            if (parsedv.Year < DateTime.Now.Year)
        //            {
        //                (App.Current as App).KeepLogFile($"[NLU FIX] Invalid year {parsedv.Year}, correcting.");

        //                parsedv = new DateTime(
        //                    DateTime.Now.Year,
        //                    parsedv.Month,
        //                    parsedv.Day,
        //                    parsedv.Hour,
        //                    parsedv.Minute,
        //                    0
        //                );

        //                // ✅ If still in the past → push to next year
        //                if (parsedv < DateTime.Now.Date)
        //                {
        //                    parsedv = parsedv.AddYears(1);
        //                }
        //            }

        //            dateOnlyLocal = parsedv.Date;

        //            if (parsedv.TimeOfDay != TimeSpan.Zero)
        //            {
        //                clock = parsedv.TimeOfDay;
        //            }

        //            (App.Current as App).KeepLogFile($"[ORCH] NLU date → {parsedv:yyyy-MM-dd HH:mm}");
        //        }


        //    }





        //    //if (clock.HasValue)
        //    //{
        //    //    int inputHour = clock.Value.Hours;

        //    //    int startHour = TaskManager.Current.Hour;
        //    //    int workingHours = TaskManager.Current.WorkingHours;



        //    // ✅ FALLBACK: use semantic map instead of hardcoding
        //    if (!dateOnlyLocal.HasValue && string.IsNullOrWhiteSpace(res?.requested_time?.iso_start))
        //    {
        //        if (GlobalSemanticMap.Current.TryExtractPureDateFromSemanticMap(text, out var forcedDate))
        //        {
        //            dateOnlyLocal = forcedDate.Date;

        //            (App.Current as App).KeepLogFile($"[ORCH FIX] Semantic fallback date → {forcedDate:yyyy-MM-dd}");
        //        }
        //    }

        //    bool hasTimeSignal = dateOnlyLocal.HasValue || clock.HasValue || daypartKey != null;

        //    if (!hasTimeSignal)
        //    {
        //        (App.Current as App).KeepLogFile("[ORCH FIX] Ignoring weak NLU result (no time signal)");
        //        return;
        //    }



        //    // 0) Who spoke?
        //    var speaker = res?.speaker?.ToLowerInvariant() ?? "customer";



        //    // ✅ HANDLE EMERGING (MISSING IN YOUR CURRENT CODE)
        //    if (res.intent_stage == "emerging")
        //    {


        //        // Build anchor from parsed date (day only)
        //        //DateTime anchorDate = DateTime.Parse(res.requested_time.iso_start);
        //        if (!DateTime.TryParse(res.requested_time.iso_start, out var anchorDate))
        //            return;

        //        // Search first available slot for that day (holiday skip included)
        //        var slot = await TaskManager.GetFirstAvailableSlot(anchorDate);
        //        if (slot.HasValue)
        //        {
        //            _ctx.SetProposal(slot.Value);
        //            _pendingStartUtc = slot.Value.ToUniversalTime();
        //            MarkSlotAsProposed(slot.Value);

        //            // ✅ FIRE UI EVENTS (THIS UPDATES YOUR UI!)
        //            ProposedStart?.Invoke(slot.Value);
        //            ShowFirstAvailableSlot?.Invoke();


        //            (App.Current as App).KeepLogFile($"[ORCH] Emerging → Proposing {slot.Value:yyyy-MM-dd HH:mm}");
        //        }

        //        return;  // ✅ VERY IMPORTANT: STOP HERE
        //    }


        //    // 1) Is there any time signal?
        //    //bool hasAnyTimeSignal = weekday.HasValue || daypartKey != null || clock.HasValue || !string.IsNullOrWhiteSpace(res?.requested_time?.iso_start);
        //    bool hasAnyTimeSignal = dateOnlyLocal.HasValue || daypartKey != null || clock.HasValue;


        //    //// 2) If AGENT is speaking, allow proposals while in Business (override)
        //    //if (speaker == "agent" && hasAnyTimeSignal)
        //    //{
        //    //    _convState = ConversationState.Business;
        //    //    _stateScore = Math.Max(_stateScore, 2.0);
        //    //}


        //    //// 2) Force Business if anything meaningful exists
        //    ////if (HasValidPendingOffer() || weekday.HasValue || daypartKey != null || clock.HasValue)
        //    //if (HasValidPendingOffer() || hasAnyTimeSignal)
        //    //{
        //    //    _convState = ConversationState.Business;
        //    //    _stateScore = Math.Max(_stateScore, 2.0);
        //    //}

        //    if (hasAnyTimeSignal || HasValidPendingOffer())
        //    {
        //        _convState = ConversationState.Business;
        //        _stateScore = Math.Max(_stateScore, 2.0);
        //    }




        //    bool hasExplicitDate = dateOnlyLocal.HasValue;

        //    bool isTimeOnly =
        //        !hasExplicitDate &&
        //        clock.HasValue;

        //    bool isDaypartOnly =
        //        !hasExplicitDate &&
        //        daypartKey != null;


        //    if (isTimeOnly && _pendingStartUtc.HasValue)
        //    {
        //        if (!clock.HasValue)
        //            return;
        //        int inputHour = clock.Value.Hours;

        //        int startHour = TaskManager.Current.Hour;
        //        int workingHours = TaskManager.Current.WorkingHours;

        //        //int half = (int)Math.Ceiling(workingHours / 2.0);
        //        //int afternoonStart = startHour + half;

        //        //int mappedHour = afternoonStart + (inputHour - 1);
        //        // safety (important - prevents division bugs early)
        //        if (workingHours > 0)
        //        {
        //            //                    int half = workingHours / 2;
        //            int half = (int)Math.Ceiling(workingHours / 2.0);

        //            int afternoonStart = startHour + half;

        //            if (inputHour >= 1 && inputHour <= half)
        //            {
        //                int mappedHour = afternoonStart + (inputHour - 1);

        //                clock = TimeSpan.FromHours(mappedHour);


        //                (App.Current as App).KeepLogFile($"[ORCH FIX] Mapping NLU hour {inputHour} → {mappedHour}:00");
        //            }
        //        }
        //    }

        //    if (hasExplicitDate)
        //    {

        //        ClearPendingOffer();
        //        _ctx.ResetProposal();

        //        (App.Current as App).KeepLogFile("[ORCH FIX] New explicit date → reset previous proposal");

        //        var anchor1 = TaskManager.BuildAnchorLocal(
        //            daypartKey,
        //            clock,
        //            dateOnlyLocal,
        //            null
        //        );

        //        var slot = await TaskManager.GetFirstAvailableSlot(anchor1);

        //        if (slot.HasValue)
        //        {
        //            MarkSlotAsProposed(slot.Value);
        //            _ctx.SetProposal(slot.Value);

        //            ProposedStart?.Invoke(slot.Value);
        //            ShowFirstAvailableSlot?.Invoke();
        //        }

        //        return;
        //    }

        //    if (isTimeOnly && _pendingStartUtc.HasValue)
        //    {
        //        var baseDate = _pendingStartUtc.Value.ToLocalTime().Date;
        //        var anchor3 = new DateTime(
        //            baseDate.Year,
        //            baseDate.Month,
        //            baseDate.Day,
        //            clock.Value.Hours,
        //            0,
        //            0
        //        );

        //        var slot = await TaskManager.GetFirstAvailableSlot(anchor3);

        //        if (slot.HasValue)
        //        {
        //            MarkSlotAsProposed(slot.Value);
        //            _ctx.SetProposal(slot.Value);

        //            ProposedStart?.Invoke(slot.Value);
        //            ShowFirstAvailableSlot?.Invoke();
        //        }

        //        return;
        //    }


        //    if (isDaypartOnly && _pendingStartUtc.HasValue)
        //    {
        //        var baseDate = _pendingStartUtc.Value.ToLocalTime().Date;

        //        TimeSpan startTime;

        //        if (daypartKey == "afternoon")
        //            startTime = TimeSpan.FromHours(TaskManager.Current.Hour +
        //                        (int)Math.Ceiling(TaskManager.Current.WorkingHours / 2.0));
        //        else // morning
        //            startTime = TimeSpan.FromHours(TaskManager.Current.Hour);

        //        var anchor2 = baseDate + startTime;

        //        var slot = await TaskManager.GetFirstAvailableSlot(anchor2);

        //        if (slot.HasValue)
        //        {
        //            MarkSlotAsProposed(slot.Value);
        //            _ctx.SetProposal(slot.Value);

        //            ProposedStart?.Invoke(slot.Value);
        //            ShowFirstAvailableSlot?.Invoke();
        //        }

        //        return;
        //    }

        //    // 3) Build anchor → single primitive GFA
        //    var anchor = TaskManager.BuildAnchorLocal(daypartKey, clock, dateOnlyLocal, dateOnlyLocal.HasValue ? null : _pendingStartUtc);


        //    var start = await TaskManager.GetFirstAvailableSlot(anchor);

        //    if (!start.HasValue) return;

        //    if (_pendingStartUtc.HasValue && start.Value.Date != _pendingStartUtc.Value.ToLocalTime().Date)
        //        ClearPendingOffer();

        //    MarkSlotAsProposed(start.Value);
        //    _ctx.SetProposal(start.Value);
        //    ProposedStart?.Invoke(start.Value);
        //    ShowFirstAvailableSlot?.Invoke();

        //}





        private DateTime? _pendingStartUtc;
        private DateTime _pendingOfferAtUtc;
        private const int OfferValiditySeconds = 20;

        // --- New helpers ---------------------------------------------------------
        // Clear pending offer (keeps state consistent when we switch day windows)
        private void ClearPendingOffer()
        {
            _pendingStartUtc = null;
            _pendingOfferAtUtc = DateTime.MinValue;
            //_bookingAlreadyConfirmed = false;
        }





        private bool HasValidPendingOffer() =>
                    _pendingStartUtc.HasValue &&
                    (DateTime.UtcNow - _pendingOfferAtUtc).TotalSeconds < OfferValiditySeconds;

        public void MarkSlotAsProposed(DateTime proposedStartLocal)
        {
            //_bookingAlreadyConfirmed = false;

            var sUtc = proposedStartLocal.Kind == DateTimeKind.Utc
                ? proposedStartLocal
                : proposedStartLocal.ToUniversalTime();

            _pendingStartUtc = sUtc;
            _pendingOfferAtUtc = DateTime.UtcNow;

            // Nudge state into Business so the next customer “ναι” is interpreted
            _stateScore = Math.Max(_stateScore, 2.0);
            _convState = ConversationState.Business;
            _lastStage = "active";
        }


        private static DateTime NormalizeAmbiguousHour(DateTime dt)
        {
            int openHour = TaskManager.Current.Hour;
            int closeHour = openHour + TaskManager.Current.WorkingHours;



            if (dt.Hour >= 1 && dt.Hour <= 6)
            {
                var candidate = dt.AddHours(12);

                if (candidate.Hour >= openHour &&
                    candidate.Hour <= closeHour)
                {
                    (App.Current as App).KeepLogFile($"[TIME FIX] {dt:HH:mm} -> {candidate:HH:mm}");

                    return candidate;
                }
            }

            return dt;
        }

        public event Action<DateTime, bool> BookingConfirmed;

        public void RaiseBookingConfirmed(DateTime bookingDate, bool confirmed)
        {
            (App.Current as App).KeepLogFile($"[RAISE BOOKINGCONFIRMED BEFORE NORMALIZING] date={bookingDate} confirmed={confirmed}");
            bookingDate = NormalizeAmbiguousHour(bookingDate);
            (App.Current as App).KeepLogFile($"[RAISE BOOKING NORMALIZINGCONFIRMED AFTER] date={bookingDate} confirmed={confirmed}");

            while (bookingDate < DateTime.Now)
            {
                bookingDate = bookingDate.AddYears(1);
            }

            (App.Current as App).KeepLogFile($"[RAISE BOOKINGCONFIRMED AFTER] date={bookingDate} confirmed={confirmed}");

            BookingConfirmed?.Invoke(bookingDate, confirmed);
        }

        //private bool _bookingAlreadyConfirmed;

        private async Task ProcessNluQueueAsync()
        {
            if (_nluBusy) return;

            if (!_nluWorkQueue.TryDequeue(out var item))
                return;


            var sw = Stopwatch.StartNew();

            _nluBusy = true;

            try
            {
                var (speaker, text) = item;

                (App.Current as App).KeepLogFile($"[NLU] start classify {sw.ElapsedMilliseconds}");
                // RUN CLASSIFY ASYNC OFF-THREAD
                var intent = await _nlu.ClassifyAsync(text);
                (App.Current as App).KeepLogFile($"[NLU] end classify {sw.ElapsedMilliseconds}");

                (App.Current as App).KeepLogFile("[CLASSIFY RESULT] " + Newtonsoft.Json.JsonConvert.SerializeObject(intent));


                if (intent == null)
                    return;

                (App.Current as App).KeepLogFile($"[NLU] intent.domain is {intent.Domain} {sw.ElapsedMilliseconds}");

                (App.Current as App).KeepLogFile($"[NLU] intent.relative_period is {intent.RelativePeriod} {sw.ElapsedMilliseconds}");

                (App.Current as App).KeepLogFile($"[NLU] intent.duration is {intent.Duration} {sw.ElapsedMilliseconds}");

                switch (intent.Domain)
                {
                    case "booking":
                        {
                            (App.Current as App).KeepLogFile($"[NLU] intent.weekday = {intent.Weekday} and date = {intent.Date} in {sw.ElapsedMilliseconds}");
                            if (intent.Confidence < 60)
                            {
                                (App.Current as App).KeepLogFile($"[NLU] intent.confidence is too low ({intent.Confidence}) {sw.ElapsedMilliseconds}");
                                return;
                            }
                            if (_pendingStartUtc.HasValue)
                            {
                                if (intent.Polarity == "negative")
                                {
                                    (App.Current as App).KeepLogFile($"[NLU] intent.polarity is negative, clearing pending offer {sw.ElapsedMilliseconds}");
                                    //ClearPendingOffer();
                                }
                                if (intent.Intent == "confirmation")
                                {

                                    //if (_bookingAlreadyConfirmed)
                                    //{
                                    //    (App.Current as App).KeepLogFile("Booking already confirmed. Ignoring.");
                                    //    break;
                                    //}
                                    //_bookingAlreadyConfirmed = true;


                                    (App.Current as App).KeepLogFile($"booking _pendingStartUtc is {_pendingStartUtc} {sw.ElapsedMilliseconds}");
                                    if (_pendingStartUtc.HasValue)
                                    {
                                        (App.Current as App).KeepLogFile($"it is here to fire the event {_pendingStartUtc.Value.ToLocalTime()} {sw.ElapsedMilliseconds}");
                                        try
                                        {
                                            (App.Current as App).KeepLogFile($"Before Invoke {_pendingStartUtc.Value.ToLocalTime()} {sw.ElapsedMilliseconds}");
                                            (App.Current as App).KeepLogFile($"BookingConfirmed from text:  [{text}] and the intent here is {intent}");


                                            //BookingConfirmed?.Invoke(_pendingStartUtc.Value.ToLocalTime(), false);
                                            RaiseBookingConfirmed(_pendingStartUtc.Value.ToLocalTime(), false);



                                            (App.Current as App).KeepLogFile($"After Invoke {_pendingStartUtc.Value.ToLocalTime()} {sw.ElapsedMilliseconds}");

                                            _pendingStartUtc = null;

                                            //_bookingAlreadyConfirmed = true;

                                            (App.Current as App).KeepLogFile($"After Invoke value initialized  {sw.ElapsedMilliseconds}");

                                        }
                                        catch (Exception ex)
                                        {
                                            (App.Current as App).KeepLogFile($"Exception at booking event with error {ex.Message} ans stack trace {ex.StackTrace}");


                                        }
                                    }
                                    break;
                                }

                            }

                            (App.Current as App).KeepLogFile($"[BEFORE BuildDateTime] with intent.Date {intent.Date}, intent.Time {intent.Time}, intent.Weekday {intent.Weekday}, intent.RelativePeriod {intent.RelativePeriod}, intent.Duration {intent.Duration} {sw.ElapsedMilliseconds}");
                            //var dateIntent = await _nlu.GetDateAsync(text);


                            if (_pendingStartUtc.HasValue)
                            {
                                // User only changed time
                                if (!string.IsNullOrWhiteSpace(intent.Time) &&
                                    string.IsNullOrWhiteSpace(intent.Date) &&
                                    string.IsNullOrWhiteSpace(intent.Weekday) &&
                                    string.IsNullOrWhiteSpace(intent.RelativePeriod))
                                {
                                    intent.Date = _pendingStartUtc.Value.ToLocalTime().ToString("yyyy-MM-dd");
                                }
                            }


                            var requestedDateTime = BuildDateTime(intent.Date, intent.Time, intent.Weekday, intent.RelativePeriod, intent.Duration);
                            (App.Current as App).KeepLogFile($"[AFTER BuildDateTime] {sw.ElapsedMilliseconds}");

                            if (
                                (intent.Intent == "request_booking" || intent.Intent == "availability" || intent.Intent == "order_request" || intent.Intent == "order_change" || intent.Intent == "reschedule")
                                &&
                                (!string.IsNullOrWhiteSpace(intent.Date) || !string.IsNullOrWhiteSpace(intent.Time) || !string.IsNullOrWhiteSpace(intent.Weekday))
                                )
                            {
                                await HandleBookingIntent(requestedDateTime);
                            }

                            //await HandleBookingIntent(requestedDateTime);

                            (App.Current as App).KeepLogFile($"[HandleBookingIntent] {sw.ElapsedMilliseconds}");
                            break;
                        }
                    case "product":
                        {
                            //var productIntent = await _nlu.GetProductAsync(text);
                            break;
                        }

                    case "order":
                        // future
                        break;
                }

                //ProductIntent productIntent = null;
                //OrderIntent orderIntent = null;


                (App.Current as App).KeepLogFile("[NLU RESPONSE] " + Newtonsoft.Json.JsonConvert.SerializeObject(intent));



                // res.speaker = speaker;

                // // callback to UI (SoftPhone)
                // OnNLUUpdate?.Invoke(res);

                // AppendTranscript(res, text);
                // UpdateQualityMetrics(res);

                // ApplyNluSignals(res);
                // // ✅ HARD OVERRIDE: if NLU detected time → force Business
                // bool hasTime = dateIntent != null &&
                //(
                //    !string.IsNullOrWhiteSpace(dateIntent.Weekday) ||
                //    !string.IsNullOrWhiteSpace(dateIntent.Date) ||
                //    !string.IsNullOrWhiteSpace(dateIntent.Time) ||
                //    !string.IsNullOrWhiteSpace(dateIntent.Daypart) ||
                //    !string.IsNullOrWhiteSpace(dateIntent.RelativeDate)
                //);
                // if (hasTime)
                // {
                //     _convState = ConversationState.Business;
                //     _stateScore = Math.Max(_stateScore, 2.0);


                //     (App.Current as App).KeepLogFile("[ORCH] FORCED Business (time detected)");
                // }


                // (App.Current as App).KeepLogFile($"[ORCH] Skipping heavy logic - state = {_convState}");

                // // and business logic
                //await ProcessNluResult(res, dateIntent, text);
            }
            catch (Exception ex)
            {
                (App.Current as App).KeepLogFile("NLU worker error: " + ex.Message);
            }
            finally
            {
                _nluBusy = false;
            }
        }

        private static DateTime BuildDateTime(string date, string time, string weekday, string relativePeriod, string duration)
        {
            DateTime day = DateTime.Today;

            if (!string.IsNullOrWhiteSpace(weekday))
            {
                day = ResolveWeekday(weekday);
                if (!string.IsNullOrWhiteSpace(date))
                {
                    var parsedDate = DateTime.Parse(date);
                    if (parsedDate.DayOfWeek != day.DayOfWeek)
                    {
                        (App.Current as App).KeepLogFile($"[WARNING] Date '{date}' conflicts with Weekday '{weekday}'. Using weekday.");
                    }
                }
            }
            else
            if (!string.IsNullOrWhiteSpace(date))
            {
                day = DateTime.Parse(date);
            }
            else
            if (!string.IsNullOrWhiteSpace(duration))
            {
                var match = Regex.Match(duration, @"^P(\d+)([DWMY])$");
                int value = 1;


                if (match.Success)
                {
                    value = int.Parse(match.Groups[1].Value);


                    switch (match.Groups[2].Value)
                    {
                        case "D":
                            day = DateTime.Today.AddDays(value);
                            break;
                        case "W":
                            day = DateTime.Today.AddDays(value * 7);
                            break;
                        case "M":
                            day = DateTime.Today.AddMonths(value);
                            break;
                        case "Y":
                            day = DateTime.Today.AddYears(value);
                            break;
                        default:
                            day = DateTime.Today;
                            break;

                    }
                }


            }
            else
            if (!string.IsNullOrWhiteSpace(relativePeriod))
            {
                if (relativePeriod == "next_week")
                    day = new DateTime(DateTime.Today.Year, DateTime.Today.Month, DateTime.Today.Day).AddDays(7);
                else
                if (relativePeriod == "next_month")
                    day = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(1);

                else
                if (relativePeriod == "next_year")
                    day = new DateTime(DateTime.Today.Year, 1, 1).AddYears(1);
                else
                    day = DateTime.Today;
            }
            else
            if (!string.IsNullOrWhiteSpace(weekday))
            {
                day = ResolveWeekday(weekday);
            }
            else
            {
                day = DateTime.Today;
            }

            if (!string.IsNullOrWhiteSpace(time))
            {
                TimeSpan ts;
                if (TimeSpan.TryParse(time, out ts))
                    return day.Date + ts;
            }

            return day;
        }

        private async Task HandleBookingIntent(DateTime dateTime)
        {
            var sw = Stopwatch.StartNew();


            //dateTime = NormalizeAmbiguousHour(dateTime);
            var slots = await TaskManager.Current.GetTimeSlots(dateTime.Date);
            (App.Current as App).KeepLogFile($"[TIME for slots starts] {sw.ElapsedMilliseconds}");
            bool exists = slots.Any(s => s.DateTime.Hour == dateTime.Hour && s.DateTime.Minute == dateTime.Minute);
            (App.Current as App).KeepLogFile($"[TIME for slots ended] {sw.ElapsedMilliseconds}");

            if (!exists && dateTime.Hour >= 1 && dateTime.Hour <= 6)
            {
                var candidate = dateTime.AddHours(12);

                bool candidateExists = slots.Any(s =>
                    s.DateTime.Hour == candidate.Hour &&
                    s.DateTime.Minute == candidate.Minute);

                if (candidateExists)
                {
                    (App.Current as App).KeepLogFile($"[TIME FIX] {dateTime:HH:mm} -> {candidate:HH:mm}");

                    dateTime = candidate;
                }
            }

            (App.Current as App).KeepLogFile($"[BOOKING] FIRE ShowFirstAvailableSlot {sw.ElapsedMilliseconds}");
            //var slot = await TaskManager.GetFirstAvailableSlot(anchorDate.Value);
            var slot = await TaskManager.GetFirstAvailableSlot(dateTime);

            (App.Current as App).KeepLogFile($"[BOOKING] SLOT={slot} {sw.ElapsedMilliseconds}");
            if (!slot.SlotTime.HasValue)
                return;
            
            (App.Current as App).KeepLogFile($"[TIME MarkSlotAsProposed starts ] _ctx={_ctx.GetHashCode()} {sw.ElapsedMilliseconds}");
            MarkSlotAsProposed(slot.SlotTime.Value);
            (App.Current as App).KeepLogFile($"[TIME MarkSlotAsProposed end] {sw.ElapsedMilliseconds}");

            _ctx.SetProposal(slot.SlotTime.Value);
            (App.Current as App).KeepLogFile($"[UPDATE UI] proposed={_ctx.ProposedDate} {_ctx.ProposedTime} {sw.ElapsedMilliseconds}");

            ProposedStart?.Invoke(slot.SlotTime.Value);
            (App.Current as App).KeepLogFile($"[BOOKING] FIRE ShowFirstAvailableSlot {sw.ElapsedMilliseconds}");
            ShowFirstAvailableSlot?.Invoke(slot.SlotTime.Value, slot.BookedCount);

        }

        public string BuildConversationReport()
        {
            List<TranscriptItem> snap;
            lock (_txLock)
                snap = _transcript.ToList();

            var sb = new StringBuilder();
            sb.AppendLine("=== Conversation Report ===");
            sb.AppendLine($"Total utterances: {snap.Count}");
            sb.AppendLine($"Useful time:   {TimeSpan.FromSeconds(_usefulSeconds):mm\\:ss}");
            sb.AppendLine($"Small-talk time (generic/offtopic): {TimeSpan.FromSeconds(_rubbishSeconds):mm\\:ss}");
            sb.AppendLine();

            sb.AppendLine("Timeline:");
            foreach (var t in snap)
            {
                sb.AppendLine(
                    $"[{t.ts:HH:mm:ss}] [{t.speaker}] ({t.state}, {t.topic_relevance}/{t.intent_stage}) {t.text}"
                );
            }

            return sb.ToString();
        }

        // In BookingOrchestrator.cs
        public event Action<BookingNLUResult> OnNLUUpdate;

        // Uses GreekText.Normalize/Tokenize from your existing codebase
        private string InferInspectionFromText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var qTokens = GreekText.Tokenize(CallerIDClient.GreekText.Normalize(text)).ToArray();
            if (qTokens.Length == 0) return null;

            // Build DF once per run (you can cache this in fields if you prefer)
            var ins = _domain?.Inspections ?? new List<CallerIDClient.InspectionDef>(); // from inspections.xml
            var items = ins.Select(i =>
            {
                var t = GreekText.Normalize(i.Description ?? "");
                var aa = (i.Aliases ?? new List<string>()).Select(CallerIDClient.GreekText.Normalize);
                var tt = GreekText.Tokenize(t).Concat(aa.SelectMany(CallerIDClient.GreekText.Tokenize))
                         .Distinct().ToArray();
                return new { Def = i, Tokens = tt };
            }).ToList();

            var df = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var it in items)
                foreach (var tok in it.Tokens)
                    df[tok] = df.TryGetValue(tok, out var n) ? n + 1 : 1;

            int N = Math.Max(1, items.Count);
            const double STOP = 0.7; // tokens in >=70% of items become near-zero weight

            double Idf(string tok)
            {
                if (!df.TryGetValue(tok, out var n)) return 0.0;
                var ratio = (double)n / N;
                if (ratio >= STOP) return 0.0;
                return Math.Log(1 + ((N - n + 0.5) / (n + 0.5)));
            }

            // Score each inspection
            string bestTitle = null; double best = 0.0, second = 0.0;
            foreach (var it in items)
            {
                double s = 0.0;
                foreach (var qt in qTokens)
                    if (it.Tokens.Contains(qt))
                        s += Idf(qt); // TF=1 is enough for small catalog
                if (s > best) { second = best; best = s; bestTitle = it.Def.Description; }
                else if (s > second) { second = s; }
            }

            // Require a clear margin
            return (best > 0 && best > second + 0.5) ? bestTitle : null;
        }

        private DateTime _lastSegmentTime = DateTime.UtcNow;
        private double _usefulSeconds = 0;
        private double _rubbishSeconds = 0;
        private readonly ConcurrentQueue<(string speaker, string text)> _nluWorkQueue = new ConcurrentQueue<(string speaker, string text)>();

        private System.Timers.Timer _nluWorkerTimer;
        private bool _nluBusy = false;



        // ===== Transcript and Metrics =====
        private readonly List<TranscriptItem> _transcript = new List<TranscriptItem>();
        private readonly object _txLock = new object();

        public sealed class TranscriptItem
        {
            public DateTime ts { get; set; }
            public string speaker { get; set; }      // "agent" | "customer"
            public string text { get; set; }
            public string topic_relevance { get; set; } // "useful" | "generic" | "offtopic" | null
            public string intent_stage { get; set; }    // "none" | "emerging" | "active" | ...
            public ConversationState state { get; set; } // SmallTalk/Transition/Business at time of recording
        }


        private string _lastAgentUtterance;
        private string _lastCustomerUtterance;


        public async Task FeedSentenceAsync(string speaker, string sentence, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(sentence)) return;

            if (!string.Equals(speaker, "customer", StringComparison.OrdinalIgnoreCase))
            {
                _lastAgentUtterance = sentence;
                (App.Current as App).KeepLogFile($"[ORCH BLOCK] Ignoring non-customer input: {speaker}");
                return;
            }

            string combined = $"agent: {_lastAgentUtterance} customer: {sentence}";

            sentence = combined;


            (App.Current as App).KeepLogFile($"[ORCH IN] speaker={speaker}, text='{sentence}'");

            // A) CUSTOMER-ONLY NLU (prevents flooding & misclassification)
            //if (!string.Equals(speaker, "customer", StringComparison.OrdinalIgnoreCase))
            //    return;



            // 1) Update sliding window
            var now = DateTime.UtcNow;
            _chunks.Enqueue((now, sentence));
            while (_chunks.Count > 0 && (now - _chunks.Peek().ts) > _windowSpan) _chunks.Dequeue();

            // This is the code before collecting data 
            var windowText = sentence.Trim();

            //var windowText = string.Join(" ", _chunks.Select(x => x.text));

            if (windowText.Length == 0) return;

            // 2) Keyword pre-filter to avoid extra LLM calls
            var l = windowText.ToLowerInvariant();


            // 3) Throttle (e.g., at most ~1 call per 700ms)
            //if ((DateTime.UtcNow - _lastCall) < TimeSpan.FromMilliseconds(250)) 

            (App.Current as App).KeepLogFile($"[ORCH DEBUG] before throttle: '{windowText}' delta={(DateTime.UtcNow - _lastCall).TotalMilliseconds}");


            //if ((DateTime.UtcNow - _lastCall) < TimeSpan.FromMilliseconds(250) && windowText.Length < 6)
            //    return;
            var deltaMs = (DateTime.UtcNow - _lastCall).TotalMilliseconds;

            if (deltaMs < 250)
            {
                (App.Current as App).KeepLogFile($"[ORCH THROTTLED] '{windowText}' Δ={deltaMs}ms");

                // ✅ Allow important sentences through
                if (windowText.Length < 6)
                    return;
            }




            if (ct.IsCancellationRequested)
            {
                (App.Current as App).KeepLogFile("[Orchestrator] CT is already canceled before NLU call.");
                (App.Current as App).KeepLogFile($"[NLU] enq {DateTime.Now:HH:mm:ss.fff} text='{windowText}'");
                return;
            }



            // 3) Build tiny context so bare “ναι/όχι/ok” become confirmation/decline
            var context = BuildContextHeader();                 // uses _pendingStartUtc inside orchestrator
            // previous cod
            //var userTextForNlu = context + "UTTERANCE:" + sentence;

            var userTextForNlu = context + "UTTERANCE:" + windowText;

            // 4) Call NLU

            (App.Current as App).KeepLogFile($"[ORCH] Calling NLU with text windowText : {windowText}");
            (App.Current as App).KeepLogFile($"[ORCH] Calling NLU with text userTextForNlu: {userTextForNlu}");

            while (_nluWorkQueue.Count > 1)
                _nluWorkQueue.TryDequeue(out _);

            if (speaker == "customer")
            {
                _nluWorkQueue.Enqueue((speaker, userTextForNlu));
            }
            _lastCall = DateTime.UtcNow;


            //if (!_nluBusy)
            _ = ProcessNluQueueAsync();

            return;

        }

        private string BuildContextHeader()
        {
            // Μικρό context που βοηθά το LLM να καταλάβει σκέτα "ναι/όχι"
            if (_pendingStartUtc.HasValue)
            {
                var iso = _pendingStartUtc.Value.ToString("yyyy-MM-ddTHH:mm:ssK");
                return $"CONTEXT:{{\"pending_offer\":true,\"last_offer_iso\":\"{iso}\"}}\n";
            }
            return "CONTEXT:{\"pending_offer\":false}\n";
        }


        private static bool TryParseIso(string iso, out DateTime dt)
          => DateTime.TryParse(iso, out dt);

        private void MergeEntities(Entities newE)
        {
            if (!string.IsNullOrWhiteSpace(newE.vehicle_plate))
                CollectedEntities.vehicle_plate = NormalizePlate(newE.vehicle_plate);
            if (!string.IsNullOrWhiteSpace(newE.vehicle_type))
                CollectedEntities.vehicle_type = newE.vehicle_type;
            if (!string.IsNullOrWhiteSpace(newE.vehicle_make))
                CollectedEntities.vehicle_make = newE.vehicle_make;
            if (!string.IsNullOrWhiteSpace(newE.customer_name))
                CollectedEntities.customer_name = newE.customer_name;
            if (!string.IsNullOrWhiteSpace(newE.inspection_type))
                CollectedEntities.inspection_type = newE.inspection_type;
        }

        private static string NormalizePlate(string raw)
        {
            var up = new string(raw.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
            return up.Length <= 9 ? up : up.Substring(0, 9);
        }


        // --- Minimal, data-driven index over KteoDomain.Inspections (no hard-coded words) ---
        private readonly List<(string id, string title, string[] tokens)> _ins = new List<(string id, string title, string[] tokens)>();
        private readonly Dictionary<string, int> _df = new Dictionary<string, int>(StringComparer.Ordinal);
        private int _N = 0;
        private const double _stopThreshold = 0.7; // tokens present in >=70% of items get ~0 weight


        private void BuildIndexFromDomain()
        {
            _ins.Clear(); _df.Clear(); _N = 0;
            foreach (var insp in _domain?.Inspections ?? new List<CallerIDClient.InspectionDef>())
            {
                var title = GreekText.Normalize(insp.Description ?? "");
                var aliases = (insp.Aliases ?? new List<string>()).Select(GreekText.Normalize);
                var tokens = GreekText.Tokenize(title).Concat(aliases.SelectMany(GreekText.Tokenize)).Where(t => t.Length >= 2).Distinct().ToArray();

                _ins.Add((insp.Id.ToString(), insp.Description ?? "", tokens));
                foreach (var t in tokens) _df[t] = _df.TryGetValue(t, out var n) ? n + 1 : 1;
            }
            _N = _ins.Count;
        }
        private double Idf(string token)
        {
            if (!_df.TryGetValue(token, out var df)) return 0.0;
            var ratio = (double)df / Math.Max(1, _N);
            if (ratio >= _stopThreshold) return 0.0; // ubiquitous → near-zero weight (e.g., "ελεγχος" naturally)
            return Math.Log(1 + ((_N - df + 0.5) / (df + 0.5)));
        }
        private string MapProductQueryToInspection(string productQuery)
        {
            if (string.IsNullOrWhiteSpace(productQuery) || _N == 0) return null;
            var qTokens = GreekText.Tokenize(GreekText.Normalize(productQuery)).Where(t => t.Length >= 2).ToArray();
            if (qTokens.Length == 0) return null;

            string bestId = null; double best = 0.0, second = 0.0;
            foreach (var item in _ins)
            {
                double score = 0;
                foreach (var qt in qTokens) if (item.tokens.Contains(qt)) score += Idf(qt);
                if (score > best) { second = best; best = score; bestId = item.id; }
                else if (score > second) { second = score; }
            }
            // if not a clear winner, return null → you can show disambiguation UI later if you want
            return (best > 0 && best > second + 0.5) ? bestId : null;
        }


    }






}
