using System.IO;
using System.Net.Sockets;
using System.Text;
using Chat.Protocol;

namespace Chat.Client.Network;

public sealed class TcpChatTransport : IChatTransport
{
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;

    public async Task ConnectAsync(string host, int port, CancellationToken ct)
    {
        var client = new TcpClient();
        try
        {
            await client.ConnectAsync(host, port, ct);
        }
        catch
        {
            client.Dispose();
            throw;
        }

        var stream = client.GetStream();
        _reader = new StreamReader(stream, new UTF8Encoding(false));
        _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
        _client = client;
    }

    public async Task SendAsync<T>(string type, T payload, CancellationToken ct)
    {
        var writer = _writer ?? throw new InvalidOperationException("Нет подключения к серверу");
        var line = await Task.Run(() => PacketSerializer.Serialize(type, payload), ct);

        await _sendLock.WaitAsync(ct);
        try
        {
            await writer.WriteLineAsync(line.AsMemory(), ct);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public async Task<Packet?> ReceiveAsync(CancellationToken ct)
    {
        var reader = _reader ?? throw new InvalidOperationException("Нет подключения к серверу");
        var line = await reader.ReadLineAsync(ct);
        return line is null ? null : await Task.Run(() => PacketSerializer.Deserialize(line), ct);
    }

    public void Dispose()
    {
        _client?.Dispose();
    }
}
