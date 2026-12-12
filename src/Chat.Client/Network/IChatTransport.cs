using Chat.Protocol;

namespace Chat.Client.Network;

public interface IChatTransport : IDisposable
{
    Task ConnectAsync(string host, int port, CancellationToken ct);

    Task SendAsync<T>(string type, T payload, CancellationToken ct);

    Task<Packet?> ReceiveAsync(CancellationToken ct);
}
