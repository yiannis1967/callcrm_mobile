using CallerIDEntities;
using CallerIDExtensions;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Kiota.Abstractions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static CallCRM_Maui.CalendarEvents;
using System.Windows.Input;
using Application = Microsoft.Maui.Controls.Application;

namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for DateSelectorWindow.xaml
    /// </summary>
    public partial class DateSelectorWindow : ContentPage, INotifyPropertyChanged
    {
        public DateSelectorWindow()
        {
            InitializeComponent();


            //MessageBox.Show("DateSelectorWindow Constructor");

            BindingContext = this;


            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }


            //Loaded += DateSelectorWindow_Loaded;

        }
        private readonly TaskCompletionSource<bool> _result = new();
        public Task<bool> WaitForResultAsync()
        {
            return _result.Task;
        }


        CalendarEvent CalendarEvent { get; set; }

        public DateSelectorWindow(CalendarEvent calendarEvent, CallerData callerData, CallingPerson contact)
        {
            InitializeComponent();

            //MessageBox.Show("DateSelectorWindow Constructor with paramas");

            CallerData = callerData;
            Contact = contact;
            CalendarEvent = calendarEvent;



            DateTime? initialDate = MilestoneDate;


            SelectedDate = CalendarEvent._event.Start.ToDateTime().ToLocalTime().Date;
            calendar.Date = SelectedDate;
            //ShowDateTasks(SelectedDate.Value);
            BindingContext = this;

            if ((App.Current as App).WorkingHours != null)
            {
                var dd = (App.Current as App).WorkingHours.DaysOfWeek.Select(x => x.Value).ToArray();
            }
            RemoveSaturdays();
            //Loaded += DateSelectorWindow_Loaded;
        }

        private List<DayOfWeek> _activeDays = new();

        private void RemoveSaturdays()
        {
            if ((App.Current as App)?.WorkingHours == null)
                return;

            calendar.MinimumDate = MilestoneDate;
            calendar.MaximumDate = DateTime.Today.AddDays(360);

            _activeDays = (App.Current as App)
                .WorkingHours
                .DaysOfWeek
                .Select(x => Enum.Parse<DayOfWeek>(x.Value.ToString()))
                .ToList();
        }

        //private void RemoveSaturdays()
        //{
        //    var datePicker = calendar;
        //    if (datePicker == null)
        //        return;
        //    datePicker.MinimumDate = MilestoneDate;

        //    // In following 2 variables I'm deciding the range for BlackoutDates property.
        //    var minDate = MilestoneDate;
        //    var maxDate = DateTime.Today + TimeSpan.FromDays(360);

        //    // In the following for loop, I'm checking every date in given range and if the day is Saturday or Sunday I'm adding them to blackoutdates to remove them form the calender.
        //    for (var day = minDate; day <= maxDate && DateTime.MaxValue > day; day = day.AddDays(1))
        //    {
        //        try
        //        {

        //            var activeDays = (App.Current as App).WorkingHours.DaysOfWeek.Select(x => x.Value.ToString()).ToList();
        //            if (!activeDays.Contains(day.DayOfWeek.ToString()))
        //            {
        //                datePicker.BlackoutDates.Add(new CalendarDateRange(day));
        //            }
        //        }
        //        catch (System.Exception error)
        //        {


        //        }

        //        //    foreach (var dayOfWeek in (App.Current as App).WorkingHours.DaysOfWeek)
        //        //{
        //        //    if (day.DayOfWeek.ToString() == dayOfWeek?.ToString())
        //        //    {
        //        //        datePicker.BlackoutDates.Add(new CalendarDateRange(day));
        //        //    }
        //        //}
        //    }
        //}


        public ICommand CalenderOpenedCmd { get; set; }



        public event PropertyChangedEventHandler PropertyChanged;



        public CallerData CallerData { get; }
        public CallerTask CallerTask { get; }

        //public DateTime? SelectedDate
        //{
        //    get => _SelectedDate;
        //    set
        //    {
        //        _SelectedDate = value;

        //        ShowDateTasks(_SelectedDate.Value);



        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedDate)));
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DateDescription)));


        //    }
        //}

        protected override void OnAppearing()
        {
            base.OnAppearing();


            ShowDateTasks(SelectedDate);
        }


        DateTime _selectedDate;

        public DateTime SelectedDate
        {
            get => _selectedDate;
            set
            {
                var activeDays = (App.Current as App)
                    ?.WorkingHours?
                    .DaysOfWeek?
                    .Select(x => x.Value.ToString())
                    .ToList();

                if (activeDays != null &&
                    !activeDays.Contains(value.DayOfWeek.ToString()))
                {
                    MainThread.BeginInvokeOnMainThread(async () =>
                    {
                        await Application.Current.MainPage.DisplayAlert(
                            "Invalid Date",
                            "This day is not available.",
                            "OK");

                        calendar.Date = _selectedDate;
                    });

                    return;
                }

                _selectedDate = value;

                ShowDateTasks(value);

                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(SelectedDate)));

                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(DateDescription)));
            }
        }
        public string DateDescription
        {
            get
            {
                return SelectedDate.ToString("dd MMMM yyyy");
            }

        }

        CallingPerson Contact;

        public DateSelectorWindow(CallerIDEntities.CallerTask callerTask, CallerIDEntities.CallingPerson contact, DateTime? initialDate = null, CallerData callerData = null)
        {
            InitializeComponent();

            //MessageBox.Show("DateSelectorWindow Constructor eda");

            CallerData = callerData;
            CallerTask = callerTask;
            if (initialDate < MilestoneDate)
                initialDate = MilestoneDate;
            Contact = contact;
            SelectedDate = initialDate ?? DateTime.Today;
            calendar.Date = SelectedDate;
            //ShowDateTasks(SelectedDate.Value);
            BindingContext = this;
            RemoveSaturdays();

            //Loaded += DateSelectorWindow_Loaded;
        }

        //private void DateSelectorWindow_Loaded(object sender, EventArgs e)
        //{
        //    Dispatcher.BeginInvoke(new Action(() =>
        //    {
        //        if (TimeSlotListBox.SelectedItem != null)
        //        {
        //            TimeSlotListBox.ScrollIntoView(
        //                TimeSlotListBox.SelectedItem);

        //            TimeSlotListBox.UpdateLayout();

        //            var item = (ListBoxItem)
        //                TimeSlotListBox.ItemContainerGenerator.ContainerFromItem(
        //                    TimeSlotListBox.SelectedItem);

        //            item?.Focus();
        //        }
        //    }),
        //    System.Windows.Threading.DispatcherPriority.Background);
        //}



        private async void Ok_Click(object sender, EventArgs e)
        {
            SelectedDate = calendar.Date;

            DisplayAlert("Date Selected", $"Selected date: {SelectedDate.ToString("dd MMMM yyyy")}", "OK");

            await Navigation.PopModalAsync();
        }

        public ObservableCollection<TimeSlot> TimeSlots { get; set; } = new ObservableCollection<TimeSlot>();

        private async void Cancel_Click(object sender, EventArgs e)
        {
            //DialogResult = false;
            ////MessageBox.Show("Date selection cancelled.");
            //Close();
            await Navigation.PopModalAsync();
        }
        public double Hour = 8.5;

        public double WorkingHours = 8;

        public async void ShowDateTasks(DateTime dateTime)
        {


            TimeSlots.Clear();

            (await TaskManager.Current.GetTimeSlots(_selectedDate)).ForEach((x) =>
            {

                TimeSlots.Add(x);
                if (CalendarEvent != null && CalendarEvent._event.Start.ToDateTime().ToLocalTime() == x.DateTime.ToLocalTime())
                {
                    //                    TimeSlotListBox.SelectedItem = x;
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        TimeSlotListBox.ScrollTo(
                            x,
                            position: ScrollToPosition.Center,
                            animate: true);
                    });
                 
                    TimeSlotListBox.Focus();
                }


            });
            return;



            //if (string.IsNullOrWhiteSpace(CalendarID))
            //{
            //    App myApp = (App.Current as App);
            //    CalendarID = SipClientSettings.Current.CalendarID;// (await myApp.GetCalendar(this)).Id;

            //}

            ////int timeScale = 14;

            ////int.TryParse(SipClientSettings.Current.TimeSlot, out timeScale);
            ////var calendarId = SipClientSettings.Current.Calendar.Id; // Ensure this is the correct property for the calendar's ID
            //var events = await App.GraphClient.Me.Calendars[CalendarID].Events.GetAsync(requestConfiguration =>
            //{
            //    requestConfiguration.QueryParameters.Filter = $"start/dateTime ge '{dateTime.ToString("yyyy-MM-ddTHH:mm:ss")}' and start/dateTime lt '{(dateTime + TimeSpan.FromDays(1)).Date.ToString("yyyy-MM-ddTHH:mm:ss")}'";
            //});
            //var dayEvents = events.Value?.ToList();

            //var tt = (App.Current as App);

            //if ((App.Current as App).OfficeAccount != null)
            //{
            //    Hour = (App.Current as App).WorkingHours.StartTime.Value.Hour;
            //    WorkingHours = (App.Current as App).WorkingHours.EndTime.Value.Hour - (App.Current as App).WorkingHours.StartTime.Value.Hour;
            //}
            //TimeSlots.Clear();
            //Random random = new Random();
            //var startDate = dateTime.ToLocalTime().Date + TimeSpan.FromHours(Hour);
            //int timeslot = 0;
            //int.TryParse(SipClientSettings.Current.TimeSlot, out timeslot);

            //int slots = Convert.ToInt32(WorkingHours * 60 / timeslot);
            //int totalSlots = slots;

            //int maxconcurrentbooking = 0;
            //int.TryParse(SipClientSettings.Current.ConcurrentBookingLimit, out maxconcurrentbooking);
            //do
            //{
            //    var timeSlot = new TimeSlot() { DateTime = startDate, MaxConcurrentTask = maxconcurrentbooking };


            //    if (timeSlot.DateTime <= DateTime.Now)
            //    {
            //        startDate += TimeSpan.FromMinutes(timeslot);
            //        continue;
            //    }
            //    TimeSlots.Add(timeSlot);
            //    startDate += TimeSpan.FromMinutes(timeslot);

            //    var lt = dayEvents.FirstOrDefault()?.Start.ToDateTime().ToLocalTime();
            //    var ut = dayEvents.FirstOrDefault()?.Start.ToDateTime().ToUniversalTime();

            //    foreach (Microsoft.Graph.Models.Event dayEvent in dayEvents)
            //    {
            //        //await App.GraphClient.Me.Events[dayEvent.Id].DeleteAsync();

            //    }

            //    int tasks = dayEvents.Where(x => x.Start.ToDateTime().ToLocalTime() >= timeSlot.DateTime.ToLocalTime() &&
            //    (x.Start.ToDateTime().ToLocalTime() < timeSlot.DateTime.ToLocalTime() + TimeSpan.FromMinutes(timeslot))).Count();
            //    //int tasks = timeSlot.Tasks.Count;


            //    for (int i = 0; i < tasks; i++)
            //    {
            //        timeSlot.Tasks.Add(new TaskVm());
            //    }
            //    if (CalendarEvent != null && CalendarEvent._event.Start.ToDateTime().ToLocalTime() == timeSlot.DateTime.ToLocalTime())
            //    {
            //        TimeSlotListBox.SelectedItem = timeSlot;
            //        TimeSlotListBox.Focus();
            //    }



            //} while (--slots > 0);

        }



        public static async void Test(string calendarId)
        {


            //string calendarId = "AQMkADM5YWI2ZTFiLWE4MjktNDM5MC04ZGFjLTQ3MzJkM2M2MGFkMABGAAADide3H_L3EESuxB1MKd_xcwcAAu9W7Mty6kmSLESaqp9bSAAAAgEGAAAAAu9W7Mty6kmSLESaqp9bSAACISbF5wAAAA==";

            //var events = await App.GraphClient.Me.Calendars[calendarId].Events
            var graphClient = App.GraphClient;
            var @event = new Event
            {
                Subject = "Project Milestone",
                Start = new DateTimeTimeZone
                {
                    DateTime = "2025-07-10T10:00:00",
                    TimeZone = "UTC"
                },
                End = new DateTimeTimeZone
                {
                    DateTime = "2025-07-10T11:00:00",
                    TimeZone = "UTC"
                },
                Extensions = new List<Extension>
    {
        new OpenTypeExtension
        {
            ExtensionName = "com.contoso.projectData",
            AdditionalData = new Dictionary<string, object>
            {
                { "milestoneId", "MS-001" },
                { "status", "Planned" }
            }
        }
    }
            };

            //await graphClient.Me.Calendars[calendarId].Events.PostAsync(@event);




            var filterDate = (DateTime.UtcNow - TimeSpan.FromDays(5)).ToString("yyyy-MM-ddTHH:mm:ss");

            var events = await graphClient.Me.Calendars[calendarId].Events.GetAsync(q =>
            {
                q.QueryParameters.Filter = $"start/dateTime ge '{filterDate}' ";

            });


            foreach (var ev in events.Value)
            {
                try
                {

                    if (ev.Body?.Content != null)
                    {
                        var doc = new HtmlAgilityPack.HtmlDocument();
                        doc.LoadHtml(ev.Body.Content);

                        (App.Current as App).KeepLogFile($"ev.Body.Content {ev.Body.Content}");

                        var ptags = doc.DocumentNode.DescendantNodes().Where(x => x.Name == "p" && x.Attributes.Any(y => y.Name == "id" && y.Value == "TaskID")).ToArray();

                        if (ptags.Length > 0)
                        {

                        }
                    }
                }
                catch (System.Exception error)
                {


                }


            }



        }

        private async void TimeSlotListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.Count == 0)
                return;

            var timeSlot =
                e.CurrentSelection.FirstOrDefault() as TimeSlot;

            if (timeSlot == null)
                return;

            await CreateSelectedSlot(timeSlot);
        }


        private async Task CreateSelectedSlot(TimeSlot timeSlot)
        {
            if (timeSlot == null)
                return;
            if (CalendarEvent != null)
            {
                await CreateCalendarEventAsync(timeSlot, CalendarEvent.Identity, CalendarEvent.EventID);
            }
            else
            {
                await CreateCalendarEventAsync(timeSlot, CallerTask?.Identity, null);
            }
            //    if (OnTaskCreation)
            //        return;
            //    try
            //    {
            //        OnTaskCreation = true;

            //        TimeSlot timeSlot = TimeSlotListBox.SelectedItem as TimeSlot;

            //        var calendar = SipClientSettings.Current.Calendar;




            //        if (timeSlot != null && timeSlot.AvailableTask == 0)
            //        {
            //            //MessageBox.Show("There are no available tasks for this time slot.", "No Availability", MessageBoxButton.OK, MessageBoxImage.Information);
            //            MessageBox.Show(Properties.Resource.NoAvailabilityText, Properties.Resource.NoAvailabilityTitle, MessageBoxButton.OK, MessageBoxImage.Information);
            //            return;
            //        }
            //        string identity = this.CallerTask?.Identity;

            //        if (identity == null)
            //            identity = CalendarEvent?.Identity;


            //        string eventID = CalendarEvent?.EventID;
            //        DateTime actualDate = DateTime.MinValue;
            //        if (App.CallerIDPlugin?.CreateEvent(this, timeSlot.DateTime, ref identity, Contact.Name, CallerData, ref eventID, ref actualDate) == false)
            //        {
            //            MessageBox.Show(Properties.Resource.NoAvailabilityFromPluginText, Properties.Resource.NoAvailabilityTitle, MessageBoxButton.OK, MessageBoxImage.Information);
            //            return;
            //        }




            //        var paragraphs = new List<string>();
            //        paragraphs.Add(Contact.Name);
            //        paragraphs.Add(Contact.MobilePhone);
            //        paragraphs.Add(Contact.Phone);
            //        paragraphs.Add(Contact.ExtraPhone);
            //        if (CallerTask != null)
            //        {
            //            paragraphs.Add(CallerTask.Description);
            //            paragraphs.Add(CallerTask.TaskDateText);
            //            paragraphs.Add(CallerTask.Type);
            //            foreach (var property in CallerTask.PropertiesEx)
            //            {
            //                if (property.Value != null)
            //                    paragraphs.Add(property.Value.ToString());
            //            }
            //        }
            //        await TaskManager.Current.CreateCalendarEventAsync(timeSlot, identity, Contact, paragraphs, eventID);






            //        // this one erased as it has been moved to taskmanager
            //        // await CreateCalendarEventAsync(timeSlot, identity, eventID);




            //        DialogResult = true;
            //        //MessageBox.Show($"about to close");
            //        Close();
            //    }
            //    catch (System.Exception error)
            //    {

            //        (App.Current as App).KeepLogFile($"{DateTime.Now.ToString()} DateSelectorWindow ListBox_MouseDoubleClick error: {error.ToString()} {Environment.NewLine} {error.StackTrace} {Environment.NewLine}");

            //    }
            //    finally
            //    {
            //        OnTaskCreation = false;

            //    }

        }

        //private async void ListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        //{
        //    if (OnTaskCreation)
        //        return;
        //    try
        //    {
        //        OnTaskCreation = true;

        //        TimeSlot timeSlot = TimeSlotListBox.SelectedItem as TimeSlot;

        //        var calendar = SipClientSettings.Current.Calendar;




        //        if (timeSlot != null && timeSlot.AvailableTask == 0)
        //        {
        //            //MessageBox.Show("There are no available tasks for this time slot.", "No Availability", MessageBoxButton.OK, MessageBoxImage.Information);
        //            MessageBox.Show(Properties.Resource.NoAvailabilityText, Properties.Resource.NoAvailabilityTitle, MessageBoxButton.OK, MessageBoxImage.Information);
        //            return;
        //        }
        //        string identity = this.CallerTask?.Identity;

        //        if (identity == null)
        //            identity = CalendarEvent?.Identity;


        //        string eventID = CalendarEvent?.EventID;
        //        DateTime actualDate = DateTime.MinValue;
        //        if (App.CallerIDPlugin?.CreateEvent(this, timeSlot.DateTime, ref identity, Contact.Name, CallerData, ref eventID, ref actualDate) == false)
        //        {
        //            MessageBox.Show(Properties.Resource.NoAvailabilityFromPluginText, Properties.Resource.NoAvailabilityTitle, MessageBoxButton.OK, MessageBoxImage.Information);
        //            return;
        //        }




        //        var paragraphs = new List<string>();
        //        paragraphs.Add(Contact.Name);
        //        paragraphs.Add(Contact.MobilePhone);
        //        paragraphs.Add(Contact.Phone);
        //        paragraphs.Add(Contact.ExtraPhone);
        //        if (CallerTask != null)
        //        {
        //            paragraphs.Add(CallerTask.Description);
        //            paragraphs.Add(CallerTask.TaskDateText);
        //            paragraphs.Add(CallerTask.Type);
        //            foreach (var property in CallerTask.PropertiesEx)
        //            {
        //                if (property.Value != null)
        //                    paragraphs.Add(property.Value.ToString());
        //            }
        //        }
        //        await TaskManager.Current.CreateCalendarEventAsync(timeSlot, identity, Contact, paragraphs, eventID);






        //        // this one erased as it has been moved to taskmanager
        //        // await CreateCalendarEventAsync(timeSlot, identity, eventID);




        //        DialogResult = true;
        //        //MessageBox.Show($"about to close");
        //        Close();
        //    }
        //    catch (System.Exception error)
        //    {

        //        (App.Current as App).KeepLogFile($"{DateTime.Now.ToString()} DateSelectorWindow ListBox_MouseDoubleClick error: {error.ToString()} {Environment.NewLine} {error.StackTrace} {Environment.NewLine}");

        //    }
        //    finally
        //    {
        //        OnTaskCreation = false;

        //    }
        //}
        public DateTime MilestoneDate
        {
            get
            {
                return DateTime.Today;
            }
        }

        public string CalendarID { get; private set; }
        public bool OnTaskCreation { get; private set; }

        // Example: Create a new event in the calendar (assuming Microsoft Graph or similar API is used)
        // This code should be placed where you want to trigger event creation, e.g., after double-clicking a time slot.

        private async Task CreateCalendarEventAsync(TimeSlot timeSlot, string identity, string eventID)
        {

            int timeScale = 0;
            int.TryParse(SipClientSettings.Current.TimeSlot, out timeScale); // minutes
                                                                             // Get the specific calendar (replace with your logic to select the calendar)
                                                                             //var calendarId = SipClientSettings.Current.Calendar.Id; // Ensure this is the correct property for the calendar's ID




            //// Get the events from the specified calendar
            //var events = await App.GraphClient.Me.Calendars[calendarId].Events.GetAsync();

            //// 'events' is a collection of Microsoft.Graph.Models.Event objects
            //if (events?.Value != null)
            //{
            //    foreach (var calendarEvent in events.Value)
            //    {
            //        // Example: Output event subject and start time
            //        Console.WriteLine($"{calendarEvent.Subject} - {calendarEvent.Start?.DateTime}");
            //    }
            //}


            //return;


            if (CalendarEvent != null)
            {

                List<string> propertiesValues = new List<string>();
                propertiesValues.Add(Contact.Name);

                propertiesValues.Add(Contact.MobilePhone);
                propertiesValues.Add(Contact.Phone);
                propertiesValues.Add(Contact.ExtraPhone);
                if (CallerTask != null)
                {
                    propertiesValues.Add(CallerTask.Description);
                    propertiesValues.Add(CallerTask.TaskDateText);
                    propertiesValues.Add(CallerTask.Type);
                    foreach (var property in CallerTask.PropertiesEx)
                    {
                        if (property.Value != null)
                            propertiesValues.Add(property.Value.ToString());
                    }
                }

                propertiesValues = propertiesValues.Where(x => !string.IsNullOrEmpty(x)).Select(x => $"<p>{x}</p>").ToList();


                TaskManager.Current.Move(CalendarEvent, timeSlot, identity, Contact);
            }
            else
            {

                List<string> propertiesValues = new List<string>();
                propertiesValues.Add(Contact.Name);

                propertiesValues.Add(Contact.MobilePhone);
                propertiesValues.Add(Contact.Phone);
                propertiesValues.Add(Contact.ExtraPhone);
                if (CallerTask != null)
                {
                    propertiesValues.Add(CallerTask.Description);
                    propertiesValues.Add(CallerTask.TaskDateText);
                    propertiesValues.Add(CallerTask.Type);
                    foreach (var property in CallerTask.PropertiesEx)
                    {
                        if (property.Value != null)
                            propertiesValues.Add(property.Value.ToString());
                    }
                }

                propertiesValues = propertiesValues.Where(x => !string.IsNullOrEmpty(x)).Select(x => $"<p>{x}</p>").ToList();
                //propertiesValues.Insert(0, $"<p id=\"TaskID\"  event_id==\"{eventID}\">{identity}</p>");

                TaskManager.Current.CreateCalendarEventAsync(timeSlot, identity, Contact, propertiesValues, eventID);

                SelectedDate = timeSlot.DateTime;
            }
            return;






            //Event oldEvent = CalendarEvent?._event;
            //if (oldEvent == null)
            //{
            //    var events = await App.GraphClient.Me.Calendars[CalendarID].Events.GetAsync(requestConfiguration =>
            //    {
            //        requestConfiguration.QueryParameters.Filter = $"start/dateTime ge '{MilestoneDate.ToString("yyyy-MM-ddTHH:mm:ss")}' and subject eq '{Contact.Name /*CallerTask.ContactName*/}'";
            //    });
            //    oldEvent = events.Value?.ToArray().FirstOrDefault();
            //}

            //if (oldEvent != null)
            //{

            //    // To update an existing event, you need the event's ID and use the PatchAsync method.
            //    // Example:
            //    if (oldEvent != null)
            //    {
            //        oldEvent.Start = new DateTimeTimeZone
            //        {
            //            DateTime = timeSlot.DateTime.ToString("yyyy-MM-ddTHH:mm:ss"),
            //            TimeZone = TimeZoneInfo.Local.Id
            //        };
            //        oldEvent.End = new DateTimeTimeZone
            //        {
            //            DateTime = timeSlot.DateTime.AddMinutes(timeScale).ToString("yyyy-MM-ddTHH:mm:ss"),
            //            TimeZone = TimeZoneInfo.Local.Id
            //        };
            //        oldEvent.Subject = Contact.Name;
            //        if (!string.IsNullOrEmpty(SipClientSettings.Current.BusinessAddress))
            //            oldEvent.Locations.Add(new Location() { LocationType = LocationType.BusinessAddress, Address = new PhysicalAddress { Street = SipClientSettings.Current.BusinessAddress } });

            //        oldEvent.OnlineMeetingProvider = null;

            //        if (Contact != null)
            //        {
            //            if (!string.IsNullOrEmpty(Contact.Company))
            //                oldEvent.Attendees.Add(new Attendee() { EmailAddress = new EmailAddress { Address = Contact.Company } });
            //        }
            //        oldEvent = await App.GraphClient.Me.Calendars[CalendarID].Events[oldEvent.Id].PatchAsync(oldEvent);

            //        if (CalendarEvent != null)
            //            CalendarEvent._event = oldEvent;
            //    }

            //}
            //else
            //{

            //    //string Content=""

            //    List<string> propertiesValues = new List<string>();
            //    propertiesValues.Add(Contact.Name);

            //    propertiesValues.Add(Contact.MobilePhone);
            //    propertiesValues.Add(Contact.Phone);
            //    propertiesValues.Add(Contact.ExtraPhone);
            //    if (CallerTask != null)
            //    {
            //        propertiesValues.Add(CallerTask.Description);
            //        propertiesValues.Add(CallerTask.TaskDateText);
            //        propertiesValues.Add(CallerTask.Type);
            //        foreach (var property in CallerTask.PropertiesEx)
            //        {
            //            if (property.Value != null)
            //                propertiesValues.Add(property.Value.ToString());
            //        }
            //    }

            //    propertiesValues = propertiesValues.Where(x => !string.IsNullOrEmpty(x)).Select(x => $"<p>{x}</p>").ToList();
            //    propertiesValues.Insert(0, $"<p id=\"TaskID\"  event_id==\"{eventID}\">{identity}</p>");


            //    var extension = new OpenTypeExtension
            //    {
            //        ExtensionName = "callerID.eventMetadata",
            //        AdditionalData = new Dictionary<string, object>
            //        {
            //            { "Identity", identity }
            //        }
            //    };


            //    //bool created = App.CallerIDPlugin.CreateEvent(this, DateTime.UtcNow, CallerTask.Identity, CallerTask.ContactName, );


            //    var newevent = new Microsoft.Graph.Models.Event
            //    {
            //        Body = new ItemBody
            //        {
            //            ContentType = BodyType.Html,
            //            Content = propertiesValues.Aggregate((current, next) => current + next)
            //        },
            //        Subject = Contact.Name,//  CallerTask.ContactName,
            //        Start = new DateTimeTimeZone
            //        {
            //            DateTime = timeSlot.DateTime.ToString("yyyy-MM-ddTHH:mm:ss"),
            //            TimeZone = TimeZoneInfo.Local.Id
            //        },
            //        End = new DateTimeTimeZone
            //        {
            //            DateTime = timeSlot.DateTime.AddMinutes(timeScale).ToString("yyyy-MM-ddTHH:mm:ss"),
            //            TimeZone = TimeZoneInfo.Local.Id
            //        },
            //        Locations = new List<Location>(),
            //        Attendees = new List<Attendee>(),
            //        OnlineMeetingProvider = null,
            //        Extensions = new List<Extension> { extension }

            //    };//
            //    if (!string.IsNullOrEmpty(Contact.Company))
            //        newevent.Attendees.Add(new Attendee() { EmailAddress = new EmailAddress { Address = Contact.Company } });
            //    if (!string.IsNullOrEmpty(SipClientSettings.Current.BusinessAddress))
            //        newevent.Locations.Add(new Location() { LocationType = LocationType.BusinessAddress, Address = new PhysicalAddress { Street = SipClientSettings.Current.BusinessAddress } });

            //    var permissions = await App.GraphClient.Me.Calendars[CalendarID].CalendarPermissions.GetAsync();
            //    foreach (var perm in permissions.Value)
            //    {

            //        (App.Current as App).KeepLogFile($"Role: {perm.Role}, User: {perm.EmailAddress?.Address}");
            //    }



            //    // Create the event in the specific calendar
            //    try
            //    {
            //        await App.GraphClient.Me.Calendars[CalendarID].Events.PostAsync(newevent);
            //    }
            //    catch (Microsoft.Graph.Models.ODataErrors.ODataError error)
            //    {
            //        MessageBox.Show($"Error adding event to calendar = {error.Message}");

            //    }
            //}

            //{
            //    // Get the events from the specified calendar
            //    var events = await App.GraphClient.Me.Calendars[CalendarID].Events.GetAsync();
            //    var ev = events.Value.ToList();
            //}

            //// Optionally, add to local collection if needed
            //// SipClientSettings.Current.Calendar.gr.Events.Add(@event);
            //SelectedDate = timeSlot.DateTime;
            //DialogResult = true;
            ////MessageBox.Show($"about to close");
            //Close();
            //MessageBox.Show($"Event created for {timeSlot.DateTime:dd MMM yyyy HH:mm}", "Event Created", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }



    // ===============================
    // OutlookHelpers: εύρεση free slots με CalendarView
    // ===============================
    public static class OutlookHelpers
    {

        // ---- Internal: CalendarView fetch (Select + Prefer: timezone) ----

        //public static async Task<(DateTime start, DateTime end)?> GetFirstAvailable(
        // GraphServiceClient graph,   // kept for signature compatibility (not used here)
        // string calendarId,          // kept for signature compatibility (TaskManager uses SipClientSettings)
        // DateTime from,
        // TimeSpan duration,          // optional: if you prefer TimeSlot length, see below
        // int daysLookAhead = 14,
        // int minLeadMinutes = 20)    // safety: do not return “now”; adjust as needed
        //{
        //    // Active days from the same source TaskManager & DateSelectorWindow use
        //    var activeDays = TaskManager.Current.GetActiveDays();                                        // [1](https://arionsoftware-my.sharepoint.com/personal/yiannis_arion_gr/Documents/Microsoft%20Copilot%20Chat%20Files/TaskManager.cs)[1](https://arionsoftware-my.sharepoint.com/personal/yiannis_arion_gr/Documents/Microsoft%20Copilot%20Chat%20Files/TaskManager.cs)

        //    // TimeSlot minutes from settings (used to compute 'end' consistently with UI)
        //    int tsMinutes = 15;
        //    int.TryParse(SipClientSettings.Current.TimeSlot, out tsMinutes);
        //    if (tsMinutes <= 0) tsMinutes = 15;
        //    var slotSpan = TimeSpan.FromMinutes(tsMinutes);                                              // [1](https://arionsoftware-my.sharepoint.com/personal/yiannis_arion_gr/Documents/Microsoft%20Copilot%20Chat%20Files/TaskManager.cs)

        //    var earliestAllowed = from.AddMinutes(minLeadMinutes);
        //    var date = from.Date;
        //    var lastDate = from.Date.AddDays(daysLookAhead);

        //    while (date <= lastDate)
        //    {
        //        // Skip closed (non-active) days exactly as the UI blackout does
        //        if (!activeDays.Contains(date.DayOfWeek))
        //        {
        //            date = date.AddDays(1);
        //            continue;
        //        }

        //        // Ask TaskManager for that day's slots (it already uses App.WorkingHours + Graph events
        //        // and enforces ConcurrentBookingLimit by populating Tasks/MaxConcurrentTask).           [1](https://arionsoftware-my.sharepoint.com/personal/yiannis_arion_gr/Documents/Microsoft%20Copilot%20Chat%20Files/TaskManager.cs)[1](https://arionsoftware-my.sharepoint.com/personal/yiannis_arion_gr/Documents/Microsoft%20Copilot%20Chat%20Files/TaskManager.cs)
        //        var slots = await TaskManager.Current.GetTimeSlots(date);

        //        // Pick the first slot after 'earliestAllowed' that still has capacity
        //        var pick = slots
        //            .OrderBy(s => s.DateTime)
        //            .FirstOrDefault(s => s.DateTime >= earliestAllowed && s.AvailableTask > 0);

        //        if (pick != null)
        //        {
        //            // Option A (align with UI & event patch logic): end = start + TimeSlot minutes
        //            var end = pick.DateTime.Add(slotSpan);

        //            // Option B (respect the 'duration' argument):
        //            // var end = pick.DateTime.Add(duration);

        //            return (pick.DateTime, end);
        //        }

        //        // No capacity today → next date
        //        date = date.AddDays(1);
        //        // After the first day, allow any hour on following days
        //        earliestAllowed = date;
        //    }

        //    return null; // nothing within lookahead
        //}

        private static async Task<List<(DateTime start, DateTime end)>> GetBusyBlocks(
         GraphServiceClient graph,
         string calendarId,
         DateTime windowStart,
         DateTime windowEnd)
        {
            var events = new List<Event>();

            var page = await graph.Me.Calendars[calendarId].CalendarView.GetAsync(cfg =>
            {
                cfg.QueryParameters.StartDateTime = windowStart.ToString("o");
                cfg.QueryParameters.EndDateTime = windowEnd.ToString("o");
                cfg.QueryParameters.Top = 1000;
                cfg.QueryParameters.Select = new[] { "start", "end", "isAllDay", "showAs" };
                // ❌ No "Prefer: outlook.timezone"
            });

            if (page?.Value != null) events.AddRange(page.Value);
            if (page?.OdataNextLink != null)
            {
                var it = PageIterator<Event, EventCollectionResponse>
                         .CreatePageIterator(graph, page, (e) => { events.Add(e); return true; });
                await it.IterateAsync();
            }

            var blocks = new List<(DateTime start, DateTime end)>();
            foreach (var ev in events)
            {
                if (ev?.Start?.DateTime == null || ev?.End?.DateTime == null) continue;

                var s = DateTime.Parse(ev.Start.DateTime, null, System.Globalization.DateTimeStyles.RoundtripKind);
                var e = DateTime.Parse(ev.End.DateTime, null, System.Globalization.DateTimeStyles.RoundtripKind);

                if (ev.IsAllDay == true) { s = s.Date; e = s.AddDays(1); }
                if (ev.ShowAs != null && ev.ShowAs.Value == FreeBusyStatus.Free) continue;

                if (e <= windowStart || s >= windowEnd) continue;
                if (s < windowStart) s = windowStart;
                if (e > windowEnd) e = windowEnd;

                blocks.Add((s, e));
            }
            return blocks.OrderBy(b => b.start).ToList();
        }

        private static async Task<int> CountBookingsInSlot(
            GraphServiceClient graph,
            string calendarId,
            DateTime start,
            DateTime end)
        {
            var page = await graph.Me.Calendars[calendarId].CalendarView.GetAsync(cfg =>
            {
                cfg.QueryParameters.StartDateTime = start.ToString("o");
                cfg.QueryParameters.EndDateTime = end.ToString("o");
                cfg.QueryParameters.Top = 1000;
            });

            return page?.Value?.Count ?? 0;
        }
        // ^ ensure these usings exist

        //public static async Task<(TimeSpan start, TimeSpan end, List<DayOfWeek> days)>           GetOutlookWorkingHours(GraphServiceClient graph)
        //{
        //    // 1) Get mailbox settings (working hours live here, NOT calendar)
        //    var mailbox = await graph.Me.MailboxSettings
        //        .GetAsync(q => q.QueryParameters.Select = new[] { "workingHours" });

        //    var wh = mailbox?.WorkingHours;
        //    if (wh == null)
        //        throw new System.Exception("Mailbox has no working hours configured.");

        //    // 2) Convert Kiota Time → TimeSpan
        //    if (!wh.StartTime.HasValue || !wh.EndTime.HasValue)
        //        throw new System.Exception("Mailbox working hours missing start or end.");

        //    var st = wh.StartTime.Value;
        //    var et = wh.EndTime.Value;

        //    TimeSpan start = new TimeSpan(st.Hour, st.Minute, st.Second);
        //    TimeSpan end = new TimeSpan(et.Hour, et.Minute, et.Second);

        //    // 3) Convert Outlook working days (Graph enum) → System.DayOfWeek
        //    List<DayOfWeek> days = new List<DayOfWeek>();

        //    if (wh.DaysOfWeek != null)
        //    {
        //        foreach (var item in wh.DaysOfWeek)
        //        {
        //            if (item?.DayOfWeek == null)
        //                continue;

        //            var graphDay = item.DayOfWeek.Value;

        //            DayOfWeek sysDay = graphDay switch
        //            {
        //                Microsoft.Graph.Models.DayOfWeek.Monday => DayOfWeek.Monday,
        //                Microsoft.Graph.Models.DayOfWeek.Tuesday => DayOfWeek.Tuesday,
        //                Microsoft.Graph.Models.DayOfWeek.Wednesday => DayOfWeek.Wednesday,
        //                Microsoft.Graph.Models.DayOfWeek.Thursday => DayOfWeek.Thursday,
        //                Microsoft.Graph.Models.DayOfWeek.Friday => DayOfWeek.Friday,
        //                Microsoft.Graph.Models.DayOfWeek.Saturday => DayOfWeek.Saturday,
        //                Microsoft.Graph.Models.DayOfWeek.Sunday => DayOfWeek.Sunday,
        //                _ => throw new System.Exception($"Unsupported day: {graphDay}")
        //            };

        //            days.Add(sysDay);
        //        }
        //    }

        //    return (start, end, days);
        //}



        public static async Task<IEnumerable<(DateTime start, DateTime end)>> GetAlternatives(GraphServiceClient graph, string calendarId, DateTime from, TimeSpan duration, int count = 5, int daysLookAhead = 14, string timeZoneWindowsId = "Europe/Athens", TimeSpan? granularity = null, (TimeSpan start, TimeSpan end)? workingHours = null)
        {
            var result = new List<(DateTime start, DateTime end)>();
            if (granularity == null) granularity = TimeSpan.FromMinutes(15);
            var windowEnd = from.Date.AddDays(daysLookAhead).AddHours(23).AddMinutes(59);

            var busy = await GetBusyBlocks(graph, calendarId, from, windowEnd);
            busy = MergeOverlaps(busy);

            var cursor = RoundUpTo(from, granularity.Value);
            while (cursor.Add(duration) <= windowEnd && result.Count < count)
            {
                if (workingHours != null)
                {
                    var wh = workingHours.Value;
                    var dayStart = cursor.Date.Add(wh.start);
                    var dayEnd = cursor.Date.Add(wh.end);
                    if (cursor < dayStart) { cursor = dayStart; continue; }
                    if (cursor.Add(duration) > dayEnd) { cursor = cursor.Date.AddDays(1).Add(wh.start); continue; }
                }

                var candidate = (start: cursor, end: cursor.Add(duration));
                if (!OverlapsAny(candidate, busy))
                {
                    result.Add(candidate);
                    cursor = cursor.Add(duration);
                }
                else
                {
                    var blocking = busy.FirstOrDefault(b => Intersects(candidate, b));
                    cursor = blocking != default ? RoundUpTo(blocking.end, granularity.Value)
                                                 : cursor.Add(granularity.Value);
                }
            }
            return result;
        }

        public static async Task<bool> IsFree(GraphServiceClient graph, string calendarId, DateTime start, DateTime end, string timeZoneWindowsId = "Europe/Athens")
        {
            var busy = await GetBusyBlocks(graph, calendarId, start.Date, end);
            busy = MergeOverlaps(busy);
            return !OverlapsAny((start, end), busy);
        }


        // ---- time/overlap helpers ----
        private static DateTime RoundUpTo(DateTime dt, TimeSpan step)
        {
            var delta = step.Ticks - (dt.Ticks % step.Ticks);
            return delta == step.Ticks ? dt : new DateTime(dt.Ticks + delta, dt.Kind);
        }
        private static List<(DateTime start, DateTime end)> MergeOverlaps(List<(DateTime start, DateTime end)> items)
        {
            if (items.Count <= 1) return items;
            items = items.OrderBy(x => x.start).ToList();
            var merged = new List<(DateTime start, DateTime end)>();
            var cur = items[0];
            for (int i = 1; i < items.Count; i++)
            {
                var next = items[i];
                if (next.start <= cur.end) cur = (cur.start, next.end > cur.end ? next.end : cur.end);
                else { merged.Add(cur); cur = next; }
            }
            merged.Add(cur);
            return merged;
        }
        private static bool OverlapsAny((DateTime start, DateTime end) a, IEnumerable<(DateTime start, DateTime end)> blocks)
            => blocks.Any(b => Intersects(a, b));
        private static bool Intersects((DateTime start, DateTime end) a, (DateTime start, DateTime end) b)
            => a.start < b.end && b.start < a.end;
    }

    // ===============================
    // CalendarOverlay: ανοίγει DateSelectorWindow στη ζητούμενη ώρα
    // ===============================
    public static class CalendarOverlay
    {
        public static void ShowPrimary(DateTime start, CallerIDEntities.CallerTask callerTask = null, CallerIDEntities.CallingPerson contact = null, CallerData callerData = null)
        {

            // ΜΟΝΟ ενημέρωση bookingCtx, ΟΧΙ popup
            var soft = Application.Current.Windows.OfType<SoftPhone>().FirstOrDefault();
            if (soft != null)
            {
                soft.bookingCtx.SetProposal(start);
                soft.UpdateAppointment(start); // end-start = duration
            }



            return;
            //// Προτιμούμε τον ctor: DateSelectorWindow(CallerTask, CallingPerson, DateTime? initialDate, CallerData)
            //var task = callerTask ?? new CallerIDEntities.CallerTask();
            //var person = contact ?? new CallerIDEntities.CallingPerson();
            //var win = new CallerIDClient.DateSelectorWindow(task, person, start, callerData);

            //win.Owner = System.Windows.Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
            //win.ShowInTaskbar = false;
            //win.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            //win.ShowDialog();
        }



        //public static void ShowAlternatives(IEnumerable<(DateTime start, DateTime end)> slots, CallerIDEntities.CallerTask callerTask = null, CallerIDEntities.CallingPerson contact = null, CallerData callerData = null)
        //{
        //    var first = slots.OrderBy(s => s.start).FirstOrDefault();
        //    if (first.start != default)
        //        ShowPrimary(first.start, callerTask, contact, callerData);
        //}
    }



    public class TimeSlot
    {

        public DateTime DateTime { get; set; }
        public List<TaskVm> Tasks { get; set; } = new List<TaskVm>();

        public int MaxConcurrentTask { get; set; }

        public int AvailableTask
        {
            get => MaxConcurrentTask - Tasks.Count;

        }

        public string Description
        {
            get
            {
                if (Tasks.Count > 0)
                {
                    return $"{DateTime.ToString("HH:mm")} - {Properties.Resource.BookingText} - {Tasks.Count}";
                }
                else
                    return $"{DateTime.ToString("HH:mm")} ";
            }
        }


        public Brush BackgroundColor =>
            AvailableTask > 0
                ? Brush.LightGreen
                : Brush.Red;

        // Property for XAML background binding
        //public Brush Color
        //{
        //    get
        //    {
        //        if (AvailableTask > 0)
        //        {
        //            return Brushes.LightGreen;
        //        }
        //        else
        //            return Brushes.Red;
        //    }
        //}

        //public Brush TextColor
        //{
        //    get
        //    {
        //        if (AvailableTask > 0)
        //        {
        //            return Brushes.Black;
        //        }
        //        else
        //            return Brushes.White;
        //    }
        //}

    }


    public class TaskVm
    {

    }




}
