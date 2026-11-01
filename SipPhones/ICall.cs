namespace SipPhones
{
    public interface ICall
    {
        int CallID { get;  set; }

    
        string CallNumber { get; set; }

        event OnAiChatResponseHandle OnAiChatResponse;
        ICallAudioMediaStream CallAudioMediaStream { get; set; }

        void Answer();
    }
    public delegate void OnAiChatResponseHandle(string responsePart, bool isCompleted);
}