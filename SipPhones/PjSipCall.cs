namespace SipPhones
{
    public class PjSipCall : ICall
    {
        public int CallID { get; private set; }
        public string CallNumber { get; set; }

        public event OnAiChatResponseHandle OnAiChatResponse;
        public ICallAudioMediaStream CallAudioMediaStream { get; set; }

        public PjSipCall(int id, string number)
        {
            CallID = id;
            CallNumber = number;
        }


        public void RaiseAiChatResponse(string text, bool completed)
        {
            OnAiChatResponse?.Invoke(text, completed);
        }


        public void Answer(int statusCode = 200)
        {
#if DEBUG
            System.Console.WriteLine($"Answer 1: callId={CallID}, statusCode={statusCode}");
#endif
            PjWrapperApi.pj_request_answer(CallID, statusCode);
        }


        public void Answer()
        {
#if DEBUG
            System.Console.WriteLine($"Answer 2: callId={CallID}, statusCode=No status Code");
#endif

            Answer(200);
        }

    }
}