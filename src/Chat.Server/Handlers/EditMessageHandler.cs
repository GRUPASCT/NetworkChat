using Chat.Protocol;
using Chat.Server.Core;

namespace Chat.Server.Handlers;

public sealed class EditMessageHandler : IPacketHandler
{
    private readonly ChatRoom _room;

    public EditMessageHandler(ChatRoom room)
    {
        _room = room;
    }

    public string PacketType => PacketTypes.EditMessage;

    public void Handle(IChatClient client, Packet packet)
    {
        var request = packet.Read<EditMessageRequest>();
        _room.Edit(client, request.Id, request.Text);
    }
}
