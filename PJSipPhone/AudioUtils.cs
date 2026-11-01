using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PJSipPhone
{
    public static class AudioUtils
    {



        // 48kHz float stereo -> 48kHz PCM16 mono (χωρίς resample)
        //public static byte[] Float32Stereo48k_To_Pcm16Mono48k(byte[] floatInput)
        //{
        //    if (floatInput == null || floatInput.Length < 8)
        //        return Array.Empty<byte>();

        //    int frames = (floatInput.Length / 4) / 2; // 2 channels, 4 bytes per float
        //    byte[] output = new byte[frames * 2];     // mono PCM16
        //    int read = 0, write = 0;

        //    for (int f = 0; f < frames; f++)
        //    {
        //        float L = BitConverter.ToSingle(floatInput, read);
        //        float R = BitConverter.ToSingle(floatInput, read + 4);
        //        float mono = 0.5f * (L + R);
        //        if (mono > 1f) mono = 1f;
        //        if (mono < -1f) mono = -1f;

        //        short s = (short)(mono * short.MaxValue);
        //        output[write++] = (byte)(s & 0xFF);
        //        output[write++] = (byte)(s >> 8);

        //        read += 8; // επόμενο stereo frame
        //    }
        //    return output;
        //}




        //// Ήδη το έχεις: float32 stereo 48k -> PCM16 mono 16k
        //public static byte[] ConvertFloat32StereoToPcm16Mono16k(byte[] floatInput)
        //{
        //    if (floatInput == null || floatInput.Length < 8) return Array.Empty<byte>();

        //    int samples = floatInput.Length / 4;     // 4 bytes per float
        //    int frames = samples / 2;               // stereo
        //    int step = 3;                         // 48k -> 16k
        //    int outFrames = frames / step;

        //    byte[] output = new byte[outFrames * 2]; // mono PCM16
        //    int read = 0, write = 0;

        //    for (int f = 0; f < outFrames; f++)
        //    {
        //        float L = BitConverter.ToSingle(floatInput, read);
        //        float R = BitConverter.ToSingle(floatInput, read + 4);
        //        float mono = (L + R) * 0.5f;
        //        if (mono > 1f) mono = 1f; if (mono < -1f) mono = -1f;
        //        short s = (short)(mono * short.MaxValue);
        //        output[write++] = (byte)(s & 0xFF);
        //        output[write++] = (byte)(s >> 8);
        //        read += step * 8; // skip 3 stereo frames
        //    }
        //    return output;
        //}

        //// ΝΕΟ: PCM16 stereo 48k -> PCM16 mono 16k
        //public static byte[] Pcm16Stereo48kToPcm16Mono16k(byte[] pcm16Stereo)
        //{
        //    if (pcm16Stereo == null || pcm16Stereo.Length < 4) return Array.Empty<byte>();

        //    int frames = pcm16Stereo.Length / 4;     // 4 bytes per stereo frame
        //    int step = 3;                          // 48k -> 16k
        //    int outFrames = frames / step;

        //    byte[] output = new byte[outFrames * 2]; // mono PCM16
        //    int read = 0, write = 0;

        //    for (int f = 0; f < outFrames; f++)
        //    {
        //        short L = BitConverter.ToInt16(pcm16Stereo, read);
        //        short R = BitConverter.ToInt16(pcm16Stereo, read + 2);
        //        int mono = (L + R) / 2;
        //        if (mono > short.MaxValue) mono = short.MaxValue;
        //        if (mono < short.MinValue) mono = short.MinValue;
        //        short s = (short)mono;

        //        output[write++] = (byte)(s & 0xFF);
        //        output[write++] = (byte)(s >> 8);

        //        read += step * 4; // skip 3 stereo frames
        //    }
        //    return output;
        //}

        //// ΝΕΟ: PCM16 mono 48k -> PCM16 mono 16k
        //public static byte[] Pcm16Mono48kToMono16k(byte[] pcm16Mono)
        //{
        //    if (pcm16Mono == null || pcm16Mono.Length < 2) return Array.Empty<byte>();

        //    int samples = pcm16Mono.Length / 2; // 2 bytes per sample
        //    int step = 3;                       // 48k -> 16k
        //    int outSamples = samples / step;

        //    byte[] output = new byte[outSamples * 2];
        //    int read = 0, write = 0;

        //    for (int i = 0; i < outSamples; i++)
        //    {
        //        short s = BitConverter.ToInt16(pcm16Mono, read);
        //        output[write++] = (byte)(s & 0xFF);
        //        output[write++] = (byte)(s >> 8);
        //        read += step * 2; // skip 3 mono samples
        //    }
        //    return output;
        //}



        public static byte[] Downsample48kToPcm16(byte[] srcPcm16_48k, int targetHz = 16000)
        {
            if (targetHz != 16000 && targetHz != 8000)
                throw new ArgumentException("targetHz must be 16000 or 8000");

            int inSamples = srcPcm16_48k.Length / 2; // 16-bit mono
            short[] inBuf = new short[inSamples];
            Buffer.BlockCopy(srcPcm16_48k, 0, inBuf, 0, srcPcm16_48k.Length);

            // ratio: 48k -> 16k = 3:1 ; 48k -> 8k = 6:1
            int step = (targetHz == 16000) ? 3 : 6;
            int outSamples = inSamples / step;

            short[] outBuf = new short[outSamples];
            // simple decimation with tiny linear blend to reduce aliasing; fast and good enough for speech
            for (int o = 0, i = 0; o < outSamples; o++, i += step)
            {
                // pick sample at i; blend a little with i+1 if available
                int s0 = inBuf[i];
                int s1 = (i + 1 < inSamples) ? inBuf[i + 1] : s0;
                outBuf[o] = (short)((s0 * 2 + s1) / 3);
            }

            byte[] outBytes = new byte[outSamples * 2];
            Buffer.BlockCopy(outBuf, 0, outBytes, 0, outBytes.Length);
            return outBytes;
        }

        // If your loopback yields float32 mono at 48 kHz (common), convert float→PCM16 first:
        public static byte[] Float32MonoToPcm16(byte[] srcFloat32)
        {
            int samples = srcFloat32.Length / 4;
            short[] outBuf = new short[samples];
            for (int i = 0; i < samples; i++)
            {
                float f = BitConverter.ToSingle(srcFloat32, i * 4);
                // clamp and scale
                f = Math.Max(-1f, Math.Min(1f, f));
                outBuf[i] = (short)(f * 32767f);
            }
            byte[] outBytes = new byte[samples * 2];
            Buffer.BlockCopy(outBuf, 0, outBytes, 0, outBytes.Length);
            return outBytes;
        }
    }
}
