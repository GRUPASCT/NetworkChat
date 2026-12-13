using System.Text.Json;
using Chat.Protocol;

namespace Chat.Server.Storage;

public sealed class JsonFileMessageStore : IMessageStore
{
    private readonly string _path;
    private readonly List<ChatMessage> _messages;
    private readonly object _sync = new();

    public JsonFileMessageStore(string path)
    {
        _path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        _messages = Load(_path);
    }

    public IReadOnlyList<ChatMessage> GetAll()
    {
        lock (_sync)
        {
            return _messages.ToList();
        }
    }

    public ChatMessage? Find(Guid id)
    {
        lock (_sync)
        {
            return _messages.FirstOrDefault(m => m.Id == id);
        }
    }

    public void Add(ChatMessage message)
    {
        lock (_sync)
        {
            _messages.Add(message);
            Save();
        }
    }

    public bool Replace(ChatMessage message)
    {
        lock (_sync)
        {
            var index = _messages.FindIndex(m => m.Id == message.Id);
            if (index < 0)
            {
                return false;
            }

            _messages[index] = message;
            Save();
            return true;
        }
    }

    public ChatMessage? Remove(Guid id)
    {
        lock (_sync)
        {
            var index = _messages.FindIndex(m => m.Id == id);
            if (index < 0)
            {
                return null;
            }

            var removed = _messages[index];
            _messages.RemoveAt(index);
            Save();
            return removed;
        }
    }

    private static List<ChatMessage> Load(string path)
    {
        if (!File.Exists(path))
        {
            return new List<ChatMessage>();
        }

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<ChatMessage>>(json, PacketSerializer.Options)
                ?? new List<ChatMessage>();
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            Console.WriteLine($"Не удалось прочитать историю, начинаем с пустой: {ex.Message}");
            return new List<ChatMessage>();
        }
    }

    private void Save()
    {
        var temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(_messages, PacketSerializer.Options));
        File.Move(temp, _path, true);
    }
}
