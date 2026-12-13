namespace Chat.Server.Core;

public sealed class ChatRuleException : Exception
{
    public ChatRuleException(string message) : base(message)
    {
    }
}
