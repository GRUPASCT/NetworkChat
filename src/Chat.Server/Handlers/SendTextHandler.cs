using Chat.Protocol;
using Chat.Server.Core;

namespace Chat.Server.Handlers;

public sealed class SendTextHandler : IPacketHandler
{
    private readonly ChatRoom _room;

    public SendTextHandler(ChatRoom room)
    {
        _room = room;
    }

    public string PacketType => PacketTypes.SendText;

    public void Handle(IChatClient client, Packet packet)
    {
        _room.PostText(client, packet.Read<SendTextRequest>().Text);
    }
}
