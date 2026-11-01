using PJSipPhone;
using SipPhones;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SipPhone
{
    /// <MetaDataID>{85e6b839-c9ce-4b84-b276-4cb362cb227c}</MetaDataID>
    public class SIPPhone : SipPhones.IShipPhone
    {
        private const int SIP_CLIENT_COUNT = 2;                             // The number of SIP clients (simultaneous calls) that the UI can handle.
        private const int ZINDEX_TOP = 10;
        private const int REGISTRATION_EXPIRY = 180;

        SipPhone.SIPTransportManager SipTransportManager;
        public SipPhone.SIPClient SIPClient;
        string SipUsername;
        string SipPassword;
        string SipServer;
        string SipFromName;
        int AudioOutDeviceIndex;
        private SIPRegistrationUserAgent _sipRegistrationClient;

        public SIPPhone(string sipUsername, string sipPassword, string sipServer, string sipFromName, string v, int audioOutDeviceIndex)
        {
            SipUsername = sipUsername;
            SipPassword = sipPassword;
            SipServer = sipServer;
            SipFromName = sipFromName;
            AudioOutDeviceIndex = audioOutDeviceIndex;

            SipTransportManager = new SipPhone.SIPTransportManager();
        }

        event Func<ICall, bool> IShipPhone.IncomingCall
        {
            add
            {
                throw new NotImplementedException();
            }

            remove
            {
                throw new NotImplementedException();
            }
        }

        event Func<ICall, bool> IShipPhone.EndOfCall
        {
            add
            {
                throw new NotImplementedException();
            }

            remove
            {
                throw new NotImplementedException();
            }
        }

        public async Task Start()
        {


            await SipTransportManager.InitialiseSIP();
            SIPClient = new SipPhone.SIPClient(SipUsername, SipPassword, SipServer, SipFromName, AudioOutDeviceIndex, SipTransportManager.SIPTransport);

            SIPClient.CallEnded += SIPClient_CallEnded;

            SipTransportManager.IncomingCall += SipTransportManager_IncomingCall;

            SIPClient.CallAnswer += SIPClient_CallAnswer;

            SIPClient.StatusMessage += SIPClient_StatusMessage;


            if (_sipRegistrationClient != null)
            {
                _sipRegistrationClient.RegistrationSuccessful -= _sipRegistrationClient_RegistrationSuccessful;
                _sipRegistrationClient.RegistrationTemporaryFailure -= _sipRegistrationClient_RegistrationTemporaryFailure;

            }
            _sipRegistrationClient = new SIPRegistrationUserAgent(
             SipTransportManager.SIPTransport,
             SipUsername, SipPassword, SipServer,
             REGISTRATION_EXPIRY);


            _sipRegistrationClient.RegistrationSuccessful += _sipRegistrationClient_RegistrationSuccessful;
            _sipRegistrationClient.RegistrationTemporaryFailure += _sipRegistrationClient_RegistrationTemporaryFailure;

            _sipRegistrationClient.Start();
        }

        private void _sipRegistrationClient_RegistrationTemporaryFailure(SIPURI arg1, string arg2)
        {

        }
        public event Action<SIPURI> SipPhoneStartedSuccessful;
        private void _sipRegistrationClient_RegistrationSuccessful(SIPURI obj)
        {
            SipPhoneStartedSuccessful?.Invoke(obj);
        }

        private void SIPClient_StatusMessage(SIPClient arg1, string arg2)
        {
            if (string.IsNullOrWhiteSpace(arg2))
                return;
            //throw new NotImplementedException();
        }

        private void SIPClient_CallAnswer(SIPClient obj)
        {
            throw new NotImplementedException();
        }

        bool CallRinging;
        Task CallRingingTask;

        public bool IsCallActive => SIPClient.IsCallActive;

        public bool IsOnHold => SIPClient.IsOnHold;

        public string CallingNumber => SIPClient.CallingNumber;

        public bool Online => false;

        void StartCallRinging()
        {
            CallRingingTask = Task.Run(() =>
              {
                  CallRinging = true;
                  while (CallRinging)
                  {

                      System.Windows.Media.MediaPlayer mediaPlayer = new System.Windows.Media.MediaPlayer();
                      string dir = AppDomain.CurrentDomain.BaseDirectory;
                      string fileName = @"\Ringtone.mp3";
                      mediaPlayer.Open(new Uri(dir + fileName));
                      mediaPlayer.Play();
                      //System.Media.SoundPlayer player = new System.Media.SoundPlayer();
                      //player.SoundLocation = @"f:\telephone-ring-01a.mp3";
                      //player.PlaySync();


                      System.Threading.Thread.Sleep(2000);
                  }
              });
        }

        /// <MetaDataID>{8cd13637-ae93-4478-86ca-ea4b12f4a278}</MetaDataID>
        public void HangUp()
        {
            SIPClient?.Hangup();
            StopCallRinging();

        }

        public void Reject(ICall call)
        {
            SIPClient?.Reject();
            StopCallRinging();
        }
        void StopCallRinging()

        {
            CallRinging = false;
            if (CallRingingTask != null && CallRingingTask.Status == TaskStatus.Running)
                CallRingingTask.Wait();
        }

        public event Func<ICall, bool> IncomingCall;
        public event Func<ICall, bool> EndOfCall;
        public event Func<ICall, bool> CallAnswered;

        private void SIPClient_CallEnded(SIPClient obj, ISIPServerUserAgent uas)
        {

            StopCallRinging();
            this.EndOfCall?.Invoke(new SIPCall(SIPClient, uas?.CallRequest.Header.CallId));
        }


        public async Task AnswerCallAsync()
        {
            await SIPClient.Answer();

            StopCallRinging();

            this.CallAnswered?.Invoke(new SIPCall(SIPClient, CallingNumber));



        }

        private bool SipTransportManager_IncomingCall(SIPSorcery.SIP.SIPRequest sipRequest)
        {




            if (!SIPClient.IsCallActive)
            {
                SIPClient.Accept(sipRequest);
                StartCallRinging();
                var caller = sipRequest.Header.From.FromName;
                IncomingCall?.Invoke(new SIPCall(SIPClient, sipRequest));
            }
            return true;
        }

        public void Cancel()
        {
            this.SIPClient?.Cancel();
        }


        public ICall MakeCall(string callerId, ICallAudioMediaStream callAudioMediaStream)
        {
            SIPClient.Call(callerId);
            return new SIPCall(SIPClient, callerId);
        }

        public async Task TransferCall(ICall call, string phone)
        {
            if (SIPClient.IsCallActive)
            {

                await SIPClient.BlindTransfer($"sip:{phone}@demopbx2.vpbx2.yuboto.com:5060");
            }
            else
            {
                throw new InvalidOperationException("Cannot transfer call when no call is active.");
            }

        }

        public async Task AnswerIncomingCall()
        {
            await Task.Run(() => AnswerCallAsync());
        }

        public void HangUp(ICall call)
        {
            HangUp();
        }

        public void Stop()
        {
            throw new NotImplementedException();
        }
    }



    public class SIPCall : SipPhones.ICall
    {
        public SIPCall(SipPhone.SIPClient sipClient, string callNumber)
        {
            this.SipClient = sipClient;
            this.CallNumber = callNumber;

        }

        public SIPCall(SipPhone.SIPClient sipClient, SIPSorcery.SIP.SIPRequest sipRequest)
        {
            this.SipClient = sipClient;
            this.CallNumber = sipClient.CallingNumber;
            SipRequest = sipRequest;

        }
        public SipPhone.SIPClient SipClient { get; private set; }
        public string CallNumber { get; private set; }
        public SIPRequest SipRequest { get; }

        public string CallID => SipRequest?.Header?.CallId;

        public ICallAudioMediaStream CallAudioMediaStream { get; set; }
        string ICall.CallNumber { get => CallNumber; set => CallNumber = value; }

        public event OnAiChatResponseHandle OnAiChatResponse;
    }
}