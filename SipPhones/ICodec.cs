namespace SipPhones
{
    public interface ICodec
    {
        string Name { get; }
        string NameType { get; }
        int Priority { get; }
        bool IsEnabled { get; }
    }


}
