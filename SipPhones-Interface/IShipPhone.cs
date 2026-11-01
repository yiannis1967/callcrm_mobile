using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SipPhones
{
    /// <MetaDataID>{8d51e0e9-b8c8-4040-b81a-c466e2b24b77}</MetaDataID>
    public interface IShipPhone
    {


        bool Online { get; }
        bool IsCallActive { get; }
        bool IsOnHold { get; }
        string CallingNumber { get; }

        Task AnswerIncomingCall();
        void Cancel();
        
        
        //void HangUp();
        ICall MakeCall(string callerId, ICallAudioMediaStream callAudioMediaStream=null);

        Task TransferCall(ICall call, string callerId);
        void Reject(ICall call);
        void HangUp(ICall call);
        void Stop();
        void HoldCall();
        void ResumeCall();

        event Func<ICall, bool> IncomingCall;
        event Func<ICall, bool> EndOfCall;
        event Func<ICall, bool> CallAnswered;

        

    }
    public interface ISipSettings
    {
        string GetPropertyValue(string propertyName);
    }


    public interface ICallAudioMediaStream
    {
        Task StartMediaStream();
        void WriteAgentStream(byte[] dataBuffer);

        void WriteCustomerStream(byte[] dataBuffer);

        void EndOfMediaStream();

        void FlushAgentBuffer();
        void FlushCustomerBuffer();

    }

    public delegate void OnAiChatResponseHandle(string responsePart, bool isCompleted);



    /// <MetaDataID>{a0825f7e-ae1e-4dbc-b4e7-b4b8b20aa091}</MetaDataID>
    public interface ICall
    {
        string CallNumber { get; set; }
        string CallID { get; }

        event OnAiChatResponseHandle OnAiChatResponse;

        ICallAudioMediaStream CallAudioMediaStream { get; set; }
    }
    
    public interface ICodec
    {
        string Name { get; }
        string NameType { get; }
        int Priority { get; }
        bool IsEnabled { get; }

    }
}
