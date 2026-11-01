using System.Threading.Tasks;

namespace SipPhones
{
    public interface ICallAudioMediaStream
    {
        // SoftPhone starts the STT and audio capture
        Task StartMediaStream();

        // SoftPhone → AI (Agent voice)
        void WriteAgentStream(byte[] dataBuffer);

        // Customer voice → AI (via PJCall PCM)
        void WriteCustomerStream(byte[] dataBuffer);

        // Called when call ends
        void EndOfMediaStream();

        // SoftPhone flushes buffers
        void FlushAgentBuffer();
        void FlushCustomerBuffer();
    }
}