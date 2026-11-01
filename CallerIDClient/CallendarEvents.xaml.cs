using CallerIDEntities;
using CallerIDExtensions;
using Microsoft.Build.Utilities;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Xml.Linq;

namespace CallerIDClient
{
    /// <summary>
    /// Interaction logic for CalendarEvents.xaml
    /// </summary>
    public partial class CalendarEvents : Window, INotifyPropertyChanged
    {
        public CalendarEvents(CallerData callerData, CallingPerson contact)
        {
            CallerData = callerData;
            Contact = contact;




            DataContext = this;
            InitializeComponent();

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

        private void EventsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            CalendarEvent calendarEvent = EventsList.SelectedItem as CalendarEvent;
            if (calendarEvent != null)
            {

                DateSelectorWindow dateSelector = new DateSelectorWindow(calendarEvent, CallerData, Contact);
                dateSelector.ShowInTaskbar = false;
                dateSelector.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dateSelector.Owner = this;
                dateSelector.ShowDialog();


            }
        }

        public string calendarId;
        internal async void Delete(CalendarEvent calendarEvent)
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

                MessageBox.Show(error.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }




        }

        internal void Open(CalendarEvent calendarEvent)
        {
            if (calendarEvent != null)
            {
                DateSelectorWindow dateSelector = new DateSelectorWindow(calendarEvent, CallerData, Contact);
                dateSelector.ShowInTaskbar = false;
                dateSelector.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dateSelector.Owner = this;
                dateSelector.ShowDialog();
            }


        }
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
                    CalendareventsWindow?.Open(this);

                }
            };
            DeleteCommand = new DelegateCommand
            {
                CanExecuteFunc = () => true,
                CommandAction = async (object param) =>
                {
                    CalendareventsWindow?.Delete(this);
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
