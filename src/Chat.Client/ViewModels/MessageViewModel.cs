using System.Windows.Media;
using Chat.Client.Infrastructure;
using Chat.Protocol;

namespace Chat.Client.ViewModels;

public sealed class MessageViewModel : ObservableObject
{
    private string? _text;
    private bool _edited;

    private MessageViewModel(Guid id, string sender, DateTimeOffset time, MessageKind kind, bool isSystem, bool canModify)
    {
        Id = id;
        Sender = sender;
        Time = time;
        Kind = kind;
        IsSystem = isSystem;
        CanModify = canModify;
    }

    public Guid Id { get; }

    public string Sender { get; }

    public DateTimeOffset Time { get; }

    public MessageKind Kind { get; }

    public bool IsSystem { get; }

    public bool CanModify { get; }

    public string? ImageName { get; private init; }

    public byte[]? ImageBytes { get; private init; }

    public ImageSource? Image { get; private init; }

    public string? Text
    {
        get => _text;
        private set => Set(ref _text, value);
    }

    public bool Edited
    {
        get => _edited;
        private set => Set(ref _edited, value);
    }

    public string TimeText => Time.ToLocalTime().ToString("HH:mm:ss");

    public string SystemLine => $"[{TimeText}] {Text}";

    public bool IsRegular => !IsSystem;

    public bool IsText => !IsSystem && Kind == MessageKind.Text;

    public bool IsImage => !IsSystem && Kind == MessageKind.Image;

    public bool CanEdit => CanModify && Kind == MessageKind.Text;

    public bool HasImage => Image is not null;

    public bool ImageMissing => IsImage && Image is null;

    public static MessageViewModel CreateSystem(string text, DateTimeOffset time)
    {
        return new MessageViewModel(Guid.Empty, string.Empty, time, MessageKind.Text, true, false) { Text = text };
    }

    public static MessageViewModel FromChat(ChatMessage message, bool canModify, byte[]? imageBytes, ImageSource? image)
    {
        return new MessageViewModel(message.Id, message.Sender, message.Time, message.Kind, false, canModify)
        {
            Text = message.Text,
            Edited = message.Edited,
            ImageName = message.ImageName,
            ImageBytes = imageBytes,
            Image = image
        };
    }

    public void ApplyEdit(ChatMessage message)
    {
        Text = message.Text;
        Edited = message.Edited;
    }
}
