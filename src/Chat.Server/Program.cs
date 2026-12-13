using System.Net.Sockets;
using System.Text;
using Chat.Server.Core;
using Chat.Server.Handlers;
using Chat.Server.Network;
using Chat.Server.Storage;

Console.OutputEncoding = Encoding.UTF8;

Console.Write("Порт сервера [5000]: ");
var input = Console.ReadLine();
var port = int.TryParse(input, out var parsed) && parsed is > 0 and <= 65535 ? parsed : 5000;

var dataDirectory = Path.Combine(Directory.GetCurrentDirectory(), "data");
var room = new ChatRoom(
    new JsonFileMessageStore(Path.Combine(dataDirectory, "history.json")),
    new FileImageStore(Path.Combine(dataDirectory, "images")));

var dispatcher = new PacketDispatcher(new IPacketHandler[]
{
    new SendTextHandler(room),
    new SendImageHandler(room),
    new EditMessageHandler(room),
    new DeleteMessageHandler(room)
});

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

try
{
    await new ChatServer(port, room, dispatcher).RunAsync(cts.Token);
}
catch (SocketException ex)
{
    Console.WriteLine($"Не удалось запустить сервер на порту {port}: {ex.Message}");
}
