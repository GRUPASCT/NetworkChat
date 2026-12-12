using System.Text.Json;

namespace Chat.Protocol;

public sealed record Packet(string Type, JsonElement Payload)
{
    public T Read<T>()
    {
        if (Payload.ValueKind == JsonValueKind.Undefined)
        {
            throw new InvalidDataException("Пакет не содержит данных");
        }

        return Payload.Deserialize<T>(PacketSerializer.Options)
            ?? throw new InvalidDataException("Пакет не содержит данных");
    }
}
