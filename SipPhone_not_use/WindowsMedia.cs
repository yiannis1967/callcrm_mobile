using NAudio.CoreAudioApi;
using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SipPhone
{
    /// <MetaDataID>{9071042b-27f5-42fc-9bb5-8636d10efb48}</MetaDataID>
    public class WindowsMedia
    {
        public static List<MMDevice> GetAudioInDevices()
        {
            var audioInDevices = new List<MMDevice>();
            var enumerator = new MMDeviceEnumerator();
            //cycle through all audio devices
            for (int i = 0; i < WaveIn.DeviceCount; i++)
                audioInDevices.Add(enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active)[i]);
            //clean up
            enumerator.Dispose();
            return audioInDevices;
        }

        public static List<MMDevice> GetAudioOutDevices()
        {
            var audioOutDevices = new List<MMDevice>();

            MMDeviceEnumerator enumerator = new MMDeviceEnumerator();
            for (int i = 0; i < WaveOut.DeviceCount; i++)
                audioOutDevices.Add(enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)[i]);
            //clean up
            enumerator.Dispose();
            return audioOutDevices;
        }
    }
}
