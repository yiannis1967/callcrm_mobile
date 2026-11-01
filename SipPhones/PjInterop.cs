using System;
using System.Runtime.InteropServices;

namespace SipPhones.Interop   // ✅ adjust namespace to your project
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    public struct PjAudioDevice
    {
        public int index;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string name;

        public int has_input;
        public int has_output;
    }

    internal static class PjNative
    {
        private const string DllName = "pjwrapper"; // pjwrapper.dll

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int pj_get_audio_devices_PJMEDIA(
            [Out] PjAudioDevice[] devices,
            int maxCount
        );

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int pj_set_audio_devices(
            int inputDev,
            int outputDev
        );
    }
}