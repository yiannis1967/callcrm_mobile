using System;
using System.Runtime.InteropServices;
using SipPhones;

namespace SipPhones
{
    /// <summary>
    /// New lightweight PJCall for the pjwrapper-based architecture.
    /// - Implements ICall
    /// - No pjsua2 references
    /// - Forwards remote PCM to SoftPhone via CallAudioMediaStream
    /// - Holds basic call identity (CallNumber, CallID)
    /// </summary>
    public class PJCall : ICall
    {
        private bool _isDisposed = false;

        public bool IsDisposed => _isDisposed;

        public event OnAiChatResponseHandle OnAiChatResponse;

        public ICallAudioMediaStream CallAudioMediaStream { get; set; }

        public PjSipPhone SipPhone { get; }

        /// <summary>
        /// The normalized caller phone number (extracted from SIP URI).
        /// </summary>
        public string CallNumber { get; set; }

        /// <summary>
        /// You may set the CallID from SipPhone once available (GUID or sip call id)
        /// </summary>
        public int CallID { get;  set; }

        //public PJCall(int callId)
        //{
        //    CallID = callId;

        //    Console.WriteLine($"✅ Call CREATED with ID: {CallID}");
        //}

        public string RemoteUri { get; set; }

        //public PJCall(PjSipPhone phone, ICallAudioMediaStream audioStream = null)
        //{
        //    SipPhone = phone;
        //    CallAudioMediaStream = audioStream;
        //}

        public PJCall(PjSipPhone phone, int callId, string number, ICallAudioMediaStream audioStream = null)
        {
            SipPhone = phone;
            CallAudioMediaStream = audioStream;

            CallID = callId;
            CallNumber = number;

            SipPhonesHelper.KeepLogFile($"✅ Call CREATED with ID: {CallID}");
        }

        /// <summary>
        /// Extract caller number from SIP URI such as: "sip:2101234567@sipserver.com"
        /// </summary>
        public void ExtractCallNumberFromUri()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(RemoteUri))
                    return;

                // example: sip:1234@sipserver.com → 1234
                int start = RemoteUri.IndexOf("sip:") + 4;
                int end = RemoteUri.IndexOf("@");

                if (start >= 0 && end > start)
                    CallNumber = RemoteUri.Substring(start, end - start);
                else
                    CallNumber = RemoteUri; // fallback
            }
            catch
            {
                CallNumber = RemoteUri;
            }
        }

        public void Answer(int code=200)
        {
            try
            {
                PjWrapperApi.pj_request_answer(this.CallID, code);
            }
            catch (Exception ex)
            {
                SipPhonesHelper.KeepLogFile($"Answer failed: {ex}");
            }
        }


        public void Answer()
        {
            Answer(200); // default to 200 OK
            //try
            //{
            //    PjWrapperApi.pj_request_answer(this.CallID, 200);
            //}
            //catch (Exception ex)
            //{
            //    Console.WriteLine($"Answer failed: {ex}");
            //}
        }


        /// <summary>
        /// Called by SipPhone when media becomes active.
        /// SoftPhone.xaml.cs will take over and call StartMediaStream().
        /// </summary>
        public void StartMediaPipeline()
        {
            // NO logic here.
            // SoftPhone.xaml.cs will call StartMediaStream() on CallAudioMediaStream.
        }

        /// <summary>
        /// Remote PCM coming from pjwrapper:
        /// - short* samples (PCM16)
        /// - Telephony audio usually 8 kHz → we convert to 16 kHz for Azure STT
        /// This is the ONLY audio processing PJCall does.
        /// </summary>
        /// 
        public void ProcessRemotePcm(IntPtr pcmPtr, int samples)
        {
            if (_isDisposed)
                return;
            try
            {
                if (pcmPtr == IntPtr.Zero || samples <= 0)
                    return;

                if (samples > 1600)
                    samples = 1600;

                // 👉 1. Convert IntPtr → short[]
                short[] shortBuffer = new short[samples];
                Marshal.Copy(pcmPtr, shortBuffer, 0, samples);

                if (shortBuffer.Length == 0)
                    return;

                // 👉 2. Convert short[] → byte[] (8k PCM)
                byte[] pcm8k = ShortsToBytes(shortBuffer);

                if (pcm8k.Length == 0)
                    return;

                // 👉 3. Convert 8k → 16k PCM
                byte[] pcm16 = DownsampleTo16k(pcm8k, 8000);

                if (pcm16.Length == 0)
                    return;

                // ✅ THIS IS THE ONLY CORRECT CALL
                CallAudioMediaStream?.WriteCustomerStream(pcm16);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[PCM ERROR] " + ex.Message);
            }
        }
        //public void ProcessRemotePcm(IntPtr pcmPtr, int samples)
        //{
        //    try
        //    {
        //        if (pcmPtr == IntPtr.Zero || samples <= 0)
        //            return;

        //        // Convert IntPtr → short[]
        //        var shortBuffer = new short[samples];
        //        Marshal.Copy(pcmPtr, shortBuffer, 0, samples);

        //        // Convert short[] to byte[]
        //        byte[] pcm8k = ShortsToBytes(shortBuffer);

        //        // Azure expects 16 kHz mono PCM16
        //        byte[] pcm16 = DownsampleTo16k(pcm8k, 8000);

        //        // Forward to SoftPhone STT pipeline
        //        CallAudioMediaStream?.WriteCustomerStream(pcm16);
        //    }
        //    catch { /* ignore */ }
        //}

   


        /// <summary>
        /// Converts short[] PCM to byte[]
        /// </summary>
        public static byte[] ShortsToBytes(short[] pcm)
        {
            byte[] buf = new byte[pcm.Length * 2];
            Buffer.BlockCopy(pcm, 0, buf, 0, buf.Length);
            return buf;
        }

        /// <summary>
        /// Your existing DownsampleTo16k from PJCall_old
        /// (kept exactly as-is, Option A)
        /// </summary>
        private static byte[] DownsampleTo16k(byte[] pcmIn, int inputRate)
        {
            if (pcmIn == null || pcmIn.Length == 0)
                return Array.Empty<byte>();

            if (inputRate == 16000)
                return pcmIn;

            if (inputRate == 8000)
            {
                int inSamples = pcmIn.Length / 2;
                byte[] outBuf = new byte[inSamples * 2 * 2];
                int o = 0;
                for (int i = 0; i < pcmIn.Length; i += 2)
                {
                    byte lo = pcmIn[i];
                    byte hi = pcmIn[i + 1];

                    outBuf[o++] = lo; outBuf[o++] = hi;
                    outBuf[o++] = lo; outBuf[o++] = hi;
                }
                return outBuf;
            }

            if (inputRate == 48000)
            {
                int outSamples = pcmIn.Length / 6;
                byte[] outBuf = new byte[outSamples * 2];
                int o = 0;
                for (int i = 0; i + 6 <= pcmIn.Length; i += 6)
                {
                    outBuf[o++] = pcmIn[i];
                    outBuf[o++] = pcmIn[i + 1];
                }
                return outBuf;
            }

            int inSamplesNN = pcmIn.Length / 2;
            int outSamplesNN = (int)((long)inSamplesNN * 16000 / inputRate);
            byte[] outNN = new byte[outSamplesNN * 2];
            for (int n = 0; n < outSamplesNN; n++)
            {
                int m = (int)((long)n * inputRate / 16000);
                int src = m * 2;
                if (src + 1 >= pcmIn.Length) break;
                outNN[2 * n] = pcmIn[src];
                outNN[2 * n + 1] = pcmIn[src + 1];
            }
            return outNN;
        }

        public void Dispose()
        {
        
            _isDisposed = true;
        }
    }
}