namespace Chat.Protocol;

public enum MessageKind
{
    Text,
    Image
}

public sealed record ChatMessage(
    Guid Id,
    string Sender,
    DateTimeOffset Time,
    MessageKind Kind,
    string? Text,
    string? ImageName,
    string? ImageBase64,
    bool Edited,
    bool IsHistory);

public sealed record JoinRequest(string Name);

public sealed record JoinResult(bool Success, string? Error);

public sealed record SendTextRequest(string Text);

public sealed record SendImageRequest(string FileName, string ImageBase64);

public sealed record EditMessageRequest(Guid Id, string Text);

public sealed record DeleteMessageRequest(Guid Id);

public sealed record DeletedMessage(Guid Id);

public sealed record UserListUpdate(string[] Users);

public sealed record SystemNotice(string Text, DateTimeOffset Time);
