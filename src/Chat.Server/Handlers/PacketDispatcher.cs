using Chat.Protocol;
using Chat.Server.Core;

namespace Chat.Server.Handlers;

public sealed class PacketDispatcher
{
    private readonly Dictionary<string, IPacketHandler> _handlers;

    public PacketDispatcher(IEnumerable<IPacketHandler> handlers)
    {
        _handlers = handlers.ToDictionary(handler => handler.PacketType);
    }

    public void Dispatch(IChatClient client, Packet packet)
    {
        if (!_handlers.TryGetValue(packet.Type, out var handler))
        {
            throw new ChatRuleException("Неизвестный тип пакета");
        }

        handler.Handle(client, packet);
    }
}
