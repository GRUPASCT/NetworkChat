using Chat.Protocol;
using Chat.Server.Storage;

namespace Chat.Server.Core;

public sealed class ChatRoom
{
    private const int MaxNameLength = 32;
    private const int MaxTextLength = 4000;

    private readonly IMessageStore _messages;
    private readonly IImageStore _images;
    private readonly object _sync = new();
    private readonly List<IChatClient> _clients = new();
    private readonly Dictionary<Guid, IChatClient> _owners = new();

    public ChatRoom(IMessageStore messages, IImageStore images)
    {
        _messages = messages;
        _images = images;
    }

    public string? TryJoin(IChatClient client, string? rawName)
    {
        var name = rawName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return "Имя пользователя не может быть пустым";
        }

        if (name.Length > MaxNameLength)
        {
            return $"Имя пользователя не должно быть длиннее {MaxNameLength} символов";
        }

        lock (_sync)
        {
            if (_clients.Any(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                return "Это имя уже используется другим участником";
            }

            client.Name = name;
            client.Send(Lines.JoinSucceeded());
            foreach (var message in _messages.GetAll())
            {
                client.Send(Lines.Message(ForHistory(message)));
            }

            _clients.Add(client);
            BroadcastLocked(Lines.Notice($"{name} подключился к чату"));
            BroadcastUsersLocked();
        }

        return null;
    }

    public void Leave(IChatClient client)
    {
        lock (_sync)
        {
            if (!_clients.Remove(client))
            {
                return;
            }

            var owned = _owners.Where(pair => pair.Value == client).Select(pair => pair.Key).ToList();
            foreach (var id in owned)
            {
                _owners.Remove(id);
            }

            BroadcastLocked(Lines.Notice($"{client.Name} покинул чат"));
            BroadcastUsersLocked();
        }
    }

    public void PostText(IChatClient client, string? text)
    {
        var clean = ValidateText(text);
        var message = new ChatMessage(
            Guid.NewGuid(), client.Name!, DateTimeOffset.Now, MessageKind.Text, clean, null, null, false, false);

        lock (_sync)
        {
            _messages.Add(message);
            _owners[message.Id] = client;
            BroadcastLocked(Lines.Message(message));
        }
    }

    public void PostImage(IChatClient client, string? fileName, string? base64)
    {
        var name = Path.GetFileName(fileName ?? string.Empty);
        if (!ImageRules.IsAllowedFileName(name))
        {
            throw new ChatRuleException("Поддерживаются только изображения PNG, JPG и JPEG");
        }

        var payload = base64 ?? string.Empty;
        byte[] data;
        try
        {
            data = Convert.FromBase64String(payload);
        }
        catch (FormatException)
        {
            throw new ChatRuleException("Изображение повреждено");
        }

        if (data.Length == 0 || data.Length > ImageRules.MaxBytes)
        {
            throw new ChatRuleException("Размер изображения должен быть не больше 5 МБ");
        }

        var id = Guid.NewGuid();
        var stored = new ChatMessage(
            id, client.Name!, DateTimeOffset.Now, MessageKind.Image, null, name, null, false, false);

        lock (_sync)
        {
            _images.Save(id, name, data);
            _messages.Add(stored);
            _owners[id] = client;
            BroadcastLocked(Lines.Message(stored with { ImageBase64 = payload }));
        }
    }

    public void Edit(IChatClient client, Guid id, string? text)
    {
        var clean = ValidateText(text);

        lock (_sync)
        {
            EnsureOwner(client, id);
            var existing = _messages.Find(id);
            if (existing is not { Kind: MessageKind.Text })
            {
                throw new ChatRuleException("Можно редактировать только текстовые сообщения");
            }

            var updated = existing with { Text = clean, Edited = true };
            _messages.Replace(updated);
            BroadcastLocked(Lines.MessageEdited(updated));
        }
    }

    public void Delete(IChatClient client, Guid id)
    {
        lock (_sync)
        {
            EnsureOwner(client, id);
            var removed = _messages.Remove(id);
            if (removed is { Kind: MessageKind.Image } && removed.ImageName is { } imageName)
            {
                _images.Delete(id, imageName);
            }

            _owners.Remove(id);
            BroadcastLocked(Lines.MessageDeleted(id));
        }
    }

    private static string ValidateText(string? text)
    {
        var clean = text?.Trim();
        if (string.IsNullOrEmpty(clean))
        {
            throw new ChatRuleException("Нельзя отправить пустое сообщение");
        }

        if (clean.Length > MaxTextLength)
        {
            throw new ChatRuleException($"Сообщение не должно быть длиннее {MaxTextLength} символов");
        }

        return clean;
    }

    private void EnsureOwner(IChatClient client, Guid id)
    {
        if (!_owners.TryGetValue(id, out var owner) || owner != client)
        {
            throw new ChatRuleException("Можно изменять только свои сообщения, отправленные в текущем подключении");
        }
    }

    private ChatMessage ForHistory(ChatMessage message)
    {
        var result = message with { IsHistory = true };
        if (message.Kind != MessageKind.Image || message.ImageName is null)
        {
            return result;
        }

        var data = _images.Load(message.Id, message.ImageName);
        return data is null ? result : result with { ImageBase64 = Convert.ToBase64String(data) };
    }

    private void BroadcastLocked(string line)
    {
        foreach (var client in _clients)
        {
            client.Send(line);
        }
    }

    private void BroadcastUsersLocked()
    {
        BroadcastLocked(Lines.Users(_clients.Select(c => c.Name!)));
    }
}
