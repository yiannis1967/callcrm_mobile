
using SipPhones.Interop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;




public static class PjWrapperApi
{

#if ANDROID
    private const string PjLibrary = "libpjwrapper.so";
#else
    private const string PjLibrary = "pjwrapper.dll";
#endif

    // Keep delegates alive to prevent GC collecting them while native holds a function pointer
    public static IncomingCallDelegate IncomingCallCb;
    public static CallStateDelegate CallStateCb;
    public static CallMediaDelegate CallMediaCb;
    public static PcmFrameCallback PcmFrameCb;
    public static LogCallback LogCb;

    // Delegates: use Cdecl to match native exports
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void IncomingCallDelegate(int callId, [MarshalAs(UnmanagedType.LPStr)] string from);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void CallStateDelegate(int callId, int state);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void CallMediaDelegate(int callId);

    // PCM callback: buffer pointer; managed code can Marshal.Copy or use unsafe code to read
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void PcmFrameCallback(int channel, IntPtr buffer, int samples);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void LogCallback([MarshalAs(UnmanagedType.LPStr)] string message);

    // Callback registration (native)
    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pj_set_on_incoming_call(IncomingCallDelegate cb);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pj_set_on_call_state(CallStateDelegate cb);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pj_set_on_call_media(CallMediaDelegate cb);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pj_set_on_pcm_frame(PcmFrameCallback cb);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    private static extern void set_managed_log_callback(LogCallback cb);

    // Public helpers that keep delegates referenced to avoid GC
    public static void RegisterIncomingCallCallback(IncomingCallDelegate cb)
    {
        IncomingCallCb = cb;
        pj_set_on_incoming_call(IncomingCallCb);
    }

    public static void RegisterCallStateCallback(CallStateDelegate cb)
    {
        CallStateCb = cb;
        pj_set_on_call_state(CallStateCb);
    }

    public static void RegisterCallMediaCallback(CallMediaDelegate cb)
    {
        CallMediaCb = cb;
        pj_set_on_call_media(CallMediaCb);
    }

    public static void RegisterPcmFrameCallback(PcmFrameCallback cb)
    {
        PcmFrameCb = cb;
        pj_set_on_pcm_frame(PcmFrameCb);
    }

    public static void RegisterLogCallback(LogCallback cb)
    {
        LogCb = cb;
        set_managed_log_callback(LogCb);
    }

    // Startup / Shutdown
    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern int pj_start(
        int transportProtocol,
        [MarshalAs(UnmanagedType.LPStr)] string inDevice,
        [MarshalAs(UnmanagedType.LPStr)] string outDevice,
        [MarshalAs(UnmanagedType.LPStr)] string sipUser,
        [MarshalAs(UnmanagedType.LPStr)] string sipAuthId,
        [MarshalAs(UnmanagedType.LPStr)] string sipPass,
        [MarshalAs(UnmanagedType.LPStr)] string sipDomain,
        int sipPort,
        int localListenPort,
        [MarshalAs(UnmanagedType.Bool)] bool enableLogging,
        [MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPStr)] string[] codecs,
        int codecCount,
        [MarshalAs(UnmanagedType.LPStr)] string STUNServerDetail,
        [MarshalAs(UnmanagedType.Bool)] bool useICE)
        ;

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pj_wrapper_shutdown();

    // Call Control
    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern int pj_make_call(string uri);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_answer_call(int callId, int code);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_hangup_call(int callId);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_hold_call(int callId);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_unhold_call(int callId);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern int pj_blind_transfer(int callId, [MarshalAs(UnmanagedType.LPStr)] string target);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pj_connect_call_audio(int callId);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_set_audio_devices(int inputDeviceIndex, int outputDeviceIndex);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern void pj_enable_file_logging([MarshalAs(UnmanagedType.LPStr)] string path);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_probe_audio_devices();

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_is_registered();

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_change_audio_devices([MarshalAs(UnmanagedType.LPStr)] string inDevice, [MarshalAs(UnmanagedType.LPStr)] string outDevice);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_register_current_thread();

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pj_request_answer(int callId, int code);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_get_call_conf_slot(int callId);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_conf_connect(int srcSlot, int dstSlot);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_conf_disconnect(int srcSlot, int dstSlot);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_call_xfer(int call_id, string dest);


    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_call_xfer_replaces(int callA, int callB);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr pj_get_call_remote_uri(int callId);

    public static string GetRemoteUri(int callId)
    {
        IntPtr ptr = pj_get_call_remote_uri(callId);
        return Marshal.PtrToStringAnsi(ptr);
    }

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_get_call_state(int callId);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pj_get_call_state_safe(int callId);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pj_dump_call_media(int callId);

    [DllImport(PjLibrary, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern int pj_initialize([MarshalAs(UnmanagedType.LPStr)] string STUNServer, [MarshalAs(UnmanagedType.I1)] bool useICE, [MarshalAs(UnmanagedType.I1)] bool enableLogging);


    //public static List<PjAudioDevice> GetAudioDevices()
    public static List<PjAudioDevice> GetAudioDevices(string stunServer, bool useICE, bool enableLogging)
    {
        //int result = pj_initialize(stunServer, useICE, enableLogging);

        //if (result != 0)
        //{
        //    throw new InvalidOperationException($"PJSIP initialization failed: {result}");
        //}

        var devices = new PjAudioDevice[128];




        int count = PjNative.pj_get_audio_devices_PJMEDIA(devices, devices.Length);

        if (count <= 0)
            return new List<PjAudioDevice>();

        return devices.Take(count).ToList();
    }
#if WINDOWS
public static void InitializeNativeLibrary()
{
    NativeLibrary.SetDllImportResolver(
        typeof(PjWrapperApi).Assembly,
        (libraryName, assembly, searchPath) =>
        {
            if (libraryName.Equals(
                PjLibrary,
                StringComparison.OrdinalIgnoreCase))
            {
                return NativeLibrary.Load(
                    @"D:\CallerIDApp\NativeDLLs\pjwrapper.dll");
            }

            return IntPtr.Zero;
        });
}
#endif

}