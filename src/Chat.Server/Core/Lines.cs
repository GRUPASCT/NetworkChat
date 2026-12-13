using Chat.Protocol;

namespace Chat.Server.Core;

public static class Lines
{
    public static string JoinSucceeded()
    {
        return PacketSerializer.Serialize(PacketTypes.JoinResult, new JoinResult(true, null));
    }

    public static string JoinFailed(string error)
    {
        return PacketSerializer.Serialize(PacketTypes.JoinResult, new JoinResult(false, error));
    }

    public static string Message(ChatMessage message)
    {
        return PacketSerializer.Serialize(PacketTypes.Message, message);
    }

    public static string MessageEdited(ChatMessage message)
    {
        return PacketSerializer.Serialize(PacketTypes.MessageEdited, message);
    }

    public static string MessageDeleted(Guid id)
    {
        return PacketSerializer.Serialize(PacketTypes.MessageDeleted, new DeletedMessage(id));
    }

    public static string Users(IEnumerable<string> names)
    {
        return PacketSerializer.Serialize(PacketTypes.Users, new UserListUpdate(names.ToArray()));
    }

    public static string Notice(string text)
    {
        return PacketSerializer.Serialize(PacketTypes.Notice, new SystemNotice(text, DateTimeOffset.Now));
    }
}
