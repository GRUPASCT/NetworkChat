namespace Chat.Protocol;

public static class PacketTypes
{
    public const string Join = "join";
    public const string JoinResult = "join_result";
    public const string SendText = "send_text";
    public const string SendImage = "send_image";
    public const string EditMessage = "edit_message";
    public const string DeleteMessage = "delete_message";
    public const string Message = "message";
    public const string MessageEdited = "message_edited";
    public const string MessageDeleted = "message_deleted";
    public const string Users = "users";
    public const string Notice = "notice";
}
