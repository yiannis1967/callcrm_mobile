using CallerIDEntities;
using SipPhones;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Maui.Dispatching;




namespace CallCRM_Maui
{
    /// <MetaDataID>{3384cb36-bc3e-4703-a391-d269785e8ed7}</MetaDataID>
    public class CallsHistory
    {
        List<IncomingCallEntry> _IncommingCalls = new List<IncomingCallEntry>();

        public void Add(IncomingCallEntry incommingCall)
        {
            _IncommingCalls.Add(incommingCall);
            incomingCallChanged?.Invoke(null, EventArgs.Empty);
        }

        public void Remove(IncomingCallEntry incommingCall)
        {
            _IncommingCalls.Remove(incommingCall);
            incomingCallChanged?.Invoke(null, EventArgs.Empty);
        }

        internal void Insert(int index, IncomingCallEntry incomingCall)
        {
            _IncommingCalls.Insert(index, incomingCall);
            incomingCallChanged?.Invoke(null, EventArgs.Empty);

        }
        public event EventHandler incomingCallChanged;
        public List<IncomingCallEntry> IncommingCalls
        {
            get
            {
                return _IncommingCalls.ToList();
            }
        }
    }



    /// <MetaDataID>{a42a21be-24cd-46f2-a3e6-816d9adba78e}</MetaDataID>
    public class IncomingCallEntry : System.ComponentModel.INotifyPropertyChanged
    {

        public string CallAttemptID { get; set; }

        public string CallerId { get; set; }
        public string CallerName { get; set; }

        public string CallingTimestab { get; set; }
        public string CallDateFormatted => CallEntity?.CallDate.ToString("d/M/yyyy HH.mm") ?? "";

        public string CallID { get; set; }

        public string UserName { get; set; }
        public string DisplayUserName => UserName?.Split('@')[0] ?? "";
        public string SearchText { get; set; }

        public string DurationFormatted
        {
            get
            {
                int sec = CallEntity?.totalDurationSec ?? 0;

                if (sec <= 0)
                    return "";

                return TimeSpan.FromSeconds(sec).ToString(@"mm\:ss");
            }
        }


        public string Tone => CallEntity?.Tome ?? "";

        bool _Αnswered;

        public string CombinedNotesSummary
        {
            get
            {
                string notes = NotesFormatted?.Trim();
                string summary = Summary?.Trim();

                if (string.IsNullOrWhiteSpace(notes))
                    return summary ?? "";

                if (string.IsNullOrWhiteSpace(summary))
                    return notes;

                return $"{notes} | {summary}";
            }
        }
        public string Notes
        {
            get
            {
                return CallEntity?.Notes;
            }
        }

        public string NotesFormatted
        {
            get
            {
                return (CallEntity?.Notes ?? "")
                    .Replace("\r\n", " -- ")
                    .Replace("\n", " -- ")
                    .Replace("\r", " -- ");
            }
        }

        public string Summary
        {
            get
            {
                return CallEntity?.SpeechRecognitionSummary;
            }
        }

        int _CallsCount;
        public int? CallsCount
        {
            get => _CallsCount;
            set
            {
                if (value == null)
                    _CallsCount = 0;
                else
                    _CallsCount = value.Value;

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallsCount)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasCalledBeforeVisibility)));
            }
        }
        public IncomingCallEntry()
        {

        }

        public IncomingCallEntry(PhoneNumber phoneNumber)
        {

            Caller = phoneNumber.CallingPerson;


            if (Caller != null)
            {
                Caller.PropertyChanged += CurrentCaller_PropertyChanged;
                this.CallerName = Caller.Name;

                CallsCount = Caller.Calls.Where(x => !string.IsNullOrEmpty(x.Notes)).Count();

            }
            else
                this.CallerName = Properties.Resource.UnknownCaller;

            if (CallEntity != null)
                CallEntity.PropertyChanged += CallEntity_PropertyChanged;


        }

        public event PropertyChangedEventHandler PropertyChanged;

        public bool Αnswered
        {
            get
            {
                _Αnswered = CallEntity?.Answered ?? false;
                return _Αnswered;
            }
            set
            {
                if (Αnswered != value)
                {
                    _Αnswered = value;

                    CallerIDServerProxy.SendCallData(CallerId);// "6937223803");

                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ΑnsweredImageVisibility)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IncommingImageVisibility)));
                }

            }
        }


        public bool HasCalledBeforeVisibility
        {
            get
            {
                if (CallsCount > 0)
                    return true;
                else
                    return false;
            }
        }

        public bool ΑnsweredImageVisibility
        {
            get
            {
                if (Αnswered)
                    return true;
                else
                    return false;
            }
        }

        public bool IncommingImageVisibility
        {
            get
            {
                if (!Αnswered)
                    return true;
                else
                    return false;
            }
        }

        public Call CallEntity { get; internal set; }


        CallingPerson Caller { get; set; }
        public ICall Call { get; internal set; }

        internal async void GetCallerData(IDispatcher dispatcher)
        {

            try
            {

                if (App.database != null && Caller == null)
                {

                    Caller = (from PhoneNumber in App.database.PhoneNumberSet
                              where PhoneNumber.Number == CallerId
                              select PhoneNumber.CallingPerson).FirstOrDefault();


                    if (Caller != null)
                    {
                        Caller.PropertyChanged += CurrentCaller_PropertyChanged;
                        this.CallerName = Caller.Name;

                        CallsCount = Caller.Calls.Where(x => !string.IsNullOrEmpty(x.Notes)).Count();

                    }
                    else
                        this.CallerName = Properties.Resource.UnknownCaller;

                    if (CallEntity != null)
                        CallEntity.PropertyChanged += CallEntity_PropertyChanged;
                }
                dispatcher.Dispatch((() =>
                {
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerName)));
                }));

                //string callerData = await CallerIDServerProxy.GetCallData(CallerId);// "6937223803");
                //var clientDataDoc = System.Xml.Linq.XDocument.Parse(callerData);
                //if (clientDataDoc.Root.Element("Client") != null)
                //{
                //    this.CallerName = clientDataDoc.Root.Element("Client").Attribute("ClientName")?.Value;
                //    dispatcher.BeginInvoke(new Action(() =>
                //    {
                //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerName)));
                //    }));
                //}


            }
            catch (Exception erroe)
            {


            }
        }

        private void CallEntity_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {

            if (CallEntity?.CallingPerson != null && this.Caller != CallEntity?.CallingPerson)
            {
                if (Caller != null)
                    Caller.PropertyChanged -= CurrentCaller_PropertyChanged;

                this.Caller = CallEntity?.CallingPerson;
                if (Caller != null)
                {
                    Caller.PropertyChanged += CurrentCaller_PropertyChanged;
                    this.CallerName = Caller.Name;
                }

            }
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerName)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Notes)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Summary)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CombinedNotesSummary)));

        }

        private void CurrentCaller_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            this.CallerName = (sender as CallingPerson).Name;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerName)));

        }
    }
}
