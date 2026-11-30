using CallerIDEntities;
using CallerIDExtensions;

using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Application = Microsoft.Maui.Controls.Application;
using Microsoft.Maui.Controls;
using System.Windows.Input;

namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for CalendarEvents.xaml
    /// </summary>
    public partial class CalendarEvents : ContentPage
    {
        public CalendarEvents(CallerData callerData, CallingPerson contact)
        {
            InitializeComponent();
            CallerData = callerData;
            Contact = contact;

            BindingContext = this;

            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }




        }




        private List<CalendarEvent> _Events = new List<CalendarEvent>();

        public event PropertyChangedEventHandler PropertyChanged;

        public List<CalendarEvent> Events
        {
            get => _Events;

            set
            {
                _Events = value;
                if (_Events != null)
                {
                    foreach (var calendarEvent in _Events)
                    {
                        calendarEvent.CalendareventsWindow = this;
                    }

                }

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Events)));
            }
        }

        public CallerData CallerData { get; }
        public CallingPerson Contact { get; }

        //private void EventsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        //{
        //    CalendarEvent calendarEvent = EventsList.SelectedItem as CalendarEvent;
        //    if (calendarEvent != null)
        //    {

        //        DateSelectorWindow dateSelector = new DateSelectorWindow(calendarEvent, CallerData, Contact);
        //        //dateSelector.ShowInTaskbar = false;
        //        //dateSelector.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        //        //dateSelector.Owner = this;
        //        dateSelector.ShowDialog();


        //    }
        //}

        private async void EventsList_SelectionChanged(    object sender,    SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is CalendarEvent calendarEvent)
            {
                await Navigation.PushModalAsync(
                    new DateSelectorWindow(calendarEvent, CallerData, Contact));
            }
        }
        public string calendarId;
        internal async Task Delete(CalendarEvent calendarEvent)
        {

            try
            {
                if (App.CallerIDPlugin != null)
                {
                    if (!string.IsNullOrWhiteSpace(calendarEvent.EventID))
                    {
                        if (await App.CallerIDPlugin.DeleteEvent(int.Parse(calendarEvent.EventID)))
                        {
                            await App.GraphClient.Me.Calendars[calendarId].Events[calendarEvent._event.Id].DeleteAsync();
                            _Events.Remove(calendarEvent);
                            Events = _Events.ToList();
                        }
                    }
                }
                else
                {
                    await App.GraphClient.Me.Calendars[calendarId].Events[calendarEvent._event.Id].DeleteAsync();
                    _Events.Remove(calendarEvent);
                    Events = _Events.ToList();
                }
            }
            catch (Exception error)
            {

                //MessageBox.Show(error.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                await DisplayAlert("Error", error.Message, "OK");
            }




        }
        internal async Task Open(CalendarEvent calendarEvent)
        {
            if (calendarEvent != null)
            {
                await Application.Current.MainPage.Navigation
                    .PushModalAsync(
                        new DateSelectorWindow(
                            calendarEvent,
                            CallerData,
                            Contact));
            }
        }
        //internal void Open(CalendarEvent calendarEvent)
        //{
        //    if (calendarEvent != null)
        //    {
        //        DateSelectorWindow dateSelector = new DateSelectorWindow(calendarEvent, CallerData, Contact);
        //        //dateSelector.ShowInTaskbar = false;
        //        //dateSelector.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        //        //dateSelector.Owner = this;
        //        dateSelector.ShowDialog();
        //    }


        //}
    }
    public class CalendarEvent : INotifyPropertyChanged
    {
        internal Microsoft.Graph.Models.Event _event;

        public CalendarEvent(Microsoft.Graph.Models.Event calendarEvent)
        {
            _event = calendarEvent;
            Title = calendarEvent.Subject;
            Start = _event.Start.ToDateTime().ToLocalTime().ToString("dd/MM/yyyy HH:mm");
            string taskID = "";
            string evetnID = null;
            if (calendarEvent.Body?.Content != null)
            {
                var doc = new HtmlAgilityPack.HtmlDocument();
                doc.LoadHtml(calendarEvent.Body.Content);


                var ptags = doc.DocumentNode.DescendantNodes().Where(x => x.Name == "p" && x.Attributes.Any(y => y.Name == "id" && y.Value?.IndexOf("TaskID") == 0)).ToArray();

                if (ptags.Length > 0)
                {
                    taskID = ptags[0].InnerText;
                    evetnID = ptags[0].Attributes.Where(x => x.Name == "id").FirstOrDefault().Value.Replace("TaskID", "");
                }




            }

            Identity = taskID;
            EventID = evetnID;

            var sdsd = _event.Extensions;
            //Start = calendarEvent.Start;


            Description = taskID + " : " + Start;

            OpenCommand = new DelegateCommand
            {
                CanExecuteFunc = () => true,
                CommandAction = async (object param) =>
                {
                    await CalendareventsWindow?.Open(this);

                }
            };
            DeleteCommand = new DelegateCommand
            {
                CanExecuteFunc = () => true,
                CommandAction = async (object param) =>
                {
                    await CalendareventsWindow?.Delete(this);
                }
            };
        }

        public ICommand OpenCommand { get; }
        public ICommand DeleteCommand { get; }


        public string Title { get; set; }
        public string Start { get; set; }
        public DateTime End { get; set; }
        public string Identity { get; }
        public string EventID { get; }
        public string Description { get; set; }
        public CalendarEvents CalendareventsWindow { get; internal set; }

        public event PropertyChangedEventHandler PropertyChanged;

        public void UpdateUI()
        {
            Description = Identity + " : " + Start;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Start)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Identity)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Description)));



        }

    }

}
