using CallerIDClient.Properties;
using CallerIDEntities;
using Newtonsoft.Json.Linq;
using SipPhones;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Entity.Migrations;
using System.Data.SqlClient;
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

namespace CallerIDClient.Views
{
    /// <summary>
    /// Interaction logic for OutcomeCallSoftPhone.xaml
    /// </summary>
    /// <MetaDataID>{45cf7e76-f706-4261-9a01-2d9f5d50254e}</MetaDataID>
    public partial class OutcomeCallSoftPhone : Window, System.ComponentModel.INotifyPropertyChanged
    {
        public OutcomeCallSoftPhone()
        {
            InitializeComponent();
            //OpenDatabase();
            DataContext = this;
            if (SipClientSettings.Current.PositionX > 0)
            {
                Left = SipClientSettings.Current.PositionX;
                Top = SipClientSettings.Current.PositionY;
                WindowStartupLocation = WindowStartupLocation.Manual;
            }
            else
            {

                Left = 100;
                Top = 100;

                SipClientSettings.Current.PositionX = (int)Left;
                SipClientSettings.Current.PositionY = (int)Top;

                WindowStartupLocation = WindowStartupLocation.CenterScreen;


            }
            //string tt = ConnectionString;
            //if (App.database != null)
            //{

            //    CustomersList.ItemsSource = (from callerPerson in App.database.CallingPersonSet

            //                                 select callerPerson.Name).ToList();
            //}


        }

        private async void AnswerBtn_Click(object sender, RoutedEventArgs e)
        {
            AnswerVisibility = Visibility.Collapsed;
            EndOfCallVisibility = Visibility.Visible;
            if (IncommingCall != null)
                IncommingCall.Αnswered = true;
            //await (Application.Current as App).SIPPhone.Answer(null);
            (Application.Current as App).SIPPhone.Answer((Application.Current as App)._activeCall);
        }


        public event PropertyChangedEventHandler PropertyChanged;
        CallingPerson CurrentCaller = null;

        List<string> clients
        { get; set; }

        string _CallerName;
        public string CallerName
        {
            get
            {
                if (string.IsNullOrEmpty(_CallerName))
                {
                    if (App.database != null)
                    {
                        _CallerName = (from PhoneNumber in App.database.PhoneNumberSet
                                       where PhoneNumber.Number == Caller
                                       select PhoneNumber.CallingPerson.Name).FirstOrDefault();
                        //CurrentCaller = (from PhoneNumber in App.database.PhoneNumberSet
                        //                 where PhoneNumber.Number == Caller
                        //                 select PhoneNumber.CallingPerson).FirstOrDefault();
                    }

                }
                return _CallerName;

            }

            set
            {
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
                    App.database.CallingPersonSet.Add(CurrentCaller);
                    App.database.SaveChanges();
                    CallerIDEntities.Call call = this.IncommingCall.CallEntity;
                    call.CallingPerson = CurrentCaller;
                    call.RefreshCallingPerson();
                }
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerName)));

            }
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
                _Caller = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Caller)));


            }
        }

        public IncomingCallEntry IncommingCall;


        Visibility _AnswerVisibility = Visibility.Visible;
        public Visibility AnswerVisibility
        {
            get => _AnswerVisibility;

            set
            {
                _AnswerVisibility = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AnswerVisibility)));
            }
        }

        Visibility _EndOfCallVisibility = Visibility.Collapsed;
        private double PositionX;

        public double PositionY { get; private set; }

        public Visibility EndOfCallVisibility
        {
            get => _EndOfCallVisibility;

            set
            {
                _EndOfCallVisibility = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EndOfCallVisibility)));
            }
        }

        private ObservableCollection<CallViewModel> _ListOfCalls = null;
        public ObservableCollection<CallViewModel> ListOfCalls
        {
            get
            {
                if (_ListOfCalls == null)
                {
                    if (App.database != null)
                    {
                        CurrentCaller = (from PhoneNumber in App.database.PhoneNumberSet
                                         where PhoneNumber.Number == Caller
                                         select PhoneNumber.CallingPerson).FirstOrDefault();
                        if (CurrentCaller != null)
                        {
                            _ListOfCalls = new ObservableCollection<CallViewModel>(CurrentCaller.Calls.ToList().OrderByDescending(x => x.CallDate).Select(x => new CallViewModel(x)));
                        }
                    }
                }
                return _ListOfCalls;
            }
            set
            {
            }

        } //= new ObservableCollection<Call>() { new Call() { CallingNumber = "4122858" }, new Call() };


        private void EndOfCallBtn_Click(object sender, RoutedEventArgs e)
        {
            AnswerVisibility = Visibility.Collapsed;
            EndOfCallVisibility = Visibility.Collapsed;
            (Application.Current as App).SIPPhone.Hangup(null);
        }


        protected override void OnLocationChanged(EventArgs e)
        {
            PositionX = Left;
            PositionY = Top;
            base.OnLocationChanged(e);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            SipClientSettings.Current.PositionX = (int)PositionX;
            SipClientSettings.Current.PositionY = (int)PositionY;
            base.OnClosing(e);
            (Application.Current as App).SIPPhone.Reject(null);

        }

        private void OpenDatabase()
        {
            connection.ConnectionString = ConnectionString;
            connection.Open();

        }

        System.Data.SqlClient.SqlConnection connection = new System.Data.SqlClient.SqlConnection();
        private void ListBox_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {


        }



        private void MenuItem_Edit(object sender, RoutedEventArgs e)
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
                MessageBox.Show("Cannot edit other's day notes");
                return;
            }
            string Comment = SelectedCall.Notes;
            NotesDialog notesDlg = new NotesDialog(null, CurrentCaller, null) { WithCall = this.IncommingCall?.Αnswered };


            MessageBox.Show("i am out from here");

            notesDlg.callComments = Comment;
            notesDlg.Owner = this;
            var result = notesDlg.ShowDialog();
            if (result == true)
            {
                SelectedCall.Notes = notesDlg.callComments;
                App.database.CallSet.AddOrUpdate(SelectedCall.Call);
                App.database.SaveChanges();

            }

        }

        public CallViewModel SelectedCall { get; set; }

        private void MenuItem_New(object sender, RoutedEventArgs e)
        {

            //MessageBox.Show("a");
            if (CurrentCaller == null)
            {
                CurrentCaller = (from PhoneNumber in App.database.PhoneNumberSet
                                 where PhoneNumber.Number == Caller
                                 select PhoneNumber.CallingPerson).FirstOrDefault();
            }
            NotesDialog notesDlg = new NotesDialog(null, CurrentCaller, null) { WithCall = this.IncommingCall?.Αnswered };
            //MessageBox.Show("b");
            notesDlg.Owner = this;
            var result = notesDlg.ShowDialog();


            if (result == true)
            {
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
                        call = new Call();
                        call.Notes = notesDlg.callComments;
                        call.User = (App.Current as App).CurrentUser;
                        call.CallingPerson = CurrentCaller;
                        call.CallUID = Guid.NewGuid().ToString();
                        call.CallingNumber = CallerIDClient.Properties.Resource.CallTypeOutgoing + "_" + CurrentCaller.PhoneNumbers.First().Number;

                        if (!CurrentCaller.PhoneNumbers.Any(x => x.Number == call.CallingNumber))
                        {
                            PhoneNumber phoneNumber = new PhoneNumber();
                            phoneNumber.Number = call.CallingNumber;
                            phoneNumber.CallingPerson = CurrentCaller;
                            App.database.PhoneNumberSet.AddOrUpdate(phoneNumber);
                        }


                        call.CallDate = DateTime.Now;
                        CurrentCaller.Calls.Add(call);

                        App.database.SaveChanges();
                        _ListOfCalls = null;

                    }

                }
                else
                {
                    //call = new Call();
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

                    //call.CallDate = DateTime.Now;
                    CurrentCaller.Calls.Add(call);

                    App.database.SaveChanges();
                    _ListOfCalls = null;
                }

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListOfCalls)));
            }
        }

        private void MenuItem_Delete(object sender, RoutedEventArgs e)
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

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            CallingPerson person = CurrentCaller;

            if (person != null)
            {
                App.database.DeleteCallingPerson(person);



                deletedAccount = true;

                this.Close();
            }
        }

        private void SearchBtn_Click(object sender, RoutedEventArgs e)
        {
            if (CallerName.Length > 0)
            {
                ContactList contacts = new ContactList();
                contacts.ContactName = CallerName;
                contacts.Owner = this;
                if (contacts.ShowDialog() == true)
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

        private void Grid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                MenuItem_New(sender, e);
            }
        }

        //protected override void OnClosing(EventArgs e)
        //{
        //    //position 
        //    SipClientSettings.Current.PositionX = PositionX;
        //    base.OnClosed(e);
        //}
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
            get => Call.User?.UserName;


        }

        public string CallingNumber
        {
            get => Call.CallingNumber; set
            {
                Call.CallingNumber = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallingNumber)));
            }
        }


        public string Notes
        {
            get => Call.Notes; set
            {
                Call.Notes = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Notes)));
            }
        }


        public string CallDateText
        {
            get
            {
                return CallDate.ToString();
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
