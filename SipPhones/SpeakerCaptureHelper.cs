using NAudio.CoreAudioApi;
using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SipPhones
{
    public class SpeakerCaptureHelper
    {
        private WasapiLoopbackCapture capture;
        private BufferedWaveProvider bufferProvider;

        private const int BytesPer20ms48kMonoPcm16 = 48000 * 2 / 50; // 1920
        private bool _primed = false;


        public SpeakerCaptureHelper(string SelectedDeviceName)
        {
            var deviceEnumerator = new MMDeviceEnumerator();

            var devices = deviceEnumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
            var selectedDevice = devices.FirstOrDefault(d => d.FriendlyName.Contains(SelectedDeviceName));

            //    var selectedDevice = devices[deviceindex];

            if (selectedDevice == null)
            {
                // fallback: default device
                selectedDevice = deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            }


            SipPhonesHelper.KeepLogFile($"SelectedDeviceName SpeakerCaptureHelper = {SelectedDeviceName}");

            capture = new WasapiLoopbackCapture(selectedDevice);

            SipPhonesHelper.KeepLogFile($"DEVICE={selectedDevice.FriendlyName}");
            SipPhonesHelper.KeepLogFile($"ID={selectedDevice.ID}");


            SipPhonesHelper.KeepLogFile($"FORMAT={capture.WaveFormat}");
            foreach (var d in devices)
            {
                SipPhonesHelper.KeepLogFile($"{d.FriendlyName}");
            }

            //capture.WaveFormat = new WaveFormat(16000, 16, 1); // 16kHz, 16-bit, mono

            bufferProvider = new BufferedWaveProvider(new WaveFormat(48000, 16, 1));
            bufferProvider.DiscardOnBufferOverflow = true;

            capture.DataAvailable += (s, e) =>
            {
                if (e.BytesRecorded >= 8)
                {
                    float left = BitConverter.ToSingle(e.Buffer, 0);
                    float right = BitConverter.ToSingle(e.Buffer, 4);

                    //Console.WriteLine($"RAW L={left} R={right}");
                }
                // bytes must be in pairs of 8 (float32 L + float32 R)
                int usable = e.BytesRecorded - (e.BytesRecorded % 8);
                if (usable <= 0) return;

                int frames = usable / 8;
                byte[] pcm16Mono48 = new byte[frames * 2];

                int outPos = 0;
                for (int i = 0; i < usable; i += 8)
                {
                    float left = BitConverter.ToSingle(e.Buffer, i);
                    float right = BitConverter.ToSingle(e.Buffer, i + 4);
                    float mono = (left + right) * 0.5f;

                    if (mono > 1f) mono = 1f;
                    if (mono < -1f) mono = -1f;

                    short v = (short)(mono * short.MaxValue);
                    pcm16Mono48[outPos++] = (byte)(v & 0xFF);
                    pcm16Mono48[outPos++] = (byte)((v >> 8) & 0xFF);
                }


                int nonZero = 0;

                for (int i = 0; i < pcm16Mono48.Length; i++)
                {
                    if (pcm16Mono48[i] != 0)
                    {
                        nonZero++;
                    }
                }

                //Console.WriteLine($"LOOPBACK nonzero={nonZero} bytes={pcm16Mono48.Length}");


                bufferProvider.AddSamples(pcm16Mono48, 0, pcm16Mono48.Length);
                RingWrite(pcm16Mono48, pcm16Mono48.Length);
            };


            capture.StartRecording();



        }


        public static List<MMDevice> GetAudioOutDevices()
        {
            using (var enumerator = new MMDeviceEnumerator())
            {
                return enumerator
                    .EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
                    .Cast<MMDevice>()
                    .ToList();
            }

        }

        private byte[] _ring = new byte[48000 * 2 * 2]; // 1 sec buffer
        private int _writePos = 0;
        private int _readPos = 0;

        private int RingAvailableBytes()
        {
            if (_writePos >= _readPos)
                return _writePos - _readPos;
            return (_ring.Length - _readPos) + _writePos;
        }

        private void RingWrite(byte[] data, int count)
        {
            int toEnd = _ring.Length - _writePos;
            if (count <= toEnd)
            {
                Buffer.BlockCopy(data, 0, _ring, _writePos, count);
                _writePos = (_writePos + count) % _ring.Length;
            }
            else
            {
                Buffer.BlockCopy(data, 0, _ring, _writePos, toEnd);
                Buffer.BlockCopy(data, toEnd, _ring, 0, count - toEnd);
                _writePos = count - toEnd;
            }
        }

        private void RingRead(byte[] target)
        {
            int count = target.Length;
            int toEnd = _ring.Length - _readPos;
            if (count <= toEnd)
            {
                Buffer.BlockCopy(_ring, _readPos, target, 0, count);
                _readPos = (_readPos + count) % _ring.Length;
            }
            else
            {
                Buffer.BlockCopy(_ring, _readPos, target, 0, toEnd);
                Buffer.BlockCopy(_ring, 0, target, toEnd, count - toEnd);
                _readPos = count - toEnd;
            }
        }

        public byte[] GetNextChunk()
        {
            // Χρειαζόμαστε 1920 bytes για 20ms @ 48kHz mono PCM16
            if (RingAvailableBytes() < BytesPer20ms48kMonoPcm16)
            {
                // ✅ ΠΟΤΕ null: δώσε 20ms σιωπής ώστε το Azure να μην πεινάει
                //return new byte[BytesPer20ms48kMonoPcm16];
                return null;
            }

            byte[] outBuf = new byte[BytesPer20ms48kMonoPcm16];
            RingRead(outBuf);
            return outBuf;
        }

        //public byte[] GetNextChunk()
        //{
        //    // We need 1920 bytes for a 20ms frame
        //    if (RingAvailableBytes() < BytesPer20ms48kMonoPcm16)
        //    {
        //        if (!_primed)
        //        {
        //            _primed = true;
        //            return new byte[BytesPer20ms48kMonoPcm16]; // prime silence once
        //        }
        //        return null;
        //    }

        //    byte[] outBuf = new byte[BytesPer20ms48kMonoPcm16];
        //    RingRead(outBuf);

        //    _primed = true;
        //    return outBuf;
        //}

        public void Stop()
        {
            capture.StopRecording();
            capture.Dispose();
        }
    }

    
}