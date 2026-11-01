using System;
using System.Collections.Generic;
using System.Threading.Tasks;


namespace PJSipPhone
{
    public class SipPhone : IShipPhone
    {
        public PJCall CurrentCall { get; private set; }
        public ISipSettings SipSettings { get; private set; }

        public string Server { get; private set; }
        public string User { get; private set; }
        public string Password { get; private set; }

        // Events required by your UI/system
        public event Func<ICall, bool> IncomingCall;
        public event Func<ICall, bool> EndOfCall;
        public event Func<ICall, bool> CallAnswered;

        public bool Start(
            ISipSettings settings,
            string server,
            string user,
            string pass,
            string accountCredential,
            string audioIn,
            string audioOut,
            List<ICodec> codecs,
            bool createLogFile = false,
            uint voipPort = 5060,
            int pbxPort = 0)
        {
            SipSettings = settings;
            Server = server;
            User = user;
            Password = pass;

            // 1. Init PJSUA system
            if (PjWrapperApi.pj_init_system() != 0)
                return false;

            // 2. Register account
            string id = $"sip:{user}@{server}";

            string reg = voipPort == 5060 ? $"sip:{server}" : $"sip:{server}:{voipPort}";
            //string reg = $"sip:{server}:{voipPort}";


            string username = string.IsNullOrWhiteSpace(accountCredential) ? user : accountCredential;

            int ok = PjWrapperApi.pj_register_account(id, reg, username, pass, null);
            if (ok != 0)
                return false;

            // 3. Register callbacks
            PjWrapperApi.pj_set_incoming_call_cb(OnIncomingCall);
            PjWrapperApi.pj_set_call_state_cb(OnCallState);
            PjWrapperApi.pj_set_media_state_cb(OnMediaState);
            PjWrapperApi.pj_set_pcm_cb(OnPcmFrame);

            return true;
        }

        // ------------------- CALLBACKS FROM NATIVE -------------------

        private void OnIncomingCall(string from)
        {
            CurrentCall = new PJCall(this);
            CurrentCall.RemoteUri = from;

            IncomingCall?.Invoke(CurrentCall);
        }

        private void OnCallState(int state)
        {
            // 4 = PJSIP_INV_STATE_CONFIRMED
            if (state == 4)
                CallAnswered?.Invoke(CurrentCall);

            // 6 = PJSIP_INV_STATE_DISCONNECTED
            if (state == 6)
                EndOfCall?.Invoke(CurrentCall);
        }

        private void OnMediaState(int active)
        {
            // active == 1 → RTP audio is available
            if (active == 1)
                CurrentCall?.StartMediaPipeline();
        }

        private void OnPcmFrame(IntPtr ptr, int samples)
        {
            // Forward PCM to PJCall to feed Azure STT
            CurrentCall?.ProcessRemotePcm(ptr, samples);
        }

        // ------------------- USER ACTIONS -------------------

        public ICall MakeCall(string destination, ICallAudioMediaStream audio)
        {
            CurrentCall = new PJCall(this, audio);

            string destUri = $"sip:{destination}@{Server}";
            PjWrapperApi.pj_make_call(destUri);

            return CurrentCall;
        }

        public Task AnswerIncomingCall()
        {
            PjWrapperApi.pj_answer();
            return Task.CompletedTask;
        }

        public Task TransferCall(ICall call, string phone)
        {
            string dest = $"sip:{phone}@{Server}";
            PjWrapperApi.pj_transfer_call(dest);
            return Task.CompletedTask;
        }

        public void HangUp(ICall call)
        {
            PjWrapperApi.pj_hangup();
        }

        public void Reject(ICall call)
        {
            PjWrapperApi.pj_hangup();
        }

        public void Cancel()
        {
            PjWrapperApi.pj_hangup();
        }

        public void HoldCall()
        {
            PjWrapperApi.pj_hold();
        }

        public void ResumeCall()
        {
            PjWrapperApi.pj_unhold();
        }

        // ------------------- PROPERTIES -------------------

        public bool Online => true; // wrapper does not expose reg state (can add later)
        public bool IsCallActive => CurrentCall != null;
        public bool IsOnHold => false; // implement later if needed
        public string CallingNumber => CurrentCall?.CallNumber;

        // ------------------- STOP -------------------

        public void Stop()
        {
            PjWrapperApi.pjwrapper_shutdown();
        }


    }
}