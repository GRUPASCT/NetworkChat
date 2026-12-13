namespace Chat.Server.Core;

public interface IChatClient
{
    string? Name { get; set; }

    void Send(string line);
}
