using System;
using System.Runtime.InteropServices;

public class PjsipPcmTap
{
    public Action<short[], int> OnAgentPcm;
    public Action<short[], int> OnCustomerPcm;

    // Native delegates


    private Native.NativePcmDelegate _agentCb;
    private Native.NativePcmDelegate _customerCb;

    public PjsipPcmTap()
    {
        // Prevent GC
        _agentCb = OnAgentPcmInternal;
        _customerCb = OnCustomerPcmInternal;

        Native.SetAudioCallbacks(_agentCb, _customerCb);
    }

    private void OnAgentPcmInternal(IntPtr pcmPtr, int samples)
    {
        if (OnAgentPcm == null || samples <= 0)
            return;

        short[] pcm = new short[samples];
        Marshal.Copy(pcmPtr, pcm, 0, samples);
        OnAgentPcm(pcm, samples);
    }

    private void OnCustomerPcmInternal(IntPtr pcmPtr, int samples)
    {
        if (OnCustomerPcm == null || samples <= 0)
            return;

        short[] pcm = new short[samples];
        Marshal.Copy(pcmPtr, pcm, 0, samples);
        OnCustomerPcm(pcm, samples);
    }

    public void Start()
    {
        // Nothing needed – Native tap delivers PCM automatically
    }

    public void Stop()
    {
        // Nothing needed – native tap stops when call ends
    }
}

public static class Native
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void NativePcmDelegate(IntPtr pcm, int samples);

    [DllImport("CallCRM.Native.dll", CallingConvention = CallingConvention.Cdecl)]
    public static extern void SetAudioCallbacks(NativePcmDelegate agentCb, NativePcmDelegate custCb);
}
//using pj;
//using System;
//using System.Threading.Tasks;

//public class PjsipPcmTap
//{
//    private AudioMediaRecorder _recorder;
//    private AudioMedia _source;
//    private byte[] _buffer = new byte[4096];

//    public Action<byte[]> OnPcmFrame;

//    public void Start(AudioMedia source)
//    {
//        _source = source;

//        _recorder = new AudioMediaRecorder();

//        // "!buffer:" -> tells PJSIP not to write a file, but keep PCM in RAM
//        _recorder.CreateRecorder("!buffer:");

//        // connect remote audio to recorder
//        _source.startTransmit(_recorder);

//        // polling thread
//        Task.Run(async () =>
//        {
//            while (_recorder != null)
//            {
//                int bytes = _recorder.GetCapturedData(_buffer, _buffer.Length);

//                if (bytes > 0)
//                {
//                    var pcm = new byte[bytes];
//                    Buffer.BlockCopy(_buffer, 0, pcm, 0, bytes);
//                    OnPcmFrame?.Invoke(pcm);
//                }

//                await Task.Delay(10);
//            }
//        });
//    }

//    public void Stop()
//    {
//        try { _source?.stopTransmit(_recorder); } catch { }
//        try { _recorder?.Dispose(); } catch { }

//        _recorder = null;
//        _source = null;
//    }
//}