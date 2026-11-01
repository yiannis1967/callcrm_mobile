using System;
using System.Linq;
using SipPhones.Interop;
using NAudio.CoreAudioApi;

namespace SipPhones
{
    public static class AudioDeviceManager
    {
        public static (int input, int output) ResolveSelectedDeviceIndices(MMDevice audioInDevice, MMDevice audioOutDevice)
        {
            if (audioInDevice == null || audioOutDevice == null)
                return (-1, -1);

            var pjDevices = new PjAudioDevice[32];
            int count = PjNative.pj_get_audio_devices_PJMEDIA(pjDevices, pjDevices.Length);

            if (count <= 0)
                return (-1, -1);

            string inTarget = Normalize(audioInDevice.FriendlyName);
            string outTarget = Normalize(audioOutDevice.FriendlyName);

            int inIndex = -1;
            int outIndex = -1;

            bool isHandsFreeInput = audioInDevice.FriendlyName.Contains("Headset".ToLower()) || audioInDevice.FriendlyName.Contains("Hands-Free".ToLower());




            foreach (var d in pjDevices.Take(count))
            {
                bool isHandsFreeOutput = d.name.Contains("Headset") || d.name.Contains("Hands-Free");
                string pjName = Normalize(d.name);

                string name = d.name;
                if (d.has_input != 0 && inIndex < 0)
                {
                    if (name == audioInDevice.FriendlyName)
                        inIndex = d.index;
                }
                if (d.has_output != 0 && outIndex < 0)
                {
                    if (name == audioOutDevice.FriendlyName)
                        outIndex = d.index;
                }
                //if (d.has_input != 0 && inIndex < 0)
                //{
                //    if (pjName.Contains(inTarget) || inTarget.Contains(pjName))
                //        inIndex = d.index;
                //}

                //if (d.has_output != 0 && outIndex < 0)
                //{
                //    if (pjName.Contains(outTarget) || outTarget.Contains(pjName))
                //        outIndex = d.index;
                //}
            }

            return (inIndex, outIndex);
        }

        private static string Normalize(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            string n = name.ToLowerInvariant();

            string[] junk =
            {
                "microphone", "mic", "speakers", "speaker",
                "headset", "hands-free", "handsfree",
                "stereo", "audio", "communications",
                "device", "default", "usb", "wasapi", "headphones"
            };

            foreach (var j in junk)
                n = n.Replace(j, "");

            return n.Trim();
        }
    }
}