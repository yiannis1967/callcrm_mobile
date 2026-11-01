using NAudio.CoreAudioApi;
using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SipPhones
{
    public class AudioCaptureHelper : IDisposable
    {
        private WaveInEvent waveIn;
        private BufferedWaveProvider bufferProvider;
        private bool isStopping = false;
        private AutoResetEvent stoppedEvent = new AutoResetEvent(false);

        //public AudioCaptureHelper(int deviceindex)
        //{
        //    waveIn = new WaveInEvent();
        //    waveIn.DeviceNumber = deviceindex ;
        //    waveIn.WaveFormat = new WaveFormat(16000, 16, 1);

        //    bufferProvider = new BufferedWaveProvider(waveIn.WaveFormat);
        //    bufferProvider.DiscardOnBufferOverflow = true;

        //    waveIn.DataAvailable += OnDataAvailable;
        //    waveIn.RecordingStopped += OnRecordingStopped;

        //    waveIn.StartRecording();
        //}

        //        public AudioCaptureHelper(string micName)
        //        {
        //            // Get all input devices (capture)
        //            int deviceCount = WaveIn.DeviceCount;
        //            int matchedIndex = -1;

        //            for (int i = 0; i < deviceCount; i++)
        //            {
        //                var caps = WaveIn.GetCapabilities(i);
        //                string name = caps.ProductName;

        //                if (!string.IsNullOrWhiteSpace(micName) &&
        //                    name.IndexOf(micName, StringComparison.OrdinalIgnoreCase) >= 0)
        //                {
        //                    matchedIndex = i;
        //                    break;
        //                }
        //            }

        //            // Fallback to default if not found
        //            if (matchedIndex == -1)
        //                matchedIndex = 0;
        //#if DEBUG
        //            Console.WriteLine($"[MIC] AudioCaptureHelper using device index={matchedIndex}, name='{WaveIn.GetCapabilities(matchedIndex).ProductName}'");
        //#endif

        //            waveIn = new WaveInEvent();
        //            waveIn.DeviceNumber = matchedIndex;
        //            waveIn.WaveFormat = new WaveFormat(16000, 16, 1);

        //            bufferProvider = new BufferedWaveProvider(waveIn.WaveFormat);
        //            bufferProvider.DiscardOnBufferOverflow = true;

        //            waveIn.DataAvailable += OnDataAvailable;
        //            waveIn.RecordingStopped += OnRecordingStopped;

        //            waveIn.StartRecording();
        //        }

        private WasapiCapture capture;
        public AudioCaptureHelper(string micName)
        {
            var deviceEnumerator = new MMDeviceEnumerator();
            var devices = deviceEnumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);

            var selected = devices.FirstOrDefault(d =>
                !string.IsNullOrWhiteSpace(micName) &&
                d.FriendlyName.IndexOf(micName, StringComparison.OrdinalIgnoreCase) >= 0)
                ?? deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);


            SipPhonesHelper.KeepLogFile($"[MIC] Using WASAPI device: {selected.FriendlyName}");

            capture = new WasapiCapture(selected);

            capture.WaveFormat = new WaveFormat(16000, 16, 1);

            bufferProvider = new BufferedWaveProvider(capture.WaveFormat);
            bufferProvider.DiscardOnBufferOverflow = true;

            capture.DataAvailable += (s, a) =>
            {
                if (!isStopping)
                    bufferProvider.AddSamples(a.Buffer, 0, a.BytesRecorded);
            };

            capture.StartRecording();
        }

        public AudioCaptureHelper(int deviceIndex)
        {
            var deviceEnumerator = new MMDeviceEnumerator();
            var devices = deviceEnumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);

            if (deviceIndex < 0 || deviceIndex >= devices.Count)
                throw new ArgumentOutOfRangeException(nameof(deviceIndex));

            var selected = devices[deviceIndex];


            SipPhonesHelper.KeepLogFile($"[MIC] Using WASAPI device index={deviceIndex}, name='{selected.FriendlyName}'");

            capture = new WasapiCapture(selected);

            capture.WaveFormat = new WaveFormat(16000, 16, 1);

            bufferProvider = new BufferedWaveProvider(capture.WaveFormat);
            bufferProvider.DiscardOnBufferOverflow = true;

            capture.DataAvailable += (s, a) =>
            {
                if (!isStopping)
                    bufferProvider.AddSamples(a.Buffer, 0, a.BytesRecorded);
            };

            capture.StartRecording();
        }

        //        public AudioCaptureHelper(int deviceIndex)
        //        {


        //            if (deviceIndex < 0 || deviceIndex >= WaveIn.DeviceCount)
        //                throw new ArgumentOutOfRangeException(nameof(deviceIndex), $"Invalid device index {deviceIndex}. Range: 0..{WaveIn.DeviceCount - 1}");


        //            waveIn = new WaveInEvent();
        //            waveIn.DeviceNumber = deviceIndex;
        //            waveIn.WaveFormat = new WaveFormat(16000, 16, 1);


        //            waveIn.BufferMilliseconds = 20; // 20 ms
        //            waveIn.NumberOfBuffers = 3;  // keep it small to minimize latency


        //            bufferProvider = new BufferedWaveProvider(waveIn.WaveFormat);
        //            bufferProvider.DiscardOnBufferOverflow = true;
        //#if DEBUG
        //            Console.WriteLine($"[MIC] AudioCaptureHelper EXACT index={deviceIndex}, name='{WaveIn.GetCapabilities(deviceIndex).ProductName}'");
        //#endif

        //            waveIn.DataAvailable += OnDataAvailable;
        //            waveIn.RecordingStopped += OnRecordingStopped;
        //            waveIn.StartRecording();
        //        }

        private void OnDataAvailable(object sender, WaveInEventArgs a)
        {
            if (!isStopping)
            {
                bufferProvider.AddSamples(a.Buffer, 0, a.BytesRecorded);
            }
        }

        private void OnRecordingStopped(object sender, StoppedEventArgs e)
        {
            stoppedEvent.Set();
        }

        public static List<MMDevice> GetAudioInDevices()
        {

            using (var enumerator = new MMDeviceEnumerator())
            {
                return enumerator
                    .EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active)
                    .Cast<MMDevice>()
                    .ToList();
            }

        }
        private bool _primed = false;

        public byte[] GetNextChunk()
        {
            int targetBytes = capture.WaveFormat.AverageBytesPerSecond / 50; // 20ms
            if (bufferProvider.BufferedBytes < targetBytes)
            {
                if (!_primed)
                {
                    _primed = true;
                    return new byte[targetBytes]; // 20ms silence @ 16kHz mono PCM16
                }
                return null;
            }

            byte[] buffer = new byte[targetBytes];
            int read = bufferProvider.Read(buffer, 0, targetBytes);
            if (read == targetBytes)
            {
                _primed = true;
                return buffer;
            }

            // Αν ποτέ διαβάσεις λιγότερα (σπάνιο) μπορείς να κάνεις pad:
            if (!_primed)
            {
                var padded = new byte[targetBytes];
                Buffer.BlockCopy(buffer, 0, padded, 0, read);
                _primed = true;
                return padded;
            }

            return null;
        }

        //public byte[] GetNextChunk()
        //{
        //    int targetBytes = waveIn.WaveFormat.AverageBytesPerSecond / 50; // 20ms
        //    if (bufferProvider.BufferedBytes < targetBytes)
        //        return null;

        //    byte[] buffer = new byte[targetBytes];
        //    int read = bufferProvider.Read(buffer, 0, targetBytes);
        //    return read == targetBytes ? buffer : null;
        //}

        public void Stop()
        {
            if (isStopping) return;
            isStopping = true;

            try
            {

                if (capture != null)
                {
                    capture.StopRecording();
                    capture.Dispose();
                    capture = null;
                }

                //waveIn.DataAvailable -= OnDataAvailable;
                //waveIn.StopRecording();

                //// Wait for the native thread to really stop
                //stoppedEvent.WaitOne(200);

                //waveIn.RecordingStopped -= OnRecordingStopped;
                //waveIn.Dispose();
            }
            catch
            {
                // ignore
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}