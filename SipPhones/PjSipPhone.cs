using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using static PjWrapperApi;




namespace SipPhones
{
    public class PjSipPhone
    {
        private CallSession _session = new CallSession();
        public event Action<ICall> IncomingCall;
        public event Action<ICall> CallAnswered;
        public event Action<ICall> CallEnded;
        public event Action<ICall> MediaActive;

        private readonly PjWrapperApi.IncomingCallDelegate incomingCb;
        private readonly PjWrapperApi.CallStateDelegate stateCb;
        private readonly PjWrapperApi.CallMediaDelegate mediaCb;

        public bool IsRegistered => PjWrapperApi.pj_is_registered() == 1;
        private readonly ConcurrentDictionary<int, int> _pendingCallStates = new ConcurrentDictionary<int, int>();




        private PcmFrameCallback _pcmCallback;
        private ICall _currentCall;

        private static PjSipPhone _instance;

        public static PjSipPhone Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new PjSipPhone();
                }
                return _instance;
            }
        }


        //private readonly SynchronizationContext _uiContext;

        public bool Online { get; private set; } = false;

        private PjSipPhone()
        {
            incomingCb = OnIncomingCall;
            stateCb = OnCallState;
            mediaCb = OnCallMedia;

            //_uiContext = SynchronizationContext.Current; // ✅ CRITICAL
        }

        private void OnPcmFrame(int channel, IntPtr buffer, int samples)
        {
            if (buffer == IntPtr.Zero || samples <= 0)
                return;

            if (_currentCall == null)
                return;

            if (_isTransferring)
                return;

            if (_currentCall is PJCall pjCall)
            {
                pjCall.ProcessRemotePcm(buffer, samples);
            }
        }


        //private void OnPcmFrame(int channel, IntPtr buffer, int samples)
        //{
        //    if (buffer == IntPtr.Zero || samples <= 0)
        //        return;

        //    if (_currentCall == null)
        //        return;

        //    if (_isTransferring)
        //        return;

        //    var stream = _currentCall.CallAudioMediaStream;

        //    if (stream == null)
        //        return;

        //    if (samples > 1600)
        //        samples = 1600;

        //    if (samples < 80)
        //        return;

        //    short[] shortBuffer = new short[samples];
        //    Marshal.Copy(buffer, shortBuffer, 0, samples);

        //    byte[] pcm8k = new byte[shortBuffer.Length * 2];
        //    Buffer.BlockCopy(shortBuffer, 0, pcm8k, 0, pcm8k.Length);

        //    // 8k → 16k
        //    byte[] pcm16 = new byte[pcm8k.Length * 2];
        //    int o = 0;

        //    for (int i = 0; i < pcm8k.Length; i += 2)
        //    {
        //        byte lo = pcm8k[i];
        //        byte hi = pcm8k[i + 1];

        //        pcm16[o++] = lo;
        //        pcm16[o++] = hi;
        //        pcm16[o++] = lo;
        //        pcm16[o++] = hi;
        //    }

        //    stream.WriteCustomerStream(pcm16);
        //}

        public void Start(int transportProtocol, string inDevice, string outDevice, string user, string authID, string pass, string domain, int localListenPort, bool enableLogging, string[] codecs, string STUNServerDetail, bool useICE)
        {
            //PjWrapperApi.pj_set_on_incoming_call(incomingCb);
            //PjWrapperApi.pj_set_on_call_state(stateCb);
            //PjWrapperApi.pj_set_on_call_media(mediaCb);

            // instead of directly calling pj_set_on_incoming_call(incomingCb)
            PjWrapperApi.RegisterIncomingCallCallback(incomingCb);
            PjWrapperApi.RegisterCallStateCallback(stateCb);
            PjWrapperApi.RegisterCallMediaCallback(mediaCb);

            _pcmCallback = OnPcmFrame;   // keep reference!
            PjWrapperApi.RegisterPcmFrameCallback(_pcmCallback);

            int sipPort = 5060; // Default SIP port
            var sipServerParts = domain.Split(':');
            var _domain = sipServerParts[0];
            if (sipServerParts.Length > 1)
                int.TryParse(sipServerParts[1], out sipPort);


            int result = PjWrapperApi.pj_start(transportProtocol, inDevice, outDevice, user, authID, pass, _domain, sipPort, localListenPort, enableLogging, codecs, codecs.Length, STUNServerDetail, useICE);

            //_pcmCallback = OnPcmFrame;   // keep reference!
            //pj_set_on_pcm_frame(_pcmCallback);

            Online = (result == 0);


            if (Online)
            {
                StartSipThread();
            }


        }


        private BlockingCollection<Action> _sipQueue = new BlockingCollection<Action>();
        private Thread _sipThread;

        private void StartSipThread()
        {
            _sipThread = new Thread(() =>
            {
                SipPhonesHelper.KeepLogFile("✅ SIP thread started");

                // VERY IMPORTANT → register ONCE
                PjWrapperApi.pj_register_current_thread();

                foreach (var action in _sipQueue.GetConsumingEnumerable())
                {
                    try
                    {
                        action();
                    }
                    catch (Exception ex)
                    {
                        SipPhonesHelper.KeepLogFile("❌ SIP thread error: " + ex);
                    }
                }
            });

            _sipThread.IsBackground = true;
            _sipThread.Name = "SIP_THREAD";
            _sipThread.Start();
        }
        private void RunSip(Action action)
        {
            if (_sipQueue == null)
                return;

            _sipQueue.Add(action);
        }
        public void AnswerCallFromUI(int callId)
        {

            SipPhonesHelper.KeepLogFile($"AnswerCallFromUI: callId={callId}");


            RunSip(() =>
            {
                SipPhonesHelper.KeepLogFile("✅ Answer executed on SIP thread");

                PjWrapperApi.pj_request_answer(callId, 200);
            });


            //// ✅ this method runs in correct context
            ////PjWrapperApi.pj_answer_call(callId, 200);
            //lock (_sipLock)
            //{
            //    PjWrapperApi.pj_register_current_thread();
            //    PjWrapperApi.pj_request_answer(callId, 200); // Request to answer the call
            //}
        }

        private int _activeCallId = -1;
        private void OnIncomingCall(int callId, string from)
        {
            SipPhonesHelper.KeepLogFile($"OnIncomingCall ENTER callId={callId}");
            //_uiContext.Post(_ =>
            RunOnUI(() =>
            {


                SipPhonesHelper.KeepLogFile($"OnIncomingCall: callId={callId}, from={from ?? "(null)"}");
                //_activeCallId = callId;
                //_currentCall = new PJCall(this, callId, from);
                SipPhonesHelper.KeepLogFile($"✅ Incoming call CREATED ID={callId}");
                //IncomingCall?.Invoke(_currentCall);



                _currentCall = new PJCall(this, callId, from);
                _activeCallId = callId;

                IncomingCall?.Invoke(_currentCall);


                //}, null);
            });
        }

        public void Cancel(ICall call)
        {
            RunSip(() =>
            {
                if (call != null)
                {
                    //     PjWrapperApi.pj_register_current_thread();
                    PjWrapperApi.pj_request_answer(call.CallID, 487);
                }
            });
        }

        private bool IsCallValid(int callId)
        {
            if (callId < 0)
                return false;

            int slot = PjWrapperApi.pj_get_call_conf_slot(callId);

            return slot >= 0;
        }


        public void StartTransfer(string target)
        {
            if (_session.CallA < 0)
            {
                SipPhonesHelper.KeepLogFile("❌ No active call A");
                return;
            }

            SipPhonesHelper.KeepLogFile("➡️ Starting transfer");

            _session.IsInTransfer = true;
            _isTransferring = true;

            RunSip(() =>
            {

                //PjWrapperApi.pj_register_current_thread();

                int callId = _session.CallA;




                // ✅ STEP 1: HOLD (blocking)
                int holdRes = PjWrapperApi.pj_hold_call(callId);
                SipPhonesHelper.KeepLogFile($"✅ HOLD result: {holdRes}");

                //// ✅ STEP 2: WAIT λίγο να σταθεροποιηθεί
                //Thread.Sleep(300);

                // ✅ STEP 3: MAKE CALL B (after HOLD finishes)
                if (!target.StartsWith("sip:"))
                    target = $"sip:{target}";

                IntPtr uriPtr = IntPtr.Zero;

                try
                {
                    uriPtr = Marshal.StringToHGlobalAnsi(target);

                    int callB = PjWrapperApi.pj_make_call(target);

                    SipPhonesHelper.KeepLogFile($"📞 Calling B: {callB}");

                    _session.CallB = callB;
                }
                finally
                {
                    if (uriPtr != IntPtr.Zero)
                        Marshal.FreeHGlobal(uriPtr);
                }
            });

        }



        public void CompleteTransfer(string targetUri)
        {
            if (_session.CallA < 0 || _session.CallB < 0)
            {
                SipPhonesHelper.KeepLogFile("❌ Cannot complete transfer");
                return;
            }

            SipPhonesHelper.KeepLogFile("✅ Completing transfer (bridge)");
            RunSip(() =>

                {


                    try
                    {
                        int callA = _session.CallA;
                        int callB = _session.CallB;

                        Task.Delay(100); // or even 100ms

                        // ✅ Build target SIP URI from Call B
                        //string targetUri = PjWrapperApi.GetRemoteUri(callB);

                        SipPhonesHelper.KeepLogFile($"📞 Transfer target: {targetUri}");

                        // ✅ TRANSFER A → B
                        int res = PjWrapperApi.pj_call_xfer_replaces(callA, callB);

                        SipPhonesHelper.KeepLogFile($"✅ call_xfer result: {res}");
                    }
                    catch (Exception ex)
                    {
                        SipPhonesHelper.KeepLogFile("❌ Transfer failed: " + ex.Message);
                    }

                    _session.CallA = -1;
                    _session.CallB = -1;
                    _session.IsInTransfer = false;

                });

        }

        public void CancelTransfer()
        {
            SipPhonesHelper.KeepLogFile("❌ Cancel transfer");

            RunSip(() =>
            {
                //PjWrapperApi.pj_register_current_thread();
                if (_session.CallB >= 0)
                {
                    PjWrapperApi.pj_hangup_call(_session.CallB);
                    _session.CallB = -1;
                }
                if (_session.CallA >= 0)
                {
                    PjWrapperApi.pj_unhold_call(_session.CallA);
                }
                //_session.IsInTransfer = false;

                //if (_session.CallB >= 0)
                //    PjWrapperApi.pj_hangup_call(_session.CallB);

                // ✅ RETURN TO A
                //PjWrapperApi.pj_unhold_call(_session.CallA);

                //_session.CallB = -1;
                _session.IsInTransfer = false;
                _isTransferring = false;
            });
        }

        public Action<Action> DispatchToUI { get; set; }

        private void RunOnUI(Action action)
        {
            if (DispatchToUI != null)
            {
                DispatchToUI(action);
            }
            else
            {
                SipPhonesHelper.KeepLogFile(
                    "WARNING: UI dispatcher not configured.");

                // Do not execute UI callbacks on the SIP thread.
            }
        }

        private void OnCallState(int callId, int state)
        {
            SipPhonesHelper.KeepLogFile($"STATE RAW: callId={callId} state={state}");

            _pendingCallStates[callId] = state;

            //_uiContext.Post(_ =>
            RunOnUI(() =>
            {


                SipPhonesHelper.KeepLogFile($"[PJSIP] Call state changed: {callId}, state={state}");

                //var call = new PjSipCall(callId, "");

                //var call = _currentCall;
                //if (call == null)
                ICall call = _currentCall;
                //if (call == null || call.CallID !=callId) 
                //{
                //    Console.WriteLine("❌ No active call object");
                //    return;
                //}


                if (state == 5) // PJSIP_INV_STATE_CONFIRMED
                {


                    SipPhonesHelper.KeepLogFile("BEFORE pj_dump_call_media");
                    PjWrapperApi.pj_dump_call_media(callId);
                    SipPhonesHelper.KeepLogFile("AFTER pj_dump_call_media");

                    if (_isTransferring)
                    {

                        SipPhonesHelper.KeepLogFile($"[STATE] Ignored CallAnswered during transfer for callId={callId}");
                        return;
                    }

                    SipPhonesHelper.KeepLogFile($"✅ Call CONFIRMED (safe): {callId}");



                    if (_session.CallA == -1)
                    {
                        _session.CallA = callId;
                        SipPhonesHelper.KeepLogFile("✅ Call A confirmed");
                    }
                    else if (_session.CallB == -1)
                    {
                        _session.CallB = callId;
                        SipPhonesHelper.KeepLogFile("✅ Call B confirmed");
                    }


                    //_activeCallId = callId;

                    //// ✅ Create REAL call object here
                    //_currentCall = new PJCall(this, callId, "");



                    CallAnswered?.Invoke(_currentCall);
                    //return;
                    ////if (callId != _activeCallId)
                    ////    return;

                    ////CallAnswered?.Invoke(call);
                }
                else if (state == 6) // PJSIP_INV_STATE_DISCONNECTED
                {
                    SipPhonesHelper.KeepLogFile($"[DISCONNECTED] callId={callId}");

                    if (callId == _session.CallA)
                        _session.CallA = -1;

                    if (callId == _session.CallB)
                        _session.CallB = -1;

                    _session.IsInTransfer = false;

                    ICall endedCall = _currentCall;

                    if (endedCall == null || endedCall.CallID != callId)
                    {
                        SipPhonesHelper.KeepLogFile($"[DISCONNECTED] No matching call object. " + $"Expected={callId}, Actual={endedCall?.CallID}");
                        return;
                    }

                    _currentCall = null;
                    _activeCallId = -1;

                    try
                    {
                        SipPhonesHelper.KeepLogFile($"[DISCONNECTED] BEFORE CallEnded: {callId}");

                        CallEnded?.Invoke(endedCall);

                        SipPhonesHelper.KeepLogFile($"[DISCONNECTED] AFTER CallEnded: {callId}");
                    }
                    catch (Exception ex)
                    {
                        SipPhonesHelper.KeepLogFile($"[DISCONNECTED] CallEnded exception: {ex}");
                    }
                }
                //else
                //if (state == 6) // PJSIP_INV_STATE_DISCONNECTED
                //{

                //    SipPhonesHelper.KeepLogFile($"❌ Call disconnected: {callId}");


                //    if (callId == _session.CallA)
                //        _session.CallA = -1;

                //    if (callId == _session.CallB)
                //        _session.CallB = -1;

                //    _session.IsInTransfer = false;


                //    if (_currentCall != null && _currentCall.CallID == callId)
                //    {
                //        _currentCall = null;
                //        _activeCallId = -1;
                //    }

                //    //_isTransferring = false; // Reset transfer flag on call end
                //    CallEnded?.Invoke(call);
                //}
                //}, null);
            });
        }

        private void OnCallMedia(int callId)
        {



            //                if (callId != _activeCallId)
            //            {
            //#if DEBUG
            //                Console.WriteLine($"[MEDIA] Ignored stale callId={callId}, active={_activeCallId}");
            //#endif
            //                return;
            //            }


            SipPhonesHelper.KeepLogFile($"[MEDIA] call {callId} → connecting audio");

            if (_isTransferring && callId == _session.CallA)
                return;

            SipPhonesHelper.KeepLogFile($"[PJSIP] Media active for call {callId}");
            //RunSip(() =>
            //{
            //PjWrapperApi.pj_register_current_thread();

            PjWrapperApi.pj_connect_call_audio(callId);
            //});

            if (_activeCallId < 0)
            {

                SipPhonesHelper.KeepLogFile($"[MEDIA] Setting activeCallId from media: {callId}");
                _activeCallId = callId;
            }

            //_uiContext.Post(_ =>
            RunOnUI(() =>
            {
                if (_currentCall != null && _currentCall.CallID == callId)
                {

                    // ✅ Raise media active event to SoftPhone
                    MediaActive?.Invoke(new PJCall(this, callId, ""));
                }
                //}, null);
            });
        }




        //        private void OnCallMedia(int callId)
        //        {
        //#if DEBUG
        //            System.Diagnostics.Debug.WriteLine($"[PJSIP] Media active for call {callId}");
        //#endif

        //            PjWrapperApi.pj_connect_call_audio(callId);
        //        }
        public void SetAudioDevices(int inputIndex, int outputIndex)
        {
            RunSip(() =>
            {
                //PjWrapperApi.pj_register_current_thread();
                PjWrapperApi.pj_set_audio_devices(inputIndex, outputIndex);
            });
        }

        public Task<ICall> MakeCallAsync(string uri, ICallAudioMediaStream stream)
        {
            var tcs = new TaskCompletionSource<ICall>(TaskCreationOptions.RunContinuationsAsynchronously);

            if (!Online || !IsRegistered)
            {
                tcs.TrySetResult(null);
                return tcs.Task;
            }

            RunSip(() =>
            {
                try
                {
                    SipPhonesHelper.KeepLogFile($"MakeCallAsync: calling {uri}");

                    int id = PjWrapperApi.pj_make_call(uri);

                    if (id < 0)
                    {
                        SipPhonesHelper.KeepLogFile($"MakeCallAsync failed: id={id}");

                        tcs.TrySetResult(null);
                        return;
                    }

                    var call = new PJCall(this, id, uri, stream);

                    _currentCall = call;
                    _activeCallId = id;
                    if (_pendingCallStates.TryRemove(id, out int state))
                    {
                        SipPhonesHelper.KeepLogFile($"Early state received: callId={id}, state={state}");
                    }
                    SipPhonesHelper.KeepLogFile($"MakeCallAsync created call ID={id}");

                    tcs.TrySetResult(call);
                }
                catch (Exception ex)
                {
                    SipPhonesHelper.KeepLogFile($"MakeCallAsync exception: {ex}");

                    tcs.TrySetException(ex);
                }
            });

            return tcs.Task;
        }


        public ICall MakeCall(string uri, ICallAudioMediaStream stream)
        {
            if (!Online || !IsRegistered)
            {
                SipPhonesHelper.KeepLogFile($"MakeCall rejected: Online={Online}, Registered={IsRegistered}");
                return null;
            }

            int id = -1;
            Exception error = null;

            //using var done = new ManualResetEventSlim(false);

            //RunSip(() =>
            //{
            //    try
            //    {
            //        SipPhonesHelper.KeepLogFile("MakeCall: SIP thread entered");

            //        id = PjWrapperApi.pj_make_call(uri);

            //        SipPhonesHelper.KeepLogFile(                        $"MakeCall: native returned {id}");
            //    }
            //    catch (Exception ex)
            //    {
            //        error = ex;
            //        SipPhonesHelper.KeepLogFile(                        $"MakeCall exception: {ex}");
            //    }
            //    finally
            //    {
            //        done.Set();
            //    }
            //});
            using (var done = new ManualResetEventSlim(false))
            {
                RunSip(() =>
                {
                    try
                    {
                        SipPhonesHelper.KeepLogFile("MakeCall: SIP thread entered");

                        id = PjWrapperApi.pj_make_call(uri);

                        SipPhonesHelper.KeepLogFile($"MakeCall: native returned {id}");
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                        SipPhonesHelper.KeepLogFile($"MakeCall exception: {ex}");
                    }
                    finally
                    {
                        done.Set();
                    }
                });

                if (!done.Wait(TimeSpan.FromSeconds(10)))
                {
                    SipPhonesHelper.KeepLogFile("MakeCall TIMEOUT: SIP thread did not finish.");

                    return null;
                }
            }

            if (error != null || id < 0)
                return null;

            _currentCall = new PJCall(this, id, uri, stream);
            _activeCallId = id;

            return _currentCall;
        }

        //public ICall MakeCall(string uri, ICallAudioMediaStream stream)
        //{
        //    if (!IsRegistered)
        //        return null;

        //    //int id = PjWrapperApi.pj_make_call(uri);
        //    int id = -1;

        //    var done = new ManualResetEvent(false);

        //    RunSip(() =>
        //    {
        //        ////PjWrapperApi.pj_register_current_thread();
        //        //id = PjWrapperApi.pj_make_call(uri);
        //        //done.Set();




        //        SipPhonesHelper.KeepLogFile($"✅ MakeCall on SIP thread: {uri}");

        //        IntPtr uriPtr = IntPtr.Zero;

        //        try
        //        {
        //            uriPtr = Marshal.StringToHGlobalAnsi(uri);

        //            SipPhonesHelper.KeepLogFile("Before native");

        //            id = PjWrapperApi.pj_make_call(uri);

        //            SipPhonesHelper.KeepLogFile($"After native {id}");
        //        }
        //        finally
        //        {
        //            if (uriPtr != IntPtr.Zero)
        //                Marshal.FreeHGlobal(uriPtr);
        //        }

        //        done.Set();


        //    });

        //    done.WaitOne(); // Wait for the SIP thread to complete the call initiation


        //    if (id < 0)
        //    {
        //        // PJ_EBUSY or other error
        //        return null;
        //    }

        //    _currentCall = new PJCall(this, id, uri, stream);
        //    _activeCallId = id;
        //    _currentCall.CallAudioMediaStream = stream;
        //    return _currentCall;
        //}
        public void Reject(ICall call)
        {
            if (call != null)
                PjWrapperApi.pj_request_answer(call.CallID, 486);
        }

        //public Task Answer(ICall call) =>
        //    Task.Run(() => PjWrapperApi.pj_request_answer(call.CallID, 200));
        private volatile bool _isTransferring = false;
        public bool IsInTransfer => _isTransferring;

        public void Answer(ICall call)
        {

            if (_isTransferring)   // ✅ CRITICAL
                return;


            if (call == null) return;
            RunSip(() =>
            {
                //PjWrapperApi.pj_register_current_thread();
                //PjWrapperApi.pj_answer_call(call.CallID, 200);
                PjWrapperApi.pj_request_answer(call.CallID, 200); // Request to answer the call
            });
        }




        public void Hangup(ICall call)
        {
            if (_isTransferring) return;
            if (call == null)
                return;
            int callId = call.CallID;

            if (callId < 0)
                return;

            RunSip(() =>
            {

                int state = PjWrapperApi.pj_get_call_state_safe(callId);



                if (state == -1)
                {
                    SipPhonesHelper.KeepLogFile("⚠️ Call no longer exists");
                    return;
                }
                SipPhonesHelper.KeepLogFile($"Call state = {state}");


                //if (state >= 5) // CALLING / EARLY
                //{
                //    SipPhonesHelper.KeepLogFile("📴 Cancelling outgoing call (early state)");

                //    return;
                //}


                SipPhonesHelper.KeepLogFile($"✅ Hanging up/cancelling call {callId}");
                PjWrapperApi.pj_hangup_call(callId);




            });
            //PjWrapperApi.pj_hangup_call(call.CallID);
        }
        //public void Hold(ICall call) =>
        //    PjWrapperApi.pj_hold_call(call.CallID);

        //public void Hold(ICall call)
        //{
        //    PjWrapperApi.pj_register_current_thread();  // ✅ ALWAYS HERE

        //    PjWrapperApi.pj_hold_call(call.CallID);
        //}

        public void Unhold(ICall call)
        {


            RunSip(() =>
            {
                // PjWrapperApi.pj_register_current_thread();  // ✅ ALWAYS HERE
                PjWrapperApi.pj_unhold_call(call.CallID);
            });

            //PjWrapperApi.pj_unhold_call(call.CallID); 
        }

        //public async Task Transfer(ICall call, string target) =>
        //    await Task.Run(() => PjWrapperApi.pj_blind_transfer(call.CallID, target));



        //public async Task TransferSafe(ICall call, string target)
        //{


        //    try
        //    {
        //        PjWrapperApi.pj_register_current_thread();

        //        if (!target.StartsWith("sip:"))
        //            target = $"sip:{target}@your-domain";

        //        PjWrapperApi.pj_blind_transfer(call.CallID, target);
        //    }
        //    finally
        //    {

        //    }
        //}

        //        public void Transfer(ICall call, string target)
        //        {
        //            if (call == null) return;
        //            _isTransferring = true; // Set flag to prevent concurrent operations
        //            if (!target.StartsWith("sip:"))
        //                target = $"sip:{target}";



        //            int reg = PjWrapperApi.pj_register_current_thread();
        //            if (reg != 0)
        //            {
        //#if DEBUG
        //                Console.WriteLine($"Thread register failed: {reg}");
        //#endif
        //                return;
        //            }

        //            int res = PjWrapperApi.pj_blind_transfer(call.CallID, target);
        //#if DEBUG
        //            Console.WriteLine($"Transfer result: {res}");
        //#endif
        //        }

    }

}


class CallSession
{
    public int CallA = -1;   // incoming
    public int CallB = -1;   // outgoing
    public bool IsInTransfer = false;
    public string TransferTarget;
}