using Chat.Protocol;

namespace Chat.Server.Storage;

public interface IMessageStore
{
    IReadOnlyList<ChatMessage> GetAll();

    ChatMessage? Find(Guid id);

    void Add(ChatMessage message);

    bool Replace(ChatMessage message);

    ChatMessage? Remove(Guid id);
}
