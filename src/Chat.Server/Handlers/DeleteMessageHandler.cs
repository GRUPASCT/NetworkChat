using Chat.Protocol;
using Chat.Server.Core;

namespace Chat.Server.Handlers;

public sealed class DeleteMessageHandler : IPacketHandler
{
    private readonly ChatRoom _room;

    public DeleteMessageHandler(ChatRoom room)
    {
        _room = room;
    }

    public string PacketType => PacketTypes.DeleteMessage;

    public void Handle(IChatClient client, Packet packet)
    {
        _room.Delete(client, packet.Read<DeleteMessageRequest>().Id);
    }
}
