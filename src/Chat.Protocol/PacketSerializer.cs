using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chat.Protocol;

public static class PacketSerializer
{
    public static readonly JsonSerializerOptions Options = CreateOptions();

    public static string Serialize<T>(string type, T payload)
    {
        var element = JsonSerializer.SerializeToElement(payload, Options);
        return JsonSerializer.Serialize(new Packet(type, element), Options);
    }

    public static Packet Deserialize(string line)
    {
        return JsonSerializer.Deserialize<Packet>(line, Options)
            ?? throw new InvalidDataException("Пустой пакет");
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
