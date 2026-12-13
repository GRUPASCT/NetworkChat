using Chat.Protocol;
using Chat.Server.Core;

namespace Chat.Server.Handlers;

public interface IPacketHandler
{
    string PacketType { get; }

    void Handle(IChatClient client, Packet packet);
}
