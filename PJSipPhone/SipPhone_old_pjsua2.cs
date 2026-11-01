using pj;
using SipPhones;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Policy;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Animation;

namespace PJSipPhone
{
    /// <MetaDataID>{55531725-eec1-4a7b-ad75-7a257b578348}</MetaDataID>
    public class SipPhone : SipPhones.IShipPhone
    {

        public PJAccount Account = null;
        private string AccountCredential;
        public Endpoint ep;

        string Server;
        private string User;
        public PJCall CurrentOutgoingCall { get; set; }

        uint Port;
        bool NoPort = false;

        public void Stop()
        {
            if (Account != null)
            {
                Account.setRegistration(false); // Unregister
                Account.Dispose();               // Delete account object
                Account = null;                 // Clear reference
            }

        }

        public bool Start (ISipSettings sipSettings, string server, string user, string password, string accountCredential, string audioIn, string audioOut, List<ICodec> SipCodecs, bool createLogFile = false, uint voipPort = 5060, int pbxPort = 0)
        {
            SipSettings = sipSettings;

            try
            {
                if (ep != null)
                    return false;

                
                Server = server;
                User = user;
                // password = password;
                AccountCredential = accountCredential;
                ep = new Endpoint();
                ep.libCreate();
                EpConfig epConfig = new EpConfig();
                //MessageBox.Show($"Starting PJSIP with server: {server}, user: {user}, pbxPort: {pbxPort}, voipPort: {voipPort}, createlog: {createLogFile.ToString()}");
                if (createLogFile == true)
                {
                    string dirName = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\CallCRM";

                    if (!Directory.Exists(dirName))
                        Directory.CreateDirectory(dirName);

                    epConfig.logConfig.level = 5;
                    epConfig.logConfig.consoleLevel = 5;
                    epConfig.logConfig.filename = dirName + @"\pjsip_log.txt";
                    epConfig.logConfig.fileFlags = 1; // Append mode
                    epConfig.logConfig.decor = 255;
                }
                else
                {
                    epConfig.logConfig.level = 0;
                    epConfig.logConfig.consoleLevel = 0;

                    epConfig.logConfig.msgLogging = 0;     // Disable SIP message dumping
                    epConfig.logConfig.writer = null;          // Disable log writer entirely


                }




                // extra media settings but kept out for now. Need to check more with this
                //var mediaConfig = new MediaConfig
                //{
                //    jbMinPre = 60,  // Minimum prefetch delay in ms
                //    jbMax = 240     // Maximum jitter buffer size in ms
                //};

                //mediaConfig.ecOptions = 0; // Disable echo cancellation


                //epConfig.medConfig = mediaConfig;



                ep.libInit(epConfig);

                if (voipPort == 0)
                    voipPort = 5060;
                if (pbxPort == -1)
                {
                    pbxPort = 0;
                    NoPort = true;
                }
                //MessageBox.Show($"PJSIP started with audioin: {audioIn}, audioout: {audioOut}");




       

                try
                {
                    var mgr = ep.audDevManager();
                    int inaudio = -1;
                    int outaudio = -1;
                    AudioDevInfoVector2 devs = mgr.enumDev2();
                    for (int i = 0; i < devs.Count; i++)
                    {
                        AudioDevInfo devInfo = devs[i];
                        if (devInfo.name == audioOut)
                            outaudio = i;
                        if (devInfo.name == audioIn)
                            inaudio = i;
#if DEBUG
                        Console.WriteLine($"{i}: {devInfo.name} (Input: {devInfo.inputCount}, Output: {devInfo.outputCount})");
#endif
                    }

                    if (outaudio != -1)
                        mgr.setCaptureDev(outaudio);   // e.g., USB Microphone
                    if (inaudio != -1)
                        mgr.setPlaybackDev(inaudio);  // e.g., Headphones

                }
                catch (Exception error)
                {

                    MessageBox.Show($"error for audio  = {error.Message} {Environment.NewLine} Stack trace = {error.StackTrace}");
                }




                //MessageBox.Show("1");

                TransportConfig tcfg = new TransportConfig();
                //MessageBox.Show($"pbxPort = {pbxPort}");
                //if (pbxPort == 0)
                //    pbxPort = voipPort;
                tcfg.port = (uint)pbxPort;
                //MessageBox.Show($"pbxPort - {pbxPort}");
                //tcfg.boundAddress = server; // Bind to the server address

                try
                {
                    ep.transportCreate(pjsip_transport_type_e.PJSIP_TRANSPORT_UDP, tcfg);
                }
                catch (Exception error)
                {
                    NoPort = true;
                    pbxPort = 0; // Reset to 0 if transport creation fails
                    tcfg.port = (uint)pbxPort;
                    ep.transportCreate(pjsip_transport_type_e.PJSIP_TRANSPORT_UDP, tcfg);
                }
                
                //MessageBox.Show("2");

                TransportInfo tinfo = ep.transportGetInfo(0);

                if (pbxPort == 0)
                {

                    string sipUri = tinfo.localName; // e.g., "sip:192.168.1.100:5062;transport=UDP"
                    // Extract the port from the URI
                    int actualPort = 0;
                    string[] match = sipUri.Split(':');
                    if (match.Length > 1)
                    {
                        actualPort = int.Parse(match[1]);
                        //MessageBox.Show($"Transport created on port: {actualPort}");
                    }
                    else
                    {
                        MessageBox.Show($"Could not extract port from URI: {sipUri}");
                    }
                    Port = (uint)actualPort;
                }
                else
                    Port = (uint)pbxPort;
                //MessageBox.Show("2");
                ep.libStart();
                //MessageBox.Show("4");
#if DEBUG
                Console.WriteLine("PJSUA2 started and listening for calls...");
#endif


                foreach (var codec in SipCodecs)
                {
                    try
                    {
                        ep.codecSetPriority(codec.NameType, (byte)(256 - codec.Priority));
                    }
                    catch (Exception error)
                    {
                        MessageBox.Show($"codec {codec.Name} is not supported");
                        
                    }
                }
                
                //ep.codecSetPriority("PCMU/8000", (byte)255);
                //ep.codecSetPriority("PCMA/8000", (byte)255);
            
                
                
                
                //ep.codecSetPriority("G729/8000", (byte)0); // Disable
                //ep.codecSetPriority("G722/8000", (byte)0);
                //ep.codecSetPriority("speex/16000", (byte)0);
                //MessageBox.Show("5");

                CodecInfoVector2 codecs = ep.codecEnum2();

                AccountConfig acfg = new AccountConfig();

                // Account config

                acfg.idUri = $"sip:{user}@{server}";
                acfg.regConfig.registrarUri = $"sip:{server}:{voipPort}";

                //MessageBox.Show($"Account ID: {acfg.idUri}, Registrar: {acfg.regConfig.registrarUri}");
                //MessageBox.Show($"accountCredential: {AccountCredential}"); 

                if (string.IsNullOrWhiteSpace(AccountCredential))
                    acfg.sipConfig.authCreds.Add(new AuthCredInfo("digest", "*", user, 0, password));
                else
                    acfg.sipConfig.authCreds.Add(new AuthCredInfo("digest", "*", AccountCredential, 0, password));
                //MessageBox.Show("6");

                Account = new PJAccount(this);
                Account.create(acfg);

                System.Threading.Thread.Sleep(1000);

                AccountInfo ai = Account.getInfo();
                //MessageBox.Show($"Account created with ID: {ai.id}, Active: {ai.regIsActive}");
                //MessageBox.Show("7");
                return ai.regIsActive;

            }
            catch (Exception rrr)
            {
                //MessageBox.Show($"Error starting PJSIP: {rrr.Message} {Environment.NewLine} voipport = {voipPort} pbxport = {pbxPort}");

                return false;
            }

        }



        public bool Online
        {
            get
            {
                try
                {
                    AccountInfo ai = Account.getInfo();
                    return ai.regIsActive;


                }
                catch (Exception error)
                {

                    return false;
                }
            }
        }
        public async Task TransferCall(ICall call, string phone)
        {
            this.Transfer(call, phone);
        }
        public ICall MakeCall(string destination, ICallAudioMediaStream callAudioMediaStream)
        {
            if (Account == null)
            {
#if DEBUG
                Console.WriteLine("Account is not initialized.");
#endif
                return null;
            }
            try
            {

                // Make the call
                var call = new PJCall(this, Account, callAudioMediaStream); // Your subclass of Call
                var prm = new CallOpParam(true);
                if (NoPort)
                    call.makeCall($"sip:{destination}@{Server}", prm);
                else
                    call.makeCall($"sip:{destination}@{Server}:{Port}", prm);
                CurrentOutgoingCall = call;
                string sipUri = $"sip:{destination.Trim()}@{Server.Trim()}";
                return call;
            }
            catch (Exception ex)
            {
#if DEBUG
                Console.WriteLine($"Error making call: {ex.Message}");
#endif
            }
            return null;

        }

        bool CallRinging;
        Task CallRingingTask;
        public bool IsCallActive
        {
            get
            {
                return CurrentOutgoingCall != null && CurrentOutgoingCall != null;
            }
        }

        public PJCall CurrentIncomeCall { get; internal set; }

        public bool IsOnHold => throw new NotImplementedException();

        public string CallingNumber => throw new NotImplementedException();

        public ISipSettings SipSettings { get; private set; }

        public void StartCallRinging()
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



                    System.Threading.Thread.Sleep(2000);
                }
            });
        }

        public void StopCallRinging()

        {
            CallRinging = false;
            if (CallRingingTask != null && CallRingingTask.Status == TaskStatus.Running)
                CallRingingTask.Wait();
        }

        public void Transfer(ICall call, string destination)
        {


            // Assume 'call' is your active Call instance(e.g., MyCall)
            CallOpParam xferParam = new CallOpParam(); // default settings
            if (call == null)
                call = CurrentOutgoingCall;

            if (call == null)
                call = CurrentIncomeCall;

            try
            {
                string targetUri = "";
                if (NoPort)
                    targetUri = $"sip:{destination}@{Server}";
                else
                    targetUri = $"sip:{destination}@{Server}:{Port}";
                
                (call as PJCall).xfer(targetUri, xferParam);
#if DEBUG
                Console.WriteLine("🔄 Call transfer initiated.");
#endif
            }
            catch (Exception ex)
            {
#if DEBUG
                Console.WriteLine($"⚠️ Transfer failed: {ex.Message}");
#endif
            }



        }

        public event Func<SipPhones.ICall, bool> IncomingCall;
        public event Func<SipPhones.ICall, bool> EndOfCall;
        public event Func<SipPhones.ICall, bool> CallAnswered;

        public void HangUp(ICall call)
        {
            HangUp(call as PJCall);
        }

        public void HangUp(PJCall call)
        {

            if (call == null || call.IsDisposed)

                return;

            // Assuming you have a reference to your call object
            //var call = CurrentIncomeCall;
            try
            {


                CallInfo ci = call.getInfo();

                // when call on mobile rejected then the app keeps the media playing and here we stop asap
                foreach (var media in ci.media)
                {
                    if (media.type == pjmedia_type.PJMEDIA_TYPE_AUDIO &&
                        media.status == pjsua_call_media_status.PJSUA_CALL_MEDIA_ACTIVE)
                    {
                        var audMed = AudioMedia.typecastFromMedia(call.getMedia(media.index));
                        var conf = Endpoint.instance().audDevManager();
                        audMed.stopTransmit(conf.getPlaybackDevMedia());
                        conf.getCaptureDevMedia().stopTransmit(audMed);
                    }
                }




                if (ci.state == pjsip_inv_state.PJSIP_INV_STATE_CALLING ||
                    ci.state == pjsip_inv_state.PJSIP_INV_STATE_EARLY)
                {
                    CallOpParam hangupParam = new CallOpParam(true);
                    hangupParam.statusCode = pjsip_status_code.PJSIP_SC_REQUEST_TERMINATED; // 487  pjsip_status_code.PJSIP_SC_DECLINE; // or 0 for default

                    try
                    {
                        call.hangup(hangupParam);
#if DEBUG
                        Console.WriteLine("📴 Call canceled before answer.");
#endif
                    }
                    catch (Exception ex)
                    {
#if DEBUG
                        Console.WriteLine($"⚠️ Failed to cancel call: {ex.Message}");
#endif
                    }
                }
                else
                {
                    call.hangup(new CallOpParam(true));
                    
                }

                call.Dispose();


                if (CurrentIncomeCall != call)
                    CurrentIncomeCall = null;

                if (CurrentOutgoingCall != call)
                    CurrentOutgoingCall = null;

            }
            catch (Exception error)
            {


            }
        }
        public void Dispose()
        {
            StopCallRinging();

            if (CurrentIncomeCall != null)
                HangUp(CurrentIncomeCall);

            if (CurrentOutgoingCall != null)
                HangUp(CurrentOutgoingCall);

            if (ep != null)
            {
                ep.libDestroy();
                ep = null;
            }
        }

        internal void OnEndOfCall(PJCall pJCall)
        {

            EndOfCall?.Invoke(pJCall);
        }

        internal void OnIncomingCall(PJCall pJCall)
        {
            IncomingCall?.Invoke(pJCall);

        }

        internal void OnCallAnswered(PJCall pJCall)
        {
            CallAnswered?.Invoke(pJCall);
        }

        public void Cancel()
        {
            try
            {
                HangUp(CurrentIncomeCall);
            }
            catch (Exception error)
            {
            }

            try
            {
                HangUp(CurrentOutgoingCall);
            }
            catch (Exception error)
            {
            }
        }

        public void Reject(ICall call)
        {

            if (call is PJCall)
            {
                try
                {
                    CallOpParam callParam = new CallOpParam();
                    callParam.statusCode = pjsip_status_code.PJSIP_SC_DECLINE; // 603 Decline
                    (call as PJCall) .hangup(callParam);
                }
                catch (Exception ex)
                {
#if DEBUG
                    Console.WriteLine($"⚠️ Failed to reject call: {ex.Message}");
#endif
                }
            }
        }
        //public void HangUp()
        //{

        //    try
        //    {
        //        HangUp(CurrentIncomeCall);
        //    }
        //    catch (Exception error)
        //    {
        //    }

        //    try
        //    {
        //        HangUp(CurrentOutgoingCall);
        //    }
        //    catch (Exception error)
        //    {
        //    }

        //}

        public async Task AnswerIncomingCall()
        {
            if (CurrentIncomeCall != null)
            {

                // Store the call instance somewhere if needed (e.g., in a list)

                // Prepare call parameters
                CallOpParam callParam = new CallOpParam();
                callParam.statusCode = pjsip_status_code.PJSIP_SC_OK; // 200 OK

                try
                {
                    // Answer the call
                    CurrentIncomeCall.answer(callParam);
                }
                catch (Exception ex)
                {
#if DEBUG
                    Console.WriteLine($"⚠️ Failed to answer call: {ex.Message}");
#endif
                }
            }
        }
    }

}