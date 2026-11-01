using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.IO;
using System.Linq;

namespace AudioTools
{
    public static class AudioConverter
    {
        /// <summary>
        /// Convert arbitrary WASAPI loopback buffers (float/PCM, any sample rate, any channel count)
        /// into PCM16 / 48 kHz / mono, ready for Azure STT when you created the stream with
        /// AudioStreamFormat.GetWaveFormatPCM(48000, 16, 1).
        /// </summary>
        /// <param name="input">Raw bytes from WasapiLoopbackCapture DataAvailable</param>
        /// <param name="bytesRecorded">How many bytes are valid in <paramref name="input"/></param>
        /// <param name="inputFormat">The exact WaveFormat reported by the capture device</param>
        /// <returns>PCM16 mono 48k buffer (approximately 20–100 ms, depending on source chunking)</returns>
        public static byte[] ConvertTo48k16Mono(byte[] input, int bytesRecorded, WaveFormat inputFormat)
        {
            if (input == null || bytesRecorded <= 0 || inputFormat == null)
                return Array.Empty<byte>();

            // Wrap the raw bytes with a wave provider that has the TRUE input format.
            using (var raw = new RawSourceWaveStream(new MemoryStream(input, 0, bytesRecorded, writable: false), inputFormat))
            {
                // Convert to a sample provider (float32 internally) regardless of source encoding.
                ISampleProvider sampleProvider = ToSampleProvider(raw, inputFormat);

                // Force mono: if stereo (or multi-channel), downmix with equal weights.
                ISampleProvider mono = EnsureMono(sampleProvider);

                // Resample to 48 kHz (Azure customer stream in your SoftPhone is 48k/16/mono)
                var resampled = new WdlResamplingSampleProvider(mono, 48000);

                // Pull a reasonable chunk; tune for ~20–40ms to keep latency low.
                // 48k mono float32 → 48,000 samples/sec → ~960 samples ≈ 20ms
                int targetSamples = 960 * 2; // read a bit more to be safe
                float[] floatBuf = new float[targetSamples];

                int read = resampled.Read(floatBuf, 0, floatBuf.Length);
                if (read <= 0)
                    return Array.Empty<byte>();

                return Float32ToPcm16(floatBuf, read);
            }
        }

        /// <summary>
        /// Convert NAudio's float samples to PCM16 little-endian bytes.
        /// </summary>
        public static byte[] Float32ToPcm16(float[] samples, int count)
        {
            if (samples == null || count <= 0) return Array.Empty<byte>();
            byte[] bytes = new byte[count * 2];
            int bi = 0;
            for (int i = 0; i < count; i++)
            {
                // clamp
                float s = samples[i];
                if (s > 1f) s = 1f; else if (s < -1f) s = -1f;

                short v = (short)(s * short.MaxValue);
                bytes[bi++] = (byte)(v & 0xFF);
                bytes[bi++] = (byte)((v >> 8) & 0xFF);
            }
            return bytes;
        }

        private static ISampleProvider ToSampleProvider(IWaveProvider source, WaveFormat fmt)
        {
            // Common WASAPI loopback formats: IEEE float 32-bit stereo @ 44.1k/48k
            if (fmt.Encoding == WaveFormatEncoding.IeeeFloat)
            {
                if (fmt.BitsPerSample != 32)
                    throw new NotSupportedException($"Float capture with {fmt.BitsPerSample} bits is unexpected.");
                return new WaveToSampleProvider(source); // handles float providers too
            }

            // PCM int → float
            if (fmt.Encoding == WaveFormatEncoding.Pcm)
            {
                if (fmt.BitsPerSample == 16 || fmt.BitsPerSample == 24 || fmt.BitsPerSample == 32)
                {
                    return new WaveToSampleProvider(source);
                }
                throw new NotSupportedException($"Unsupported PCM bits: {fmt.BitsPerSample}");
            }

            // Fallback: let NAudio try to convert (most devices won't hit this).
            return new WaveToSampleProvider(source);
        }

        private static ISampleProvider EnsureMono(ISampleProvider provider)
        {
            if (provider.WaveFormat.Channels == 1)
                return provider;

            // Downmix N channels to mono with equal weights.
            // StereoToMonoSampleProvider expects a stereo input; for N>2, use MixingSampleProvider first.
            if (provider.WaveFormat.Channels == 2)
            {
                var stereo = provider;
                var stereoToMono = new StereoToMonoSampleProvider(stereo)
                {
                    LeftVolume = 0.5f,
                    RightVolume = 0.5f
                };
                return stereoToMono;
            }

            // N>2: mix down to stereo, then to mono
            var mixer = new MixingSampleProvider(Enumerable.Repeat(provider, provider.WaveFormat.Channels));
            var mixedStereo = new WdlResamplingSampleProvider(mixer, provider.WaveFormat.SampleRate); // no rate change, just ensure stability
            var toMono = new StereoToMonoSampleProvider(mixedStereo)
            {
                LeftVolume = 0.5f,
                RightVolume = 0.5f
            };
            return toMono;
        }
    }
}