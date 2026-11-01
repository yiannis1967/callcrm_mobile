//using Azure;
//using Azure.AI.OpenAI;
//using Azure.AI.OpenAI.Chat;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using Microsoft.CognitiveServices.Speech.Transcription;
using NAudio.Wave;
//using OpenAI.Chat;
using pj;
using SipPhones;
using System;

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace PJSipPhone
{

    /// <MetaDataID>{4baaed31-6c28-458e-9fc5-2496f8e4e88d}</MetaDataID>
    public class PJCall : Call, SipPhones.ICall
    {
        private bool _isDisposed = false;
        public bool IsDisposed => _isDisposed;

        public new void Dispose()
        {
            _isDisposed = true;
            base.Dispose();
        }

        public event OnAiChatResponseHandle OnAiChatResponse;
        private AudioMediaPlayer ringbackPlayer;

        public PJCall(SipPhone sipPhone, Account acc, ICallAudioMediaStream callAudioMediaStream = null, int call_id = -1) : base(acc, call_id)
        {

            CallAudioMediaStream = callAudioMediaStream;
            SipPhone = sipPhone;
            callAA = ++AA;

            InitializeAudioDevices();

            InitialSystemText = SipPhone.SipSettings.GetPropertyValue("InitiateAI");

            if (call_id != -1)
            {
                try
                {

                    CallInfo ci = getInfo();

                    string callerUri = ci.remoteUri;
                    // Optional: parse number from URI
                    CallNumber = ExtractNumberFromUri(callerUri);



                    string file = "";
                    int a = KeepLogFile(out file);
                    if (a != 0)
                    {
                        if (!Directory.Exists(Path.GetDirectoryName(file)))
                            Directory.CreateDirectory(Path.GetDirectoryName(file));
                        File.AppendAllText(file, $"{DateTime.Now} - callerUri = {callerUri} CallNumber = {CallNumber}{Environment.NewLine}");
                    }




                    onCallState(null);
                }
                catch (Exception error)
                {


                }
            }


        }
        int callAA;
        private string ExtractNumberFromUri(string uri)
        {
            // Example: sip:1234@sipserver.com → 1234
            var match = Regex.Match(uri, @"sip:([^@]+)");
            return match.Success ? match.Groups[1].Value : uri;
        }


        //string file = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt";



        public void SendDtmf(string digits)
        {
            try
            {
                var dtmfParams = new CallSendDtmfParam();
                dtmfParams.digits = digits;
                dtmfParams.method = pj.pjsua_dtmf_method.PJSUA_DTMF_METHOD_RFC2833;

                this.sendDtmf(dtmfParams);
#if _DEBUG
                Console.WriteLine($"📞 Sent DTMF digits: {digits}");
#endif
            }
            catch (Exception ex)
            {
#if _DEBUG
                Console.WriteLine($"⚠️ Failed to send DTMF: {ex.Message}");
#endif
            }
        }




        static int AA = 0;
        public override void onCallState(OnCallStateParam prm)
        {


            CallInfo ci = getInfo();

            string file = "";
            int a = KeepLogFile(out file);
            if (a != 0)
            {
                if (!Directory.Exists(Path.GetDirectoryName(file)))
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.AppendAllText(file, $"{DateTime.Now} - ci.state = {ci.state} - {ci.lastReason} - {ci.lastStatusCode} - {ci.localContact} - {ci.connectDuration} - {ci.totalDuration} - {ci.media}{Environment.NewLine}");

            }

            if (string.IsNullOrWhiteSpace(CallNumber))
            {
                try
                {
                    string callerUri = ci.remoteUri;
                    // Optional: parse number from URI
                    CallNumber = ExtractNumberFromUri(callerUri);
                }
                catch (Exception error)
                {

                }
            }


            CallID = ci.callIdString;
            if (ci.state == pjsip_inv_state.PJSIP_INV_STATE_EARLY)
            {
                // 🔊 Begin custom ringback playback with gaps

            }


            // i tried to hangup very soon the reject to mobile phone call
            //if (ci.state == pjsip_inv_state.PJSIP_INV_STATE_EARLY && ci.media.Count > 0)
            //{
            //    var param = new CallOpParam(true);
            //    //call.hangup(param);
            //    this.SipPhone.OnEndOfCall(this);
            //}



            if (ci.state == pjsip_inv_state.PJSIP_INV_STATE_INCOMING)
            {
                SipPhone.StartCallRinging();
            }
            else if (ci.state == pjsip_inv_state.PJSIP_INV_STATE_CONFIRMED ||
                     ci.state == pjsip_inv_state.PJSIP_INV_STATE_DISCONNECTED ||
                     ci.state == pjsip_inv_state.PJSIP_INV_STATE_CONNECTING)
            {
                // 🛑 Stop playback once call is answered or ends
                SipPhone.StopCallRinging();

            }

            if (ci.state == pjsip_inv_state.PJSIP_INV_STATE_DISCONNECTED)
            {
#if _DEBUG
                Console.WriteLine("&&&&&&&&&&&&&&& Call disconnected. Cleaning up resources.");
#endif
                SipPhone.StopCallRinging();
                this.SipPhone.OnEndOfCall(this);
                Task.Run(() => StopRecognitionAsync());

            }
            if (ci.state == pjsip_inv_state.PJSIP_INV_STATE_INCOMING)
                this.SipPhone.OnIncomingCall(this);

            if (ci.state == pjsip_inv_state.PJSIP_INV_STATE_CONFIRMED)
                SipPhone.OnCallAnswered(this);

        }


        private pj.AudioMediaRecorder _remoteRecorder;
        private MemoryStream _remoteBuffer = new MemoryStream();

        private void ProcessRemotePcmChunk(byte[] chunk, int length)
        {
            // PCM is already 8k mono 16‑bit for PCMA/PCMU
            // Convert to 16 kHz for Azure
            byte[] pcm16 = DownsampleTo16k(chunk, 8000);

            CallAudioMediaStream?.WriteCustomerStream(pcm16);
        }

        /// <summary>
        /// Normalize arbitrary PCM16 mono to 16 kHz PCM16 mono:
        /// - 8000 Hz  -> 16 kHz  (upsample x2 by sample duplication)
        /// - 16000 Hz -> 16 kHz  (passthrough)
        /// - 48000 Hz -> 16 kHz  (decimate by 3; copy every 3rd sample)
        /// - Any other rate: simple nearest-neighbor resample to 16 kHz
        /// NOTE: All audio is expected to be PCM16 little-endian, mono.
        /// </summary>
        private static byte[] DownsampleTo16k(byte[] pcmIn, int inputRate)
        {
            if (pcmIn == null || pcmIn.Length == 0) return Array.Empty<byte>();

            // Fast paths for the common telephony cases
            if (inputRate == 16000)
                return pcmIn; // passthrough

            if (inputRate == 8000)
            {
                // Upsample x2 by duplicating each sample
                int inSamples = pcmIn.Length / 2;
                byte[] outBuf = new byte[inSamples * 2 * 2]; // x2 samples, 2 bytes each
                int o = 0;
                for (int i = 0; i < pcmIn.Length; i += 2)
                {
                    byte lo = pcmIn[i];
                    byte hi = pcmIn[i + 1];
                    // write sample twice
                    outBuf[o++] = lo; outBuf[o++] = hi;
                    outBuf[o++] = lo; outBuf[o++] = hi;
                }
                return outBuf;
            }

            if (inputRate == 48000)
            {
                // Decimate by 3 (48k -> 16k): copy sample #0 of each 3
                int outSamples = pcmIn.Length / 6; // (2 bytes * 3) per output sample
                byte[] outBuf = new byte[outSamples * 2];
                int o = 0;
                for (int i = 0; i + 6 <= pcmIn.Length; i += 6)
                {
                    outBuf[o++] = pcmIn[i];
                    outBuf[o++] = pcmIn[i + 1];
                }
                return outBuf;
            }

            // Fallback: nearest-neighbor resample to 16 kHz
            // (kept simple and dependency-free; good enough for telecom)
            if (inputRate <= 0) return pcmIn;

            int inSamplesNN = pcmIn.Length / 2;
            int outSamplesNN = (int)((long)inSamplesNN * 16000 / inputRate);
            byte[] outNN = new byte[outSamplesNN * 2];

            for (int n = 0; n < outSamplesNN; n++)
            {
                // nearest source index
                int m = (int)((long)n * inputRate / 16000);
                int src = m * 2;
                if (src + 1 >= pcmIn.Length) break;

                outNN[2 * n] = pcmIn[src];
                outNN[2 * n + 1] = pcmIn[src + 1];
            }
            return outNN;
        }

        private static byte[] Downsample48kTo16k(byte[] input48k)
        {
            // input = PCM16 mono @ 48000Hz
            // output = PCM16 mono @ 16000Hz
            // simple 3:1 decimation (every third sample)
            int outSamples = input48k.Length / 6; // 2 bytes per sample * 3
            byte[] result = new byte[outSamples * 2];

            int outPos = 0;
            for (int i = 0; i + 6 <= input48k.Length; i += 6)
            {
                // copy sample 0 of each 3
                result[outPos] = input48k[i];
                result[outPos + 1] = input48k[i + 1];
                outPos += 2;
            }

            return result;
        }

        private async Task StopRecognitionAsync()
        {
            // 🔥 STOP ALL STREAMING / CAPTURE FIRST
            _cts?.Cancel();

            try { _micCapture?.Stop(); } catch { }
            try { _loopback?.Stop(); } catch { }


            CallAudioMediaStream?.FlushAgentBuffer();
            CallAudioMediaStream?.FlushCustomerBuffer();


       
            // on teardown
            _loopbackCts?.Cancel();


            // 🔥 TEAR DOWN PJSIP MEDIA REFERENCES (avoid GC destruction breaking audio)
            _mediaInit = false;
            _audMed = null;
            _mic = null;
            _speaker = null;


            try { _custTap?.Stop(); } catch { }
            _custTap = null;


            // 🔥 CLOSE AZURE STREAMING
            CallAudioMediaStream?.EndOfMediaStream();

            // OLD PART (optional)
            if (micRecorder != null)
            {
                micRecorder.Dispose();
                micRecorder = null;
#if _DEBUG
                Console.WriteLine("🛑 Mic recording stopped.");
#endif
            }


        }

        public enum CallStatus
        {
            None,
            Rejected,
            Accepted,
            // Add other statuses as needed
        }

        private CallStatus lastCallStatus = CallStatus.None;



        private int KeepLogFile(out string filename)
        {
            // Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt";
            filename = "";
            Microsoft.Win32.RegistryKey reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM", true);
            int ret_val = 0;

            if (reg == null)
            {
                reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM", true);
                reg.SetValue("LogFileName", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt");
                reg.SetValue("CreateLogs", 0);

            }

            try
            {

                string ss = reg.GetValue("CreateLogs").ToString();
                int.TryParse(ss, out ret_val);
                filename = reg.GetValue("LogFileName").ToString();

            }
            catch (Exception error)
            {



            }
            reg.Close();
            return ret_val;

        }














        public override void onCallTsxState(OnCallTsxStateParam prm)
        {


            var tsxState = prm?.e?.body?.tsxState;
            if (tsxState != null)
            {
                string file = "";
                int a = KeepLogFile(out file);
                if (a != 0)
                {
                    if (!Directory.Exists(Path.GetDirectoryName(file)))
                        Directory.CreateDirectory(Path.GetDirectoryName(file));
                    File.AppendAllText(file, $"{DateTime.Now} - tsxState.prevState = {tsxState.prevState} - {tsxState.src} - {tsxState.type} - {tsxState.ToString()}{Environment.NewLine}");

                }

                // The TsxStateEvent type does not have a getHdr method.
                // If you want to check the reason for termination, you may need to use available properties.
                // For example, you can check the 'prevState' or other properties.
                // If you need SIP headers, you may need to access them via tsxState.tsx or another property.

                // Example: Check prevState or other available info
                if (tsxState.prevState == pjsip_tsx_state_e.PJSIP_TSX_STATE_TERMINATED)
                {
                    lastCallStatus = CallStatus.Rejected;
#if _DEBUG
                    Console.WriteLine("Call was rejected by remote party.");
#endif

                    this.onCallState(new OnCallStateParam()); // ✅ Ενεργοποιεί τον DISCONNECTED χειρισμό

                }
            }
        }


        private CancellationTokenSource ringbackCts;

        public ICallAudioMediaStream CallAudioMediaStream { get; set; }

        private SipPhone SipPhone;

        public string CallNumber { get; set; }

        public string CallID
        {
            get;
            set;
        }



        private byte[] MergeAudioChunks(byte[] mic, byte[] speaker)
        {
            if (mic == null && speaker == null) return null;
            if (mic == null) return speaker;
            if (speaker == null) return mic;

            int length = Math.Min(mic.Length, speaker.Length);
            byte[] merged = new byte[length];

            for (int i = 0; i < length; i += 2)
            {
                short micSample = BitConverter.ToInt16(mic, i);
                short speakerSample = BitConverter.ToInt16(speaker, i);
                short mixedSample = (short)Math.Max(Math.Min(micSample + speakerSample, short.MaxValue), short.MinValue);
                BitConverter.GetBytes(mixedSample).CopyTo(merged, i);
            }

            return merged;
        }

        //Uri endpoint = new Uri("https://arionaiagent.openai.azure.com/");
        //string deploymentName = "gpt-4.1";
        //string apiKey = "6hLogUQPyeFQdKORwDnDSLfXUiTQ45v5e7aDI9uwPDasTtAjFVV9JQQJ99BHAC5RqLJXJ3w3AAABACOGqoJ2";














        private StringBuilder transcript = new StringBuilder();

        //private string InitialSystemText = "You are monitoring a live conversation between a call center agent and a customer. Your task is to detect if the customer has expressed intent to book a car inspection. If yes, extract the proposed date and time. If not, respond with 'No booking intent detected.";
        //private string InitialSystemText = "Παρακολουθείς μια ζωντανή συνομιλία μεταξύ ενός εκπροσώπου τηλεφωνικού κέντρου και ενός πελάτη. Η αποστολή σου είναι να εντοπίσεις αν ο πελάτης εξέφρασε πρόθεση να κλείσει ραντεβού για τεχνικό έλεγχο αυτοκινήτου. Αν ναι, εξήγαγε την προτεινόμενη ημερομηνία και ώρα. Αν όχι, απάντησε με ‘Δεν εντοπίστηκε πρόθεση για ραντεβού";
        //private string InitialSystemText = "Βοήθησε τον εκπρόσωπο τηλεφωνικού κέντρου να πείσει τον πελάτη να κλείσει ραντεβού για να φέρει το όχημα του για τεχνικό έλεγχο";
        string InitialSystemText;

        //private SpeechRecognizer recognizer;
        ////private SpeechRecognizer agentRecognizer;
        ////private SpeechRecognizer customerRecognizer;


        private int FindDeviceIndexByName(string name, bool forCapture)
        {
            var mgr = Endpoint.instance().audDevManager();
            if (string.IsNullOrWhiteSpace(name))
                return -1;

            name = name.Trim();
            int exact = -1, starts = -1, contains = -1;

            uint count = mgr.getDevCount();
            for (uint j = 0; j < count; j++)
            {
                var info = mgr.getDevInfo((int)j);
                bool usable = forCapture ? (info.inputCount > 0) : (info.outputCount > 0);
                if (!usable) continue;

                var devName = info.name ?? string.Empty;
                if (devName.Equals(name, StringComparison.OrdinalIgnoreCase)) { exact = (int)j; break; }
                if (starts == -1 && devName.StartsWith(name, StringComparison.OrdinalIgnoreCase)) starts = (int)j;
                if (contains == -1 && devName.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0) contains = (int)j;
            }
            if (exact != -1) return exact;
            if (starts != -1) return starts;
            if (contains != -1) return contains;
            return -1;
        }

        private int FirstUsableIndex(bool forCapture)
        {
            var mgr = Endpoint.instance().audDevManager();
            uint count = mgr.getDevCount();
            for (uint j = 0; j < count; j++)
            {
                var info = mgr.getDevInfo((int)j);
                bool usable = forCapture ? (info.inputCount > 0) : (info.outputCount > 0);
                if (usable) return (int)j;
            }
            return -1;
        }

        private void LogAllDevices()
        {
            var mgr = Endpoint.instance().audDevManager();
            uint count = mgr.getDevCount();
            for (uint j = 0; j < count; j++)
            {
                var info = mgr.getDevInfo((int)j);
#if _DEBUG
                Console.WriteLine($"Device {j}: {info.name}, Input: {info.inputCount}, Output: {info.outputCount}");
#endif
            }
        }
        string inName = "";
        string outName = "";
        public void InitializeAudioDevices()
        {
            var mgr = Endpoint.instance().audDevManager();
            var reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM", true)
                      ?? Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM", true);

            // Read preferred names (may be empty)
            inName = (reg.GetValue("AudioInDevice") as string) ?? string.Empty;
            outName = (reg.GetValue("AudioOutDevice") as string) ?? string.Empty;

            // For troubleshooting – list everything
            //LogAllDevices(); // optional; comment out if too verbose

            // Resolve indexes by name with robust matching
            int micIndex = FindDeviceIndexByName(inName, forCapture: true);
            int spkIndex = FindDeviceIndexByName(outName, forCapture: false);

            // Safe fallback to first usable device if not found
            if (micIndex < 0) micIndex = FirstUsableIndex(forCapture: true);
            if (spkIndex < 0) spkIndex = FirstUsableIndex(forCapture: false);

            // If still not found, leave manager defaults but DO NOT propagate -1 to selected*Device
            if (micIndex >= 0) mgr.setCaptureDev(micIndex);
            if (spkIndex >= 0) mgr.setPlaybackDev(spkIndex);

            // Store selected indexes ONLY if valid
            selectedMicDevice = micIndex >= 0 ? micIndex : selectedMicDevice;      // keep previous valid one if any
            selectedSpeakerDevice = spkIndex >= 0 ? spkIndex : selectedSpeakerDevice;

            // Optional: write back the actual names we resolved (keeps registry in sync)
            try
            {
                if (micIndex >= 0)
                {
                    var info = mgr.getDevInfo(micIndex);
                    reg.SetValue("AudioInDevice", info.name ?? "");
                }
                if (spkIndex >= 0)
                {
                    var info = mgr.getDevInfo(spkIndex);
                    reg.SetValue("AudioOutDevice", info.name ?? "");
                }
            }
            catch { /* non-fatal */ }


            var mgr1 = Endpoint.instance().audDevManager();
            var info1 = mgr1.getDevInfo(selectedMicDevice);
            var info2 = mgr1.getDevInfo(selectedSpeakerDevice);
#if DEBUG
            Console.WriteLine($"[MIC] Selected device index={selectedMicDevice}, name='{info1?.name}'");
            Console.WriteLine($"[SPEAKER] Selected device index={selectedSpeakerDevice}, name='{info2?.name}'");
#endif
        }

        //public void InitializeAudioDevices()
        //{
        //    var mgr = Endpoint.instance().audDevManager();
        //    var reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM", true)
        //              ?? Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM", true);

        //    if (reg.GetValue("AudioOutDevice") == null)
        //        reg.SetValue("AudioOutDevice", "");
        //    if (reg.GetValue("AudioInDevice") == null)
        //        reg.SetValue("AudioInDevice", "");

        //    int micDevice = -1;
        //    int audDevice = -1;
        //    uint devCount = mgr.getDevCount();

        //    for (uint j = 0; j < devCount; j++)
        //    {
        //        var info = mgr.getDevInfo((int)j);
        //        if (info.name == reg.GetValue("AudioOutDevice").ToString())
        //            audDevice = (int)j;
        //        if (info.name == reg.GetValue("AudioInDevice").ToString())
        //            micDevice = (int)j;
        //        Console.WriteLine($"Device {j}: {info.name}, Input: {info.inputCount}, Output: {info.outputCount}");
        //    }

        //    if (micDevice != -1) mgr.setCaptureDev(micDevice);
        //    if (audDevice != -1) mgr.setPlaybackDev(audDevice);
        //    selectedMicDevice = micDevice;
        //    selectedSpeakerDevice = audDevice;
        //}

        private int selectedMicDevice = -1;
        private int selectedSpeakerDevice = -1;
        private bool mediaInitialized = false;

        private AudioMediaRecorder micRecorder;

        private AudioMedia _audMed;
        private AudioMedia _speaker;
        private AudioMedia _mic;
        private SpeakerCaptureHelper _loopback;
        private AudioCaptureHelper _micCapture;
        private CancellationTokenSource _cts;
        private bool _mediaInit = false;







        private int MapPjCaptureToNAudioIndex(int pjCaptureIndex)
        {
            try
            {
                var mgr = Endpoint.instance().audDevManager();
                var pjInfo = mgr.getDevInfo(pjCaptureIndex);
                string targetName = pjInfo?.name ?? string.Empty;

                if (string.IsNullOrWhiteSpace(targetName))
                    return 0; // fallback to first NAudio device

                // Enumerate NAudio input devices
                int naudioCount = WaveInEvent.DeviceCount;
                int exact = -1, starts = -1, contains = -1;

                for (int i = 0; i < naudioCount; i++)
                {
                    var caps = WaveIn.GetCapabilities(i);
                    string naName = caps.ProductName ?? string.Empty;

                    if (naName.Equals(targetName, StringComparison.OrdinalIgnoreCase)) { exact = i; break; }
                    if (starts == -1 && naName.StartsWith(targetName, StringComparison.OrdinalIgnoreCase)) starts = i;
                    if (contains == -1 && naName.IndexOf(targetName, StringComparison.OrdinalIgnoreCase) >= 0) contains = i;
                }

                int chosen = exact != -1 ? exact : (starts != -1 ? starts : (contains != -1 ? contains : 0));
#if _DEBUG
                Console.WriteLine($"[MAP] PJSIP mic '{targetName}' -> NAudio index {chosen}");
#endif
                return chosen;
            }
            catch
            {
                return 0; // safe fallback
            }
        }


        private static double RmsPcm16(byte[] pcm)
        {
            if (pcm == null || pcm.Length < 2) return 0.0;
            long sumSq = 0;
            int samples = pcm.Length / 2;
            for (int i = 0; i < pcm.Length; i += 2)
            {
                short s = (short)(pcm[i] | (pcm[i + 1] << 8)); // little-endian
                sumSq += (long)s * s;
            }
            return Math.Sqrt(sumSq / (double)samples) / short.MaxValue; // 0..1
        }


        private bool _customerPrimed = false;
        private static readonly byte[] Silence20ms16k = new byte[640]; // 20ms @16kHz mono PCM16


        private bool _agentPrimed = false;
        // 20ms @16kHz mono PCM16



        bool printedAgentAudioOk = false;
        bool printedCustomerAudioOk = false;

        private CancellationTokenSource _loopbackCts;

        DateTime lastCustomerActivity = DateTime.MinValue;



        // ====== FRAME SIZE (20ms @ 16kHz PCM16 mono) ======
        const int FrameBytes16k20ms = 640;

        // ====== CUSTOMER frameizer + VAD state ======
        List<byte> _custAccum = new List<byte>(FrameBytes16k20ms);
        bool _customerSpeaking = false;
        DateTime _lastCustomerVoice = DateTime.MinValue;
        static readonly TimeSpan CustomerHang = TimeSpan.FromMilliseconds(200);

        // ====== AGENT frameizer + VAD state ======
        List<byte> _agentAccum = new List<byte>(FrameBytes16k20ms);
        bool _agentSpeaking = false;
        DateTime _lastAgentVoice = DateTime.MinValue;
        static readonly TimeSpan AgentHang = TimeSpan.FromMilliseconds(120);
        const double AgentRmsOn = 0.012;
        const double AgentRmsOff = 0.006;

        private PjsipPcmTap _pcmTap;
        private PjsipPcmTap _custTap;

        public static byte[] ShortsToBytes(short[] pcm)
        {
            byte[] buf = new byte[pcm.Length * 2];
            Buffer.BlockCopy(pcm, 0, buf, 0, buf.Length);
            return buf;
        }

        public override async void onCallMediaState(OnCallMediaStateParam prm)
        {
            var ci = getInfo();

            for (int i = 0; i < ci.media.Count; i++)
            {
                if (ci.media[i].type == pjmedia_type.PJMEDIA_TYPE_AUDIO &&
                    ci.media[i].status == pjsua_call_media_status.PJSUA_CALL_MEDIA_ACTIVE)
                {

                    if (_mediaInit) return;
                    _mediaInit = true;

                    try
                    {
                        var mgr = Endpoint.instance().audDevManager();

                        // --- SIP media alive ---
                        _audMed = getAudioMedia(i);         // remote (caller/IVR)  ✔

                        _custTap = new PjsipPcmTap();

                        // ✅ Remote (customer) PCM
                        _custTap.OnCustomerPcm += (pcm, samples) =>
                        {
                            // pcm[] is already PCM16 mono from CallCRM.Native (8kHz)
                            // Downsample or Up-sample to match Azure (16kHz)
                            var pcmBytes = ShortsToBytes(pcm);
                            var pcm16 = DownsampleTo16k(pcmBytes, 8000);

                            _custAccum.AddRange(pcm16);

                            while (_custAccum.Count >= 640) // 20ms @16kHz PCM16
                            {
                                var frame = _custAccum.GetRange(0, 640).ToArray();
                                _custAccum.RemoveRange(0, 640);

                                CallAudioMediaStream.WriteCustomerStream(frame);
                            }
                        };

                        // ✅ Native tap is auto-connected to call audio
                        _custTap.Start();

                        //_custTap.OnPcmFrame = (pcmRaw) =>
                        //{
                        //    int sourceRate = (_audMed.getPortInfo().clockRate == 16000) ? 16000 : 8000;

                        //    var pcm16 = DownsampleTo16k(pcmRaw, sourceRate);

                        //    _custAccum.AddRange(pcm16);

                        //    while (_custAccum.Count >= 640)
                        //    {
                        //        var frame = _custAccum.GetRange(0, 640).ToArray();
                        //        _custAccum.RemoveRange(0, 640);

                        //        CallAudioMediaStream.WriteCustomerStream(frame);
                        //    }
                        //};

                        //// ✅ Start PCM tap
                        //_custTap.Start(_audMed);




                        //// ========================== CUSTOMER LOOPBACK (RESTORED) ==========================
                        //_loopback = new SpeakerCaptureHelper(outName);
                        //_loopbackCts = new CancellationTokenSource();

                        //_ = Task.Run(async () =>
                        //{
                        //    var warm = _loopback.GetNextChunk();
                        //    while (!IsDisposed && !_loopbackCts.IsCancellationRequested)
                        //    {
                        //        // ALWAYS returns 20ms (silence if empty) after our GetNextChunk() fix
                        //        var pcm48 = _loopback.GetNextChunk();
                        //        if (pcm48 == null || pcm48.Length == 0)
                        //        {
                        //            CallAudioMediaStream.WriteCustomerStream(Silence20ms16k);
                        //            await Task.Delay(20);
                        //            continue;
                        //        }
                        //        //// Downsample 48k → 16k
                        //        var pcm16 = AudioUtils.Downsample48kToPcm16(pcm48, 16000);

                        //        // --- VAD for CUSTOMER (loopback -> Azure) ---
                        //        double rms = RmsPcm16(pcm16);

                        //        // recommended thresholds
                        //        const double CustRmsOn = 0.015;
                        //        const double CustRmsOff = 0.007;

                        //        // detect speech
                        //        if (!_customerSpeaking)
                        //        {
                        //            if (rms >= CustRmsOn)
                        //            {
                        //                _customerSpeaking = true;
                        //                _lastCustomerVoice = DateTime.UtcNow;
                        //            }
                        //        }
                        //        else
                        //        {
                        //            if (rms >= CustRmsOff)
                        //            {
                        //                _lastCustomerVoice = DateTime.UtcNow;
                        //            }
                        //            else
                        //            {
                        //                // hangover 80ms to prevent chopping
                        //                if ((DateTime.UtcNow - _lastCustomerVoice).TotalMilliseconds > 80)
                        //                    _customerSpeaking = false;
                        //            }
                        //        }

                        //        // --- Only send frames when customer REALLY speaks ---
                        //        if (_customerSpeaking)
                        //        {
                        //            _custAccum.AddRange(pcm16);

                        //            while (_custAccum.Count >= FrameBytes16k20ms)
                        //            {
                        //                var frame = _custAccum.GetRange(0, FrameBytes16k20ms).ToArray();
                        //                _custAccum.RemoveRange(0, FrameBytes16k20ms);
                        //                CallAudioMediaStream.WriteCustomerStream(frame);
                        //            }
                        //        }
                        //        else
                        //        {
                        //            // optional: send controlled silence (keeps Azure alive)
                        //            CallAudioMediaStream.WriteCustomerStream(Silence20ms16k);
                        //        }



                        //        await Task.Delay(20);
                        //    }

                        //    try { _loopback?.Stop(); } catch { }
                        //});





                        // REMOVE or COMMENT the loopback code here.
                        // Instead, ENABLE remote PCM tap:

                        // ===================== CUSTOMER (REMOTE) via DIRECT PJSIP PCM (file-tail) =====================
                        try
                        {
                            var remote = _audMed; // remote audio media (caller/IVR)

                        }
                        catch (Exception ex)
                        {
#if DEBUG
                            Console.WriteLine("REMOTE PCM TAP (file-tail) FAILED: " + ex);
#endif
                        }


                        _speaker = mgr.getPlaybackDevMedia(); // local playback      ✔
                        _mic = mgr.getCaptureDevMedia();  // local mic           ✔

                        // --- SIP route: remote→speaker, mic→remote (normal call) ---
                        _audMed.startTransmit(_speaker);
                        _mic.startTransmit(_audMed);
                        //await Task.Delay(120);
                        //// --- Start Azure STT (creates AgentStream & CustomerStream) ---
                        //await CallAudioMediaStream.StartMediaStream();
                        //for (int j = 0; j < 10; j++)
                        //    CallAudioMediaStream.WriteCustomerStream(Silence20ms16k);



                        //await Task.Delay(250);
                        //CallAudioMediaStream.WriteCustomerStream(Silence20ms16k);

#if DEBUG
                        Console.WriteLine("[PJSIP] Media active. Starting loopback + mic capture.");
                        Console.WriteLine($"SelectedDeviceName = {outName}");
#endif
                        // =============================================================
                        // PRE-WARM LOOPBACK → prevent missing the first IVR syllables
                        // =============================================================
                        try
                        {
                            for (int k = 0; k < 15; k++)   // 15 × 20ms = ~300ms
                            {
                                CallAudioMediaStream.WriteCustomerStream(Silence20ms16k);
                                await Task.Delay(20);
                            }
                        }
                        catch { }







                        // ========================== AGENT (MIC) ==========================
                        //                        _micCapture = new AudioCaptureHelper(inName);


                        Console.WriteLine("=== NAudio Devices ===");
                        for (int ii = 0; ii < WaveInEvent.DeviceCount; ii++)
                        {
                            var caps = WaveIn.GetCapabilities(ii);
#if DEBUG
                            Console.WriteLine($"[NAUDIO DEVICE] {ii}: {caps.ProductName}");
#endif
                        }


                        var naudioIndex = MapPjCaptureToNAudioIndex(selectedMicDevice);


                        _micCapture = new AudioCaptureHelper(naudioIndex);
                        _cts = new CancellationTokenSource();


                        _ = Task.Run(async () =>
                        {
                            while ((_cts?.IsCancellationRequested ?? false) == false && !IsDisposed)
                            {
                                var mb = _micCapture.GetNextChunk();
                                if (mb != null && mb.Length > 0)
                                {
#if DEBUG
                                    Console.WriteLine($"[MIC RAW BYTES] {mb.Length}");
#endif
                                }
                                else
                                {
#if DEBUG
                                    Console.WriteLine("[MIC RAW BYTES] EMPTY");
#endif
                                }
                                if (mb != null && mb.Length > 0)
                                {

                                    // --- NEW: force 20 ms intake (prevents multi‑second backlog) ---
                                    int pos = 0;
                                    while (pos < mb.Length)
                                    {
                                        int take = Math.Min(FrameBytes16k20ms, mb.Length - pos);
                                        // append exactly ≤20ms to the accumulator
                                        var slice = new byte[take];
                                        Buffer.BlockCopy(mb, pos, slice, 0, take);
                                        pos += take;

                                        _agentAccum.AddRange(slice);
                                        while (_agentAccum.Count >= FrameBytes16k20ms)
                                        {
                                            var frame = _agentAccum.GetRange(0, FrameBytes16k20ms).ToArray();
                                            _agentAccum.RemoveRange(0, FrameBytes16k20ms);

                                            // ---- AGENT VAD ----
                                            double rms = RmsPcm16(frame);
                                            if (!_agentSpeaking)
                                            {
                                                // Only send occasional silence to keep Azure alive
                                                if ((DateTime.UtcNow - _lastAgentVoice).TotalMilliseconds > 200)
                                                {
                                                    CallAudioMediaStream.WriteAgentStream(Silence20ms16k);
                                                    _lastAgentVoice = DateTime.UtcNow;
                                                }

                                                if (rms >= AgentRmsOn)
                                                {
                                                    _agentSpeaking = true;
                                                    _lastAgentVoice = DateTime.UtcNow;
                                                    CallAudioMediaStream.WriteAgentStream(frame);
                                                }
                                            }
                                            else
                                            {
                                                // Agent is speaking → forward all frames
                                                CallAudioMediaStream.WriteAgentStream(frame);

                                                if (rms < AgentRmsOff)
                                                {
                                                    if ((DateTime.UtcNow - _lastAgentVoice).TotalMilliseconds > 120)
                                                        _agentSpeaking = false;
                                                }
                                                else
                                                {
                                                    _lastAgentVoice = DateTime.UtcNow;
                                                }
                                            }
                                            //if (!_agentSpeaking)
                                            //{
                                            //    CallAudioMediaStream.WriteAgentStream(frame);

                                            //    if (rms >= AgentRmsOn)
                                            //        _agentSpeaking = true;
                                            //}
                                            //else
                                            //{
                                            //    CallAudioMediaStream.WriteAgentStream(frame);
                                            //}

                                        }
                                    }
                                }

                                // ---- AGENT trailing silence ----
                                if (_agentSpeaking)
                                {
                                    var since = DateTime.UtcNow - _lastAgentVoice;
                                    if (since < AgentHang)
                                    {
                                        CallAudioMediaStream.WriteAgentStream(Silence20ms16k);
                                    }
                                    else
                                    {
                                        _agentSpeaking = false;
                                        _lastAgentVoice = DateTime.MinValue;
                                        CallAudioMediaStream?.FlushAgentBuffer(); // already present in your file
                                    }
                                }

                                await Task.Delay(20);
                            }
                            try { _micCapture?.Stop(); } catch { }
                        });

                        await Task.Delay(120);
                        // --- Start Azure STT (creates AgentStream & CustomerStream) ---
                        await CallAudioMediaStream.StartMediaStream();
#if DEBUG
                        Console.WriteLine("✅ Azure STT started AFTER pipelines stabilization.");
#endif
                    }
                    catch (Exception ex)
                    {
#if DEBUG
                        Console.WriteLine("MEDIA FAIL: " + ex.Message);
#endif
                    }
                }
            }
        }






    }


   

}
