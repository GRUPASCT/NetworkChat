using System.Net;
using System.Net.Sockets;
using Chat.Server.Core;
using Chat.Server.Handlers;

namespace Chat.Server.Network;

public sealed class ChatServer
{
    private readonly int _port;
    private readonly ChatRoom _room;
    private readonly PacketDispatcher _dispatcher;

    public ChatServer(int port, ChatRoom room, PacketDispatcher dispatcher)
    {
        _port = port;
        _room = room;
        _dispatcher = dispatcher;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        var listener = new TcpListener(IPAddress.Any, _port);
        listener.Start();
        Console.WriteLine($"Сервер запущен на порту {_port}. Для остановки нажмите Ctrl+C.");

        var sessions = new List<Task>();
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var tcp = await listener.AcceptTcpClientAsync(ct);
                var session = new ClientSession(tcp, _room, _dispatcher);
                sessions.RemoveAll(task => task.IsCompleted);
                sessions.Add(Task.Run(() => session.RunAsync(ct), CancellationToken.None));
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            listener.Stop();
        }

        await Task.WhenAll(sessions);
        Console.WriteLine("Сервер остановлен.");
    }
}
