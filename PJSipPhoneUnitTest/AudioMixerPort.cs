
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using NAudio.Wave;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;

namespace CallerIDClient
{
    public class AudioMixerLoopback
    {
        private WasapiLoopbackCapture loopbackCapture;
        private BlockingCollection<byte[]> audioQueue = new BlockingCollection<byte[]>(new ConcurrentQueue<byte[]>());
        private Thread processingThread;
        private PushAudioInputStream azureStream;

        public AudioMixerLoopback(PushAudioInputStream stream)
        {
            azureStream = stream;

            loopbackCapture = new WasapiLoopbackCapture();
            loopbackCapture.DataAvailable += OnDataAvailable;
            loopbackCapture.RecordingStopped += (s, e) => loopbackCapture.Dispose();

            processingThread = new Thread(ProcessAudio);
            processingThread.Start();
        }

        public void Start()
        {
            loopbackCapture.StartRecording();
        }

        public void Stop()
        {
            loopbackCapture.StopRecording();
            audioQueue.CompleteAdding();
        }

        private void OnDataAvailable(object sender, WaveInEventArgs e)
        {
            byte[] buffer = new byte[e.BytesRecorded];
            Array.Copy(e.Buffer, buffer, e.BytesRecorded);
            audioQueue.Add(buffer);
        }

        private void ProcessAudio()
        {
            foreach (var buffer in audioQueue.GetConsumingEnumerable())
            {
                byte[] resampled = ResampleTo16kHz(buffer);
                azureStream.Write(resampled);
            }
        }

        private byte[] ResampleTo16kHz(byte[] input)
        {
            using (var sourceStream = new RawSourceWaveStream(new MemoryStream(input), loopbackCapture.WaveFormat))
            using (var resampler = new MediaFoundationResampler(sourceStream, new WaveFormat(16000, 16, 1))
            {
                ResamplerQuality = 60
            })

            using (var ms = new MemoryStream())
            {
                WaveFileWriter.WriteWavFileToStream(ms, resampler);
                return ms.ToArray();
            }
        }
    }
}
