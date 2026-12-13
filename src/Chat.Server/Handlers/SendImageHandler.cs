using Chat.Protocol;
using Chat.Server.Core;

namespace Chat.Server.Handlers;

public sealed class SendImageHandler : IPacketHandler
{
    private readonly ChatRoom _room;

    public SendImageHandler(ChatRoom room)
    {
        _room = room;
    }

    public string PacketType => PacketTypes.SendImage;

    public void Handle(IChatClient client, Packet packet)
    {
        var request = packet.Read<SendImageRequest>();
        _room.PostImage(client, request.FileName, request.ImageBase64);
    }
}
