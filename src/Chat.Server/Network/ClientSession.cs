using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Chat.Protocol;
using Chat.Server.Core;
using Chat.Server.Handlers;

namespace Chat.Server.Network;

public sealed class ClientSession : IChatClient
{
    private readonly TcpClient _tcp;
    private readonly ChatRoom _room;
    private readonly PacketDispatcher _dispatcher;
    private readonly Channel<string> _outbox = Channel.CreateUnbounded<string>();

    public ClientSession(TcpClient tcp, ChatRoom room, PacketDispatcher dispatcher)
    {
        _tcp = tcp;
        _room = room;
        _dispatcher = dispatcher;
    }

    public string? Name { get; set; }

    public void Send(string line)
    {
        _outbox.Writer.TryWrite(line);
    }

    public async Task RunAsync(CancellationToken ct)
    {
        var endpoint = _tcp.Client.RemoteEndPoint?.ToString() ?? "неизвестный адрес";
        Console.WriteLine($"[+] Подключение {endpoint}");

        var stream = _tcp.GetStream();
        var writeTask = WriteLoopAsync(stream, ct);

        try
        {
            await ReadLoopAsync(stream, ct);
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or OperationCanceledException)
        {
        }
        finally
        {
            _room.Leave(this);
            _outbox.Writer.TryComplete();
            _tcp.Close();
            await writeTask;
            Console.WriteLine($"[-] Отключение {endpoint}{(Name is null ? string.Empty : $" ({Name})")}");
        }
    }

    private async Task ReadLoopAsync(NetworkStream stream, CancellationToken ct)
    {
        using var reader = new StreamReader(stream, new UTF8Encoding(false));

        while (!ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line is null)
            {
                return;
            }

            HandleLine(line);
        }
    }

    private void HandleLine(string line)
    {
        try
        {
            var packet = PacketSerializer.Deserialize(line);

            if (Name is null)
            {
                HandleJoin(packet);
                return;
            }

            _dispatcher.Dispatch(this, packet);
        }
        catch (ChatRuleException ex)
        {
            Send(Lines.Notice(ex.Message));
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException)
        {
            Send(Lines.Notice("Получен некорректный пакет"));
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Ошибка хранилища: {ex.Message}");
            Send(Lines.Notice("Ошибка сервера при сохранении данных"));
        }
    }

    private void HandleJoin(Packet packet)
    {
        if (packet.Type != PacketTypes.Join)
        {
            Send(Lines.JoinFailed("Сначала нужно указать имя пользователя"));
            return;
        }

        var error = _room.TryJoin(this, packet.Read<JoinRequest>().Name);
        if (error is not null)
        {
            Send(Lines.JoinFailed(error));
        }
    }

    private async Task WriteLoopAsync(NetworkStream stream, CancellationToken ct)
    {
        try
        {
            using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            await foreach (var line in _outbox.Reader.ReadAllAsync(ct))
            {
                await writer.WriteLineAsync(line.AsMemory(), ct);
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or OperationCanceledException)
        {
            _tcp.Close();
        }
    }
}
