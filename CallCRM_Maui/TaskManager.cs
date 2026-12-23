using CallerIDEntities;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Drives.Item.Items.Item.Workbook.Functions.MaxA;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows.Input;
using System.Threading.Tasks;


using Location = Microsoft.Graph.Models.Location;

using System.Data;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using CallCRM_Maui.Controllers;


namespace CallCRM_Maui
{
    public class TaskManager
    {
        public static TaskManager Instance { get; } = new TaskManager();

        public static TaskManager Current => Instance;
        //public static TaskManager Instance { get; } = new TaskManager();

        //static TaskManager _Current;
        //public static TaskManager Current
        //{
        //    get
        //    {
        //        if (_Current == null)
        //            _Current = new TaskManager();
        //        return _Current;

        //    }
        //}

        //public async Task<TimeSlot> GetNextAvailableSlot(DateTime dateTime, TimeSpan timeSpan)
        //{


        //    var currentDate = dateTime;

        //    while ((currentDate + timeSpan) < currentDate)
        //    {
        //        var timeSlots = await GetTimeSlots(dateTime);


        //        foreach (var slot in timeSlots)
        //        {
        //            if (slot.Tasks.Count < slot.MaxConcurrentTask)
        //            {
        //                return slot;
        //            }
        //        }
        //        currentDate = currentDate.AddDays(1);
        //    }
        //    return null;
        //}

        public string CalendarID { get; private set; }
        public int Hour { get; private set; }
        public int WorkingHours { get; private set; }


        public async Task ChangeEventStatusAsync(string eventId, FreeBusyStatus status)
        {
            string calendarId = SipClientSettings.Current.CalendarID;

            var ev = await App.GraphClient
                .Me
                .Calendars[calendarId]
                .Events[eventId]
                .GetAsync();

            if (ev == null)
                return;

            ev.ShowAs = status;

            //if (!string.IsNullOrWhiteSpace(subject))
            //    ev.Subject = subject;

            await App.GraphClient
                .Me
                .Calendars[calendarId]
                .Events[eventId]
                .PatchAsync(ev);
        }


        public async Task Move(CalendarEvent calendarEvent, TimeSlot timeSlot, string identity, CallerIDEntities.CallingPerson contact)
        {

            int timeScale = 0;
            int.TryParse(SipClientSettings.Current.TimeSlot, out timeScale); // minutes

            Event oldEvent = calendarEvent._event;
            if (oldEvent != null)
            {

                // To update an existing event, you need the event's ID and use the PatchAsync method.
                // Example:
                if (oldEvent != null)
                {
                    oldEvent.Start = new DateTimeTimeZone
                    {
                        DateTime = timeSlot.DateTime.ToString("yyyy-MM-ddTHH:mm:ss"),
                        TimeZone = TimeZoneInfo.Local.Id
                    };
                    oldEvent.End = new DateTimeTimeZone
                    {
                        DateTime = timeSlot.DateTime.AddMinutes(timeScale).ToString("yyyy-MM-ddTHH:mm:ss"),
                        TimeZone = TimeZoneInfo.Local.Id
                    };
                    oldEvent.Subject = contact.Name;
                    if (!string.IsNullOrEmpty(SipClientSettings.Current.BusinessAddress))
                        oldEvent.Locations.Add(new Location() { LocationType = LocationType.BusinessAddress, Address = new PhysicalAddress { Street = SipClientSettings.Current.BusinessAddress } });

                    oldEvent.OnlineMeetingProvider = null;

                    if (contact != null)
                    {
                        if (!string.IsNullOrEmpty(contact.Company))
                            oldEvent.Attendees.Add(new Attendee() { EmailAddress = new EmailAddress { Address = contact.Company } });
                    }
                    oldEvent = await App.GraphClient.Me.Calendars[CalendarID].Events[oldEvent.Id].PatchAsync(oldEvent);
                    calendarEvent._event = oldEvent;
                }
                calendarEvent.Start = timeSlot.DateTime.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
                calendarEvent.UpdateUI();

            }

            //{
            //    // Get the events from the specified calendar
            //    var events = await App.GraphClient.Me.Calendars[CalendarID].Events.GetAsync();
            //    var ev = events.Value.ToList();
            //}

        }

        public DateTime MilestoneDate
        {
            get
            {
                return DateTime.Today;
            }
        }

        public async Task CreateCalendarEventAsync(TimeSlot timeSlot, string identity, CallerIDEntities.CallingPerson contact, List<string> taskParagraphs, string eventID)
        {

            int timeScale = 0;
            int.TryParse(SipClientSettings.Current.TimeSlot, out timeScale); // minutes
                                                                             // Get the specific calendar (replace with your logic to select the calendar)
                                                                             //var calendarId = SipClientSettings.Current.Calendar.Id; // Ensure this is the correct property for the calendar's ID

            Event oldEvent = null;
            if (oldEvent == null)
            {
                var events = await App.GraphClient.Me.Calendars[CalendarID].Events.GetAsync(requestConfiguration =>
                {
                    requestConfiguration.QueryParameters.Filter = $"start/dateTime ge '{MilestoneDate.ToString("yyyy-MM-ddTHH:mm:ss")}' and subject eq '{contact.Name /*CallerTask.ContactName*/}'";
                });
                oldEvent = events.Value?.ToArray().FirstOrDefault();
            }

            if (oldEvent != null)
            {

                // To update an existing event, you need the event's ID and use the PatchAsync method.
                // Example:
                if (oldEvent != null)
                {
                    oldEvent.Start = new DateTimeTimeZone
                    {
                        DateTime = timeSlot.DateTime.ToString("yyyy-MM-ddTHH:mm:ss"),
                        TimeZone = TimeZoneInfo.Local.Id
                    };
                    oldEvent.End = new DateTimeTimeZone
                    {
                        DateTime = timeSlot.DateTime.AddMinutes(timeScale).ToString("yyyy-MM-ddTHH:mm:ss"),
                        TimeZone = TimeZoneInfo.Local.Id
                    };
                    oldEvent.Subject = contact.Name;
                    if (!string.IsNullOrEmpty(SipClientSettings.Current.BusinessAddress))
                        oldEvent.Locations.Add(new Location() { LocationType = LocationType.BusinessAddress, Address = new PhysicalAddress { Street = SipClientSettings.Current.BusinessAddress } });

                    oldEvent.OnlineMeetingProvider = null;

                    if (contact != null)
                    {
                        if (!string.IsNullOrEmpty(contact.Company))
                            oldEvent.Attendees.Add(new Attendee() { EmailAddress = new EmailAddress { Address = contact.Company } });
                    }
                    oldEvent = await App.GraphClient.Me.Calendars[CalendarID].Events[oldEvent.Id].PatchAsync(oldEvent);

                }

            }
            else
            {

                //string Content=""




                taskParagraphs = taskParagraphs.Where(x => !string.IsNullOrEmpty(x)).Select(x => $"<p>{x}</p>").ToList();
                //taskParagraphs.Insert(0, $"<p id=\"TaskID\">{identity}</p>");
                taskParagraphs.Insert(0, $"<p id=\"TaskID{eventID}\">{identity}</p>");




                var extension = new OpenTypeExtension
                {
                    ExtensionName = "callerID.eventMetadata",
                    AdditionalData = new Dictionary<string, object>
                    {
                        { "Identity", identity }
                    }
                };


                //bool created = App.CallerIDPlugin.CreateEvent(this, DateTime.UtcNow, CallerTask.Identity, CallerTask.ContactName, );



                var newevent = new Microsoft.Graph.Models.Event
                {
                    Body = new ItemBody
                    {
                        ContentType = BodyType.Html,
                        Content = taskParagraphs.Aggregate((current, next) => current + next)
                    },
                    Subject = contact.Name,//  CallerTask.ContactName,
                    Start = new DateTimeTimeZone
                    {
                        DateTime = timeSlot.DateTime.ToString("yyyy-MM-ddTHH:mm:ss"),
                        TimeZone = TimeZoneInfo.Local.Id
                    },
                    End = new DateTimeTimeZone
                    {
                        DateTime = timeSlot.DateTime.AddMinutes(timeScale).ToString("yyyy-MM-ddTHH:mm:ss"),
                        TimeZone = TimeZoneInfo.Local.Id
                    },
                    Locations = new List<Location>(),
                    Attendees = new List<Attendee>(),
                    OnlineMeetingProvider = null,
                    Extensions = new List<Extension> { extension }

                };//

                var ss = newevent.Body.Content;
                if (!string.IsNullOrEmpty(contact.Company))
                    newevent.Attendees.Add(new Attendee() { EmailAddress = new EmailAddress { Address = contact.Company } });
                if (!string.IsNullOrEmpty(SipClientSettings.Current.BusinessAddress))
                    newevent.Locations.Add(new Location() { LocationType = LocationType.BusinessAddress, Address = new PhysicalAddress { Street = SipClientSettings.Current.BusinessAddress } });

                var permissions = await App.GraphClient.Me.Calendars[CalendarID].CalendarPermissions.GetAsync();
                foreach (var perm in permissions.Value)
                {
                    App.KeepLogFile($"Role: {perm.Role}, User: {perm.EmailAddress?.Address}");
                }



                // Create the event in the specific calendar
                try
                {
                    var sdsa = newevent.Extensions;
                    var nEvent = await App.GraphClient.Me.Calendars[CalendarID].Events.PostAsync(newevent);



                    var sds = nEvent.Extensions;
                    string cont = nEvent.Body.Content;


                    // await App.GraphClient.Me.Calendars[CalendarID].Events[nEvent.Id].DeleteAsync();

                }
                catch (Microsoft.Graph.Models.ODataErrors.ODataError error)
                {
                    //MessageBox.Show($"Error adding event to calendar = {error.Message}");
                    await App.Current.MainPage.DisplayAlert("Error", $"Error adding event to calendar = {error.Message}", "OK");

                }
            }

            //{
            //    // Get the events from the specified calendar
            //    var events = await App.GraphClient.Me.Calendars[CalendarID].Events.GetAsync();
            //    var ev = events.Value.ToList();
            //}

        }

        public async Task DeleteTentativeHoldAsync(string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId))
                return;

            string calendarId = SipClientSettings.Current.CalendarID;

            try
            {
                await App.GraphClient
                    .Me
                    .Calendars[calendarId]
                    .Events[eventId]
                    .DeleteAsync();

                App.KeepLogFile($"[HOLD] Deleted hold event {eventId}");
            }
            catch (Exception ex)
            {
                App.KeepLogFile($"[HOLD] Delete failed: {ex}");
            }
        }

        string calendarId = SipClientSettings.Current.CalendarID;

        public async Task<string> CreateTentativeHoldAsync(DateTime slot, string identity, CallingPerson contact, CallerTask callerTask, string eventID)
        {
            int timeScale = 0;
            int.TryParse(SipClientSettings.Current.TimeSlot, out timeScale);



            List<string> propertiesValues = new List<string>();

            propertiesValues.Add(contact?.Name);
            propertiesValues.Add(contact?.MobilePhone);
            propertiesValues.Add(contact?.Phone);
            propertiesValues.Add(contact?.ExtraPhone);

            if (callerTask != null)
            {
                propertiesValues.Add(callerTask.Description);
                propertiesValues.Add(callerTask.TaskDateText);
                propertiesValues.Add(callerTask.Type);

                foreach (var property in callerTask.PropertiesEx)
                {
                    if (property.Value != null)
                        propertiesValues.Add(property.Value.ToString());
                }
            }

            propertiesValues = propertiesValues
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => $"<p>{x}</p>")
                .ToList();

            propertiesValues.Insert(0, $"<p id=\"TaskID\" event_id=\"{eventID}\">{identity}</p>");

            var extension = new OpenTypeExtension
            {
                ExtensionName = "callerID.eventMetadata",
                AdditionalData = new Dictionary<string, object>
                {
                    { "Identity", identity }
                }
            };

            var newEvent = new Microsoft.Graph.Models.Event
            {
                Body = new ItemBody
                {
                    ContentType = BodyType.Html,
                    Content = string.Join("", propertiesValues)
                },

                Subject = $"{contact?.Name}",

                ShowAs = FreeBusyStatus.Tentative,



                Start = new DateTimeTimeZone
                {
                    DateTime = slot.ToString("yyyy-MM-ddTHH:mm:ss"),
                    TimeZone = TimeZoneInfo.Local.Id
                },

                End = new DateTimeTimeZone
                {
                    DateTime = slot
                        .AddMinutes(timeScale)
                        .ToString("yyyy-MM-ddTHH:mm:ss"),
                    TimeZone = TimeZoneInfo.Local.Id
                },

                Locations = new List<Location>(),
                Attendees = new List<Attendee>(),
                Extensions = new List<Extension> { extension },
                OnlineMeetingProvider = null
            };

            if (!string.IsNullOrWhiteSpace(contact?.Company))
            {
                newEvent.Attendees.Add(
                    new Attendee
                    {
                        EmailAddress =
                            new EmailAddress
                            {
                                Address = contact.Company
                            }
                    });
            }

            if (!string.IsNullOrWhiteSpace(SipClientSettings.Current.BusinessAddress))
            {
                newEvent.Locations.Add(
                    new Location
                    {
                        LocationType = LocationType.BusinessAddress,
                        Address = new PhysicalAddress
                        {
                            Street =
                                SipClientSettings.Current.BusinessAddress
                        }
                    });
            }

            var created = await App.GraphClient.Me.Calendars[calendarId].Events.PostAsync(newEvent);

            return created.Id;
        }


        public async Task CreateCalendarBookingAsync(DateTime appointmentDate, string identity, CallingPerson contact, CallerTask callerTask, string eventID)
        {
            int timeScale = 0;
            int.TryParse(SipClientSettings.Current.TimeSlot, out timeScale);

            //string calendarId = SipClientSettings.Current.CalendarID;

            List<string> propertiesValues = new List<string>();

            propertiesValues.Add(contact?.Name);
            propertiesValues.Add(contact?.MobilePhone);
            propertiesValues.Add(contact?.Phone);
            propertiesValues.Add(contact?.ExtraPhone);

            if (callerTask != null)
            {
                propertiesValues.Add(callerTask.Description);
                propertiesValues.Add(callerTask.TaskDateText);
                propertiesValues.Add(callerTask.Type);

                foreach (var property in callerTask.PropertiesEx)
                {
                    if (property.Value != null)
                        propertiesValues.Add(property.Value.ToString());
                }
            }

            propertiesValues = propertiesValues
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => $"<p>{x}</p>")
                .ToList();

            propertiesValues.Insert(0, $"<p id=\"TaskID\" event_id=\"{eventID}\">{identity}</p>");

            var extension = new OpenTypeExtension
            {
                ExtensionName = "callerID.eventMetadata",
                AdditionalData = new Dictionary<string, object>
                {
                    { "Identity", identity }
                }
            };

            var newEvent = new Microsoft.Graph.Models.Event
            {
                Body = new ItemBody
                {
                    ContentType = BodyType.Html,
                    Content = string.Join("", propertiesValues)
                },

                Subject = contact?.Name,

                Start = new DateTimeTimeZone
                {
                    DateTime = appointmentDate.ToString("yyyy-MM-ddTHH:mm:ss"),
                    TimeZone = TimeZoneInfo.Local.Id
                },

                End = new DateTimeTimeZone
                {
                    DateTime = appointmentDate
                        .AddMinutes(timeScale)
                        .ToString("yyyy-MM-ddTHH:mm:ss"),
                    TimeZone = TimeZoneInfo.Local.Id
                },

                Locations = new List<Location>(),
                Attendees = new List<Attendee>(),
                Extensions = new List<Extension> { extension },
                OnlineMeetingProvider = null
            };

            if (!string.IsNullOrWhiteSpace(contact?.Company))
            {
                newEvent.Attendees.Add(
                    new Attendee
                    {
                        EmailAddress =
                            new EmailAddress
                            {
                                Address = contact.Company
                            }
                    });
            }

            if (!string.IsNullOrWhiteSpace(SipClientSettings.Current.BusinessAddress))
            {
                newEvent.Locations.Add(
                    new Location
                    {
                        LocationType = LocationType.BusinessAddress,
                        Address = new PhysicalAddress
                        {
                            Street =
                                SipClientSettings.Current.BusinessAddress
                        }
                    });
            }

            await App.GraphClient.Me.Calendars[calendarId].Events.PostAsync(newEvent);
        }




        // Add near your other usings if missing:
        // using System.Globalization;
        // using Microsoft.Graph.Models;

        #region Holiday/Closed-day helper
        private static async Task<bool> IsHolidayOrClosedAsync(DateTime date)
        {
            // Business calendar id
            var calId = SipClientSettings.Current.CalendarID;
            if (string.IsNullOrWhiteSpace(calId))
                return false; // no id → do not block day

            // Build the 24h window for that date in local time
            var start = date.Date;
            var end = date.Date.AddDays(1);

            try
            {
                // Query this day's calendar view
                var view = await App.GraphClient.Me.Calendars[calId].CalendarView
                    .GetAsync(cfg =>
                    {
                        cfg.QueryParameters.StartDateTime = start.ToString("o");
                        cfg.QueryParameters.EndDateTime = end.ToString("o");
                    });

                var events = view?.Value ?? new List<Event>();

                // Consider day "closed" if there is at least one ALL-DAY event
                // that is not 'free' (e.g., OOF, Busy, WorkingElsewhere)
                foreach (var ev in events)
                {
                    // IsAllDay true → all-day event (holiday/closure)
                    if (ev.IsAllDay == true)
                    {
                        // Default ShowAs is Busy if null in many orgs; treat null as Busy/closed
                        var showAs = ev.ShowAs ?? FreeBusyStatus.Busy;
                        if (showAs != FreeBusyStatus.Free)
                            return true;
                    }
                }
            }
            catch (Exception ex)
            {

                App.KeepLogFile("[GetFirstAvailable] IsHolidayOrClosedAsync error: " + ex.Message);
                // In case of error, do not block the day
            }

            return false;
        }
        #endregion


        public async Task<string> GetUserDefaultCalendarIdAsync()
        {
            try
            {
                // This uses Microsoft Graph; replace App.GraphClient with your actual Graph client reference.
                var calendar = await App.GraphClient.Me.Calendar.GetAsync();
                // The default calendar always has an Id.
                return calendar?.Id;
            }
            catch
            {
                // Absolute fallback if Graph is unavailable
                return "Calendar";
            }
        }


        #region FirstAvailable
        /// <summary>
        /// Find the first available slot using:
        /// - Active working days from MailboxSettings (App.WorkingHours)
        /// - Business calendar events (SipClientSettings.Current.CalendarID)
        /// - TaskManager.GetTimeSlots(date) for capacity (MaxConcurrentTask vs Tasks)
        /// - 20 min lead for the first day
        /// </summary>
        public static async Task<(DateTime? SlotTime, int BookedCount)> GetFirstAvailableSlot(DateTime from)
        {
            App.KeepLogFile($"[GetFirstAvailableSlot] Start search from {from:yyyy-MM-dd HH:mm}");
            //-----------------------------------------------------------------------
            // 1) Determine calendar to search
            //-----------------------------------------------------------------------
            string calendarId = SipClientSettings.Current?.CalendarID;

            // If invalid → fallback to signed-in user's default calendar
            if (string.IsNullOrWhiteSpace(calendarId))
                return (null, 0);
            //Do not get the default calendar
            //calendarId = await TaskManager.Current.GetUserDefaultCalendarIdAsync();


            //-----------------------------------------------------------------------
            // 2) Determine slot length from SipSettings
            //-----------------------------------------------------------------------
            int tsMinutes;
            if (!int.TryParse(SipClientSettings.Current?.TimeSlot, out tsMinutes) || tsMinutes <= 0)
                tsMinutes = 30;

            TimeSpan slotSpan = TimeSpan.FromMinutes(tsMinutes);


            //-----------------------------------------------------------------------
            // 3) Determine working days (MailboxSettings.WorkingHours)
            //-----------------------------------------------------------------------
            var activeDays = TaskManager.Current.GetActiveDays();


            App.KeepLogFile($"In GetavailableSlots for date {from:yyyy-MM-dd HH:mm}");


            //-----------------------------------------------------------------------
            // 4) Search day-by-day starting from “from”
            //-----------------------------------------------------------------------
            DateTime date = from.Date;
            DateTime earliestAllowed = from;   // first day: must be ≥ from.time
                                               // next days: earliestAllowed = next date @ 00:00

            while (true) // no daysLookAhead limit anymore
            {
                App.KeepLogFile($"[GetFirstAvailableSlot] Checking {date:yyyy-MM-dd} (earliestAllowed={earliestAllowed:HH:mm})");

                //-------------------------------------------------------------------
                // 4a) Skip non-working weekdays
                //-------------------------------------------------------------------
                if (!activeDays.Contains(date.DayOfWeek))
                {
                    date = date.AddDays(1);
                    earliestAllowed = date;
                    continue;
                }

                //-------------------------------------------------------------------
                // 4b) Skip closed/holiday days (full-day events, OOF, etc)
                //-------------------------------------------------------------------
                if (await IsHolidayOrClosedAsync(date))
                {


                    App.KeepLogFile($"[GetFirstAvailableSlot] {date:yyyy-MM-dd} is holiday/closed → skipping");

                    date = date.AddDays(1);
                    earliestAllowed = date;
                    continue;
                }

                //-------------------------------------------------------------------
                // 4c) Retrieve time slots for this day from this calendar
                //-------------------------------------------------------------------
                App.KeepLogFile($"[Before GetTimeSlots for ] {date} ");

                var slots = await TaskManager.Current.GetTimeSlots(date);

                App.KeepLogFile($"[After GetTimeSlots for ] {date} - {slots?.Count ?? 0} slots");

                if (slots != null)
                {
                    //-------------------------------------------------------------------
                    // 4d) Pick first slot >= earliestAllowed with available capacity
                    //-------------------------------------------------------------------
                    //var pick = slots.Where(s => s.DateTime >= earliestAllowed && ((s.Tasks == null && s.AvailableTask > 0) || (s.Tasks != null && s.Tasks.Count < s.MaxConcurrentTask))).OrderBy(s => s.DateTime).FirstOrDefault();

                    var pick = slots.FirstOrDefault(s => s.DateTime >= earliestAllowed && ((s.Tasks == null && s.AvailableTask > 0) || (s.Tasks != null && s.Tasks.Count < s.MaxConcurrentTask)));

                    if (pick != null)
                    {
                        int bookedCount = pick.Tasks?.Count ?? 0;
                        return (pick.DateTime, bookedCount);
                    }
                }

                //-------------------------------------------------------------------
                // 4e) No slot today → move to next day, earliestAllowed = midnight
                //-------------------------------------------------------------------
                date = date.AddDays(1);
                earliestAllowed = date;

                if ((date - from.Date).TotalDays > 90)
                    return (null, 0);

            }
        }
        #endregion





        public static DateTime NextWeekday(DayOfWeek wanted)
        {
            int diff = ((int)wanted - (int)DateTime.Today.DayOfWeek + 7) % 7;
            if (diff == 0) diff = 7;
            return DateTime.Today.AddDays(diff);
        }


        // Χτίζει το anchor σε Local time από σήματα (weekday/daypart/time/date-only/pending)
        public static DateTime BuildAnchorLocal(

            string daypartKey,         // "morning" | "noon" | "afternoon" | "evening" (από NLU ή από text)
            TimeSpan? clock,           // HH:mm αν υπάρχει ώρα στο text
            DateTime? dateOnlyLocal,   // yyyy-MM-dd (τοπική), αν ο χρήστης είπε "24"
            DateTime? pendingStartUtc  // pending προσφορά του orchestrator
        )
        {
            // 1) Επιλογή ημερομηνίας
            DateTime date;
            if (dateOnlyLocal.HasValue)
            {
                date = dateOnlyLocal.Value.Date;               // ρητή ημερομηνία
            }
            else if (pendingStartUtc.HasValue)
            {
                date = pendingStartUtc.Value.ToLocalTime().Date; // time-only αγκυρώνει στην pending day
            }
            else
            {
                date = DateTime.Today;                         // default: σήμερα
            }

            // 2) Επιλογή ώρας
            if (clock.HasValue)
                return date + clock.Value;                     // ακριβής ώρα

            if (!string.IsNullOrWhiteSpace(daypartKey))
                return date + MapDaypartToStart(daypartKey);   // start του daypart window

            // Καμία ώρα -> 00:00 (η GFA θα πηδήξει στο πρώτο free ≥ 00:00)
            return date;
        }


        // Map Greek daypart -> start-of-window time (ευθυγραμμισμένο με TaskManager windows)
        public static TimeSpan MapDaypartToStart(string daypartKey)
        {
            switch ((daypartKey ?? "").ToLowerInvariant())
            {
                case "morning": return TimeSpan.FromHours(8);  // TaskManager: 08:00–12:00
                case "noon": return TimeSpan.FromHours(12); // 12:00–14:00
                case "afternoon": return TimeSpan.FromHours(14); // 14:00–18:00
                case "evening": return TimeSpan.FromHours(18); // 18:00–21:00
                default: return TimeSpan.Zero;          // fallback @ 00:00
            }
        }



        public static async Task<DateTime?> ResolveCallbackDateAsync(string callbackRequired)
        {
            if (string.IsNullOrWhiteSpace(callbackRequired))
                return null;

            callbackRequired = callbackRequired.Trim().ToUpperInvariant();

            DateTime candidate;

            // Exact date
            if (DateTime.TryParse(callbackRequired, out var exactDate))
            {
                candidate = exactDate.Date;
            }
            // Weekday

            else if (callbackRequired == "TOMORROW")
            {
                candidate = DateTime.Today.AddDays(1);
            }
            else if (callbackRequired == "DAY AFTER TOMORROW")
            {
                candidate = DateTime.Today.AddDays(2);
            }
            else if (callbackRequired.EndsWith(" DAYS"))
            {
                string daysText = callbackRequired.Replace(" DAYS", "");

                if (!int.TryParse(daysText, out int days) || days <= 0)
                    return null;

                candidate = DateTime.Today.AddDays(days);
            }
            else if (int.TryParse(callbackRequired, out int day))
            {
                var today = DateTime.Today;

                if (day < 1 || day > 31)
                    return null;

                try
                {
                    candidate = new DateTime(today.Year, today.Month, day);

                    if (candidate < today)
                        candidate = candidate.AddMonths(1);
                }
                catch
                {
                    return null;
                }
            }


            // Day of month (1-31)
            else if (Enum.TryParse<DayOfWeek>(callbackRequired, true, out var dayOfWeek) && Enum.IsDefined(typeof(DayOfWeek), dayOfWeek))
            {
                candidate = NextWeekday(dayOfWeek).Date;
            }
            // Month
            else
            {
                var months = new Dictionary<string, int>
                {
                    ["JANUARY"] = 1,
                    ["FEBRUARY"] = 2,
                    ["MARCH"] = 3,
                    ["APRIL"] = 4,
                    ["MAY"] = 5,
                    ["JUNE"] = 6,
                    ["JULY"] = 7,
                    ["AUGUST"] = 8,
                    ["SEPTEMBER"] = 9,
                    ["OCTOBER"] = 10,
                    ["NOVEMBER"] = 11,
                    ["DECEMBER"] = 12
                };

                if (!months.TryGetValue(callbackRequired, out int month))
                    return null;

                var today = DateTime.Today;

                try
                {
                    candidate = new DateTime(today.Year, month, today.Day);

                    if (candidate < today)
                        candidate = candidate.AddYears(1);
                }
                catch
                {
                    // π.χ. 31 Φεβρουαρίου
                    int daysInMonth = DateTime.DaysInMonth(today.Year, month);

                    candidate = new DateTime(
                        today.Year,
                        month,
                        Math.Min(today.Day, daysInMonth));

                    if (candidate < today)
                        candidate = candidate.AddYears(1);
                }
            }

            // Βρες την πρώτη εργάσιμη και μη αργία ημέρα
            while (true)
            {
                bool workingDay =
                    TaskManager.Current
                        .GetActiveDays()
                        .Contains(candidate.DayOfWeek);

                if (!workingDay)
                {
                    candidate = candidate.AddDays(1);
                    continue;
                }

                if (await IsHolidayOrClosedAsync(candidate))
                {
                    candidate = candidate.AddDays(1);
                    continue;
                }

                return candidate.Date;
            }
        }


        public HashSet<DayOfWeek> GetActiveDays()
        {
            var app = (App.Current as App);
            var wh = app?.WorkingHours;
            var result = new HashSet<DayOfWeek>();

            if (wh == null || wh.DaysOfWeek == null || wh.DaysOfWeek.Count == 0)
            {
                return new HashSet<DayOfWeek>
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday
        };
            }

            foreach (var obj in wh.DaysOfWeek)
            {
                if (obj == null)
                    continue;

                // Extract *any* string property from the DayOfWeekObject
                string dayString = obj.ToString();

                var props = obj.GetType().GetProperties();
                foreach (var p in props)
                {
                    if (p.PropertyType == typeof(string))
                    {
                        var value = p.GetValue(obj) as string;
                        if (!string.IsNullOrWhiteSpace(value))
                        {
                            dayString = value.Trim();
                            break;
                        }
                    }
                }

                if (dayString == null)
                    continue;

                switch (dayString.ToLower())
                {
                    case "monday": result.Add(DayOfWeek.Monday); break;
                    case "tuesday": result.Add(DayOfWeek.Tuesday); break;
                    case "wednesday": result.Add(DayOfWeek.Wednesday); break;
                    case "thursday": result.Add(DayOfWeek.Thursday); break;
                    case "friday": result.Add(DayOfWeek.Friday); break;
                    case "saturday": result.Add(DayOfWeek.Saturday); break;
                    case "sunday": result.Add(DayOfWeek.Sunday); break;
                }
            }

            return result;
        }

        public async Task<List<TimeSlot>> GetTimeSlots(DateTime dateTime)
        {
            List<TimeSlot> timeSlots = new List<TimeSlot>();

            if (string.IsNullOrWhiteSpace(CalendarID))
            {


                App.KeepLogFile($"No calendar found");

                App myApp = (App.Current as App);
                CalendarID = SipClientSettings.Current.CalendarID;// (await myApp.GetCalendar(this)).Id;

            }

            //var events = await App.GraphClient.Me.Calendars[CalendarID].Events.GetAsync(requestConfiguration =>
            //{
            //    requestConfiguration.QueryParameters.Filter = $"start/dateTime ge '{dateTime.ToString("yyyy-MM-ddTHH:mm:ss")}' and start/dateTime lt '{(dateTime + TimeSpan.FromDays(1)).Date.ToString("yyyy-MM-ddTHH:mm:ss")}'";
            //});

            var events = await App.GraphClient.Me.Calendars[CalendarID].CalendarView.GetAsync(cfg =>
            {
                cfg.QueryParameters.StartDateTime = dateTime.Date.ToString("o");
                cfg.QueryParameters.EndDateTime = dateTime.Date.AddDays(1).ToString("o");
            });

            var dayEvents = events?.Value?.ToList() ?? new List<Event>();

            //var dayEvents = events.Value?.ToList();

            var tt = (App.Current as App);

            if ((App.Current as App).OfficeAccount != null)
            {
                Hour = (App.Current as App).WorkingHours.StartTime.Value.Hour;
                WorkingHours = (App.Current as App).WorkingHours.EndTime.Value.Hour - (App.Current as App).WorkingHours.StartTime.Value.Hour;
            }
            timeSlots.Clear();
            Random random = new Random();
            var startDate = dateTime.ToLocalTime().Date + TimeSpan.FromHours(Hour);
            int timeslot = 0;
            int.TryParse(SipClientSettings.Current.TimeSlot, out timeslot);

            int slots = Convert.ToInt32(WorkingHours * 60 / timeslot);
            int totalSlots = slots;


            int maxconcurrentbooking = 0;
            int.TryParse(SipClientSettings.Current.ConcurrentBookingLimit, out maxconcurrentbooking);
            var eventStarts = dayEvents.Select(x => x.Start.ToDateTime().ToLocalTime()).ToList();
            do
            {
                var timeSlot = new TimeSlot() { DateTime = startDate, MaxConcurrentTask = maxconcurrentbooking };


                if (timeSlot.DateTime <= DateTime.Now)
                {
                    startDate += TimeSpan.FromMinutes(timeslot);
                    continue;
                }
                timeSlots.Add(timeSlot);
                startDate += TimeSpan.FromMinutes(timeslot);

                //var lt = dayEvents.FirstOrDefault()?.Start.ToDateTime().ToLocalTime();
                //var ut = dayEvents.FirstOrDefault()?.Start.ToDateTime().ToUniversalTime();


                //int tasks = dayEvents.Where(x => x.Start.ToDateTime().ToLocalTime() >= timeSlot.DateTime.ToLocalTime() &&
                //(x.Start.ToDateTime().ToLocalTime() < timeSlot.DateTime.ToLocalTime() + TimeSpan.FromMinutes(timeslot))).Count();

                int tasks = eventStarts.Count(start => start >= timeSlot.DateTime && start < timeSlot.DateTime.AddMinutes(timeslot));

                //int tasks = timeSlot.Tasks.Count;


                for (int i = 0; i < tasks; i++)
                {
                    timeSlot.Tasks.Add(new TaskVm());
                }


            } while (--slots > 0);

            App.KeepLogFile($"[SLOTS] day={dateTime:yyyy-MM-dd} Hour={Hour} WorkingHours={WorkingHours}");
            App.KeepLogFile($"[SLOTS] produced={timeSlots.Count}");

            return timeSlots;
        }


        #region Calling Tasks Management

        private const int MaxAssignedCallingTasks = 10;

        // =====================================================
        // GET PENDING TASKS SUMMARY
        // =====================================================

        public UserTasksResponse GetPendingTasksSummary()
        {
            using (var database = App.database.NewDBContext())
            {
                var pending = database.CallerTask
                    .Where(x => x.CallUID == null);

                return new UserTasksResponse
                {
                    Tasks = new List<CallerTask>(),

                    TotalPendingTasks = pending.Count(),

                    FirstPendingTaskDate = pending
                        .Min(x => (DateTime?)x.DueDate)
                };
            }
        }


        // =====================================================
        // GET AND ASSIGN USER CALLING TASKS
        // =====================================================

        public List<CallerTask> GetUserCallingTasks(
            int userId,
            DateTime selectedDate)
        {
            DateTime fromDate = selectedDate.Date;
            DateTime tillDate = fromDate.AddDays(1);

            using (var database = App.database.NewDBContext())
            {
                //using (var transaction = database.Database.BeginTransaction(                    IsolationLevel.Serializable))
                using (var transaction = ((DbContext)database).Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var user = database.Users
                        .FirstOrDefault(x => x.Id == userId);

                    if (user == null)
                        throw new InvalidOperationException("Calling task user not found.");

                    var tasks = database.CallerTask
                        .Where(x =>
                            x.User_Id == userId &&
                            x.CallUID == null &&
                            x.DueDate >= fromDate &&
                            x.DueDate < tillDate)
                        .OrderBy(x => x.ImportDate)
                        .ThenBy(x => x.Id)
                        .ToList();

                    int remaining = Math.Max(0, MaxAssignedCallingTasks - tasks.Count);

                    if (remaining > 0)
                    {
                        var available = database.CallerTask
                            .Where(x =>
                                x.User_Id == null &&
                                x.CallUID == null &&
                                x.DueDate >= fromDate &&
                                x.DueDate < tillDate)
                            .OrderBy(x => x.ImportDate)
                            .ThenBy(x => x.Id)
                            .Take(remaining)
                            .ToList();

                        foreach (var task in available)
                        {
                            task.User_Id = userId;
                        }

                        database.SaveChanges();

                        tasks.AddRange(available);
                    }

                    transaction.Commit();

                    return tasks
                        .OrderBy(x => x.ImportDate)
                        .ThenBy(x => x.Id)
                        .ToList();
                }
            }
        }


        // =====================================================
        // COMPLETE CALLING TASK
        // =====================================================

        public bool CompleteCallingTask(int taskId, string callUid, int userId)
        {
            if (string.IsNullOrWhiteSpace(callUid))
                return false;

            using (var database = App.database.NewDBContext())
            {
                //using (var transaction = database.Database.BeginTransaction(                    IsolationLevel.Serializable))
                using (var transaction = ((DbContext)database).Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var task = database.CallerTask
                        .FirstOrDefault(x =>
                            x.Id == taskId &&
                            x.User_Id == userId &&
                            x.CallUID == null);

                    if (task == null)
                        return false;

                    task.CallUID = callUid;

                    database.SaveChanges();

                    transaction.Commit();

                    App.KeepLogFile($"[TASK COMPLETED] Task={taskId}, User={userId}");

                    return true;
                }
            }
        }


        // =====================================================
        // SKIP CALLING TASK
        // =====================================================

        public bool SkipCallingTask(int taskId, int userId)
        {
            using (var database = App.database.NewDBContext())
            {
                //using (var transaction = database.Database.BeginTransaction(                    IsolationLevel.Serializable))
                using (var transaction = ((DbContext)database).Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var task = database.CallerTask
                        .FirstOrDefault(x =>
                            x.Id == taskId &&
                            x.User_Id == userId &&
                            x.CallUID == null);

                    if (task == null)
                        return false;

                    DateTime? lastImportDate = database.CallerTask
                        .Where(x => x.CallUID == null)
                        .Max(x => (DateTime?)x.ImportDate);

                    DateTime nextPosition =
                        lastImportDate.HasValue
                            ? lastImportDate.Value.AddSeconds(30)
                            : DateTime.UtcNow.AddSeconds(30);

                    task.ImportDate = nextPosition;

                    task.User_Id = null;

                    database.SaveChanges();

                    transaction.Commit();

                    App.KeepLogFile($"[TASK SKIPPED] Task={taskId}, User={userId}");

                    return true;
                }
            }
        }


        // =====================================================
        // RELEASE USER CALLING TASKS
        // =====================================================

        public void ReleaseCallingTasks(int userId)
        {
            using (var database = App.database.NewDBContext())
            {
                //using (var transaction = database.Database.BeginTransaction(                    IsolationLevel.Serializable))
                using (var transaction = ((DbContext)database).Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var tasks = database.CallerTask
                        .Where(x =>
                            x.User_Id == userId &&
                            x.CallUID == null)
                        .ToList();

                    foreach (var task in tasks)
                    {
                        task.User_Id = null;
                    }

                    database.SaveChanges();

                    transaction.Commit();

                    App.KeepLogFile($"[TASKS RELEASED] User={userId}, Count={tasks.Count}");
                }
            }
        }

        #endregion










    }


    public class DelegateCommand : ICommand
    {
        public Action<object> CommandAction { get; set; }
        public Func<bool> CanExecuteFunc { get; set; }

        public void Execute(object parameter)
        {
            CommandAction?.Invoke(parameter);
        }

        public bool CanExecute(object parameter)
        {
            return CanExecuteFunc == null || CanExecuteFunc();
        }
        public event EventHandler CanExecuteChanged;
        public void RaiseCanExecuteChanged()
        {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }

}

