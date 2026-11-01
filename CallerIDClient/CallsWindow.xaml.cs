using CallerIDEntities;
using CallerIDServer;
using SipPhones;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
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

namespace CallerIDClient
{
    /// <summary>
    /// Interaction logic for CallsWindow.xaml
    /// </summary>
    public partial class CallsWindow : Window, INotifyPropertyChanged
    {
        public CallsWindow()
        {
            InitializeComponent();

            Loaded += (_, __) =>
            {
                Left = SystemParameters.WorkArea.Right - ActualWidth;
            };

            Loaded += CallsWindow_Loaded;
            Unloaded += CallsWindow_Unloaded;

            //throw new NotImplementedException();

            Calls = App.CallsHistory.IncommingCalls;



            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }



            DataContext = this;


        }

        private void CallsWindow_Unloaded(object sender, RoutedEventArgs e)
        {
            App.CallsHistory.incomingCallChanged -= CallsHistory_incomingCallChanged;

            App.database.CallingPersonDeleted -= Database_CallingPersonDeleted;
        }

        private void Database_CallingPersonDeleted(object sender, CallingPerson e)
        {
            filterString = "";
            //Calls = App.CallsHistory.IncommingCalls;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Calls)));
        }

        private void CallsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            //CallsWithNotes_Checked(null, null);
            App.CallsHistory.incomingCallChanged += CallsHistory_incomingCallChanged;
            App.database.CallingPersonDeleted += Database_CallingPersonDeleted;
        }

        private void CallsHistory_incomingCallChanged(object sender, EventArgs e)
        {
            if ((AllCalls.IsChecked == false) && (CallsWithNotes.IsChecked == false))
            {
                Calls = App.CallsHistory.IncommingCalls;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Calls)));
            }


        }

        DateTime _FromDate;
        public DateTime FromDate
        {
            get
            {
                if (_FromDate == null || _FromDate == DateTime.MinValue)
                    _FromDate = DateTime.Now.Date + TimeSpan.FromDays(-7);
                return _FromDate;
            }
            set
            {
                _FromDate = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FromDate)));
            }
        }

        DateTime _ToDate;
        public DateTime ToDate
        {
            get
            {
                if (_ToDate == null || _ToDate == DateTime.MinValue || _ToDate != DateTime.Now.Date + TimeSpan.FromDays(1))
                {
                    _ToDate = DateTime.Now.Date + TimeSpan.FromDays(1);
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ToDate)));
                }
                return _ToDate;
            }
            set
            {
                _ToDate = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ToDate)));
            }
        }


        string filterString;

        //public List<IncommingCallEntry> IncommingCalls
        //{
        //    get
        //    {


        //        if (string.IsNullOrWhiteSpace(filterString))
        //        {
        //            return App.CallsHistory.IncommingCalls.ToList();
        //        }
        //        else
        //        {
        //            var filtered = App.CallsHistory.IncommingCalls.Where(x => FazySearch(x, filterString)).ToList();
        //            return filtered;

        //        }
        //    }

        //}

        List<IncomingCallEntry> _Calls = new List<IncomingCallEntry>();

        public List<IncomingCallEntry> Calls
        {
            get
            {
                //var filtered = _Calls.Where(x => FazySearch(x)).ToList();
                //return filtered;
                if (string.IsNullOrWhiteSpace(filterString))
                    return _Calls;
                return _Calls.Where(FazySearch).ToList();
            }
            set
            {
                _Calls = value;
            }

        }

    

        private bool FazySearch(IncomingCallEntry x)
        {
            bool passed = true;
            if (x.CallEntity.Id == 0)
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(filterString))
            {
                passed = x.SearchText?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) >= 0;
            }

            //if (!string.IsNullOrEmpty(filterString))
            //{
            //    passed =
            //        x.CallEntity?.Notes?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) >= 0
            //        || x.CallerName?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) >= 0
            //        || x.CallEntity?.CallingNumber?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) >= 0
            //        /*|| x.CallEntity?.SpeechRecognitionSummary?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) >= 0*/;
            //}
            //if (!string.IsNullOrEmpty(filterString))
            //{
            //    passed = (x.CallEntity?.Notes?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) != -1) && (x.CallEntity?.Notes?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) != null) == true;
            //    passed = passed | ((x.CallerName?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) != -1) && (x.CallerName?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) != null)) == true;
            //    passed = passed | (x.CallEntity?.CallingNumber?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) != -1) && (x.CallEntity?.CallingNumber?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) != null) == true;

            //    //passed = x.CallEntity?.Notes?.Contains(filterString) == true;
            //    //passed = passed | x.CallerName?.Contains(filterString) == true;

            //}
            if (x.CallEntity?.CallDate != null)
            {
                passed = passed & x.CallEntity.CallDate > FromDate;

                passed = passed & x.CallEntity.CallDate < ToDate.AddDays(1);

            }

            //if (!string.IsNullOrEmpty(filterString))
            //{
            //    passed = (x.CallEntity?.Notes?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) != -1) == true;

            //    if (x.CallerName?.IndexOf(filterString, StringComparison.OrdinalIgnoreCase) != -1)
            //    {
            //        passed = true;
            //    }
            //}

            return passed;
        }



        private void Grid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {

                if (SelectedCall == null)
                    return;



                softPhoneWindow = new CallerIDClient.SoftPhone() { Caller = SelectedCall.CallerId, IncommingCall = SelectedCall };
                //softPhoneWindow.Owner = this;
                softPhoneWindow.Topmost = true;
                softPhoneWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                softPhoneWindow.Show();




                //IncommingCallEntry incommingCall = (sender as FrameworkElement).DataContext as IncommingCallEntry;
                //if (incommingCall != null)
                //{
                //    if ((Application.Current as App).SIPPhone.SIPClient.IsCallActive || (Application.Current as App).SIPPhone.SIPClient.IsOnHold)
                //    {
                //        if ((Application.Current as App).SIPPhone.SIPClient.CallingNumber == incommingCall.CallerId)
                //        {
                //            if ((Application.Current as App).SIPPhone.SIPClient.IsCallActive)
                //                (Application.Current as App).SIPPhone.SIPClient.HangUp();
                //            else
                //                (Application.Current as App).SIPPhone.SIPClient.Cancel();
                //        }
                //        return;
                //    }
                //    if ((Application.Current as App).SIPPhone.SIPClient.CallingNumber == incommingCall.CallerId)
                //    {
                //        if ((Application.Current as App).SIPPhone.SIPClient.IsCallActive)
                //            (Application.Current as App).SIPPhone.SIPClient.HangUp();
                //        else
                //            (Application.Current as App).SIPPhone.SIPClient.Cancel();
                //    }
                //    else
                //        (Application.Current as App).SIPPhone.SIPClient.Call(incommingCall.CallerId);

                //    //(Application.Current as App).SIPPhone.SIPClient
                //}
            }

        }
        public IncomingCallEntry SelectedCall { get; set; }

        //
        //public event PropertyChangedEventHandler PropertyChanged;

        private void MenuItem_Notes(object sender, RoutedEventArgs e)
        {
            IncomingCallEntry incomingCall = (sender as FrameworkElement).DataContext as IncomingCallEntry;
            if (incomingCall == null)
                return;

            var app = (Application.Current as App);

            var phone = app.SIPPhone;

            ICall activeCall = app.CurrentSoftPhone?.SipCall ?? app.CurrentSoftPhone?.currCall;



            if (activeCall != null)
            {
                // Is this active call from the clicked caller?
                if (activeCall.CallNumber == incomingCall.CallerId)
                {
                    // ✅ If call is in talking state → hang up
                    if (app.CurrentSoftPhone?.CallIsActive == true)
                    {
                        phone.Hangup(activeCall);
                    }
                    else
                    {
                        // ✅ "Cancel" ringing call → 487 request terminated
                        phone.Cancel(activeCall);
                    }

                    return;
                }
            }



            // ✅ CASE 2: No active call OR different number → Make outgoing call
            string number = incomingCall.CallerId;
            string uri = $"sip:{number}@{SipClientSettings.Current.SipServer}";

            var softPhoneDial = new SoftPhone()
            {
                Caller = number
            };

            softPhoneDial.Show();
            softPhoneDial.Call(uri);






        }



        public event PropertyChangedEventHandler PropertyChanged;

        private void AllCalls_Click(object sender, RoutedEventArgs e)
        {

            if (App.database != null)
            {
                var allCalls = (from Call in App.database.CallSet select Call).ToList();
                if (allCalls != null)
                {
                    App.CallsHistory.IncommingCalls.Clear();
                    foreach (var call in allCalls)
                    {
                        IncomingCallEntry callIn = new IncomingCallEntry() 
                        { 
                            CallerId = call.CallingNumber, 
                            CallerName = call.CallingPerson.Name, 
                            CallingTimestab = call.CallDate.ToString(), 
                            CallEntity = call, 
                            CallID = call.CallUID, 
                            UserName = call.User?.UserName 
                        };

                        callEntries[call].SearchText = $"{call.CallingNumber} " + $"{call.CallingPerson?.Name} " + $"{call.Notes} " + $"{call.SpeechRecognitionSummary} " + $"{call.User?.UserName}";

                        callIn.GetCallerData(Dispatcher);
                        App.CallsHistory.IncommingCalls.Insert(0, callIn);
                    }
                }
            }
        }

        private void AllCalls_Unchecked(object sender, RoutedEventArgs e)
        {
            filterString = "";
            Calls = App.CallsHistory.IncommingCalls;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Calls)));
        }

        static Dictionary<Call, IncomingCallEntry> callEntries = new Dictionary<Call, IncomingCallEntry>();

        static IncomingCallEntry GetIncommingCallEntryFor(Call call)
        {
            if (call != null)
            {
                if (!callEntries.ContainsKey(call))
                {

                    callEntries[call] = new IncomingCallEntry()
                    {
                        CallerId = call.CallingNumber,
                        CallerName = call.CallingPerson?.Name,
                        CallingTimestab = call.CallDate.ToString(),
                        CallEntity = call,
                        CallID = call.CallUID,
                        CallsCount = call.CallingPerson?.Calls.Count,
                        UserName = call.User?.UserName
                    };

                    callEntries[call].SearchText = $"{call.CallingNumber} " + $"{call.CallingPerson?.Name} " + $"{call.Notes} " + $"{call.SpeechRecognitionSummary} " + $"{call.User?.UserName}";


                    //callEntries[call].GetCallerData(App.Current.Dispatcher);

                }
                return callEntries[call];


            }

            return null;
        }



        private void AllCalls_Checked(object sender, RoutedEventArgs e)
        {

            if (App.database != null)
            {
                //Calls = (from call in App.database.CallSet select call).OrderByDescending(x => x.CallDate).ToList().Select(call => GetIncommingCallEntryFor(call)).ToList();
                var rawCalls = App.database.CallSet
                                .OrderByDescending(x => x.CallDate)
                                .Take(1000)
                                .ToList();

                Calls = rawCalls
                                .Select(call => GetIncommingCallEntryFor(call))
                                .ToList();

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Calls)));
            }
        }




        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            filterString = SearchField.Text;
            if (filterString.Length < 3 && filterString.Length > 0)
                return;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Calls)));

        }
        SoftPhone softPhoneWindow;
        private void MenuItem_Contact(object sender, RoutedEventArgs e)
        {



            if (SelectedCall == null)
                return;

            if (string.IsNullOrEmpty(SelectedCall.CallerName) || SelectedCall.CallerName.ToLower() == "unknown".ToLower())
            {
                Application.Current.MainWindow = new SoftPhone() { Caller = SelectedCall.CallerId, IncommingCall = SelectedCall };

                Application.Current.MainWindow.Owner = this;

                Application.Current.MainWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;

                Application.Current.MainWindow.Show();
            }
            else
            {
                if (DateTime.Parse(SelectedCall.CallingTimestab).Date == DateTime.Now.Date)
                {
                    CallingPerson currentCaller = (from PhoneNumber in App.database.PhoneNumberSet
                                                   where PhoneNumber.Number == SelectedCall.CallerId
                                                   select PhoneNumber.CallingPerson).FirstOrDefault();

                    NotesDialog notesDlg = new NotesDialog(null, currentCaller, null);
                    notesDlg.Owner = this;
                    if (!string.IsNullOrEmpty(SelectedCall.CallEntity.Notes))
                    {
                        notesDlg.callComments = SelectedCall.CallEntity.Notes;
                    }
                    var result = notesDlg.ShowDialog();
                    if (result == true)
                    {

                        currentCaller = (from PhoneNumber in App.database.PhoneNumberSet
                                         where PhoneNumber.Number == SelectedCall.CallerId
                                         select PhoneNumber.CallingPerson).FirstOrDefault();
                        CallerIDEntities.Call call = SelectedCall.CallEntity;
                        //if (!currentCaller.Calls.Contains(call))
                        //{
                        call.Notes = notesDlg.callComments;
                        call.User = (App.Current as App).CurrentUser;
                        currentCaller.Calls.Add(call);
                        App.database.SaveChanges();
                        //}


                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Calls)));
                    }
                }
            }



        }



        private void CallsWithNotes_Unchecked(object sender, RoutedEventArgs e)
        {
            filterString = "";
            Calls = App.CallsHistory.IncommingCalls;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Calls)));
        }

        private void CallsWithNotes_Checked(object sender, RoutedEventArgs e)
        {
            callEntries.Clear();
            Calls = (from call in App.database.CallSet
                     where call.CallDate > FromDate && call.CallDate < ToDate
                     select call).OrderByDescending(x => x.CallDate).ToList().Select(call => GetIncommingCallEntryFor(call)).Where(x => !string.IsNullOrWhiteSpace(x.Notes)).ToList();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Calls)));
        }
    }
}
