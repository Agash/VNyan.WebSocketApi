#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using VNyan.WebSocketApi.Json;

namespace VNyan.WebSocketApi;

/// <summary>The types of the protocol as JSON.</summary>
internal static class RpcJson
{
    private static readonly JsonSerializer _serializer = new()
    {
        Converters =
        {
            new TextConverter(),
            new FlagConverter(),
            new WholeNumberConverter(),
            new NumberConverter(),
            new DurationConverter(),
            new VectorConverter(),
            new QuaternionConverter(),
            new ColorConverter(),
            new StringEnumConverter { AllowIntegerValues = false },
        },
    };

    /// <summary>Reads a value; a list or an object of texts has no null in it.</summary>
    /// <exception cref="JsonException">The JSON is no such value.</exception>
    public static T Read<T>(JToken json)
    {
        T? value = json.ToObject<T>(_serializer);
        return value switch
        {
            null => throw new JsonSerializationException("It is null."),
            string?[] list when Array.IndexOf(list, value: null) >= 0 =>
                throw new JsonSerializationException("One of the texts is null."),
            Dictionary<string, string?> texts when texts.ContainsValue(null) =>
                throw new JsonSerializationException("One of the texts is null."),
            _ => value,
        };
    }

    public static JToken Write<T>(T value) =>
        value is null ? JValue.CreateNull() : JToken.FromObject(value, _serializer);
}
