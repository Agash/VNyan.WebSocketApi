#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi.Json;

/// <summary>A text, which a number or a list is not.</summary>
internal sealed class TextConverter : JsonConverter
{
    /// <inheritdoc/>
    public override bool CanConvert(Type objectType) => objectType == typeof(string);

    /// <inheritdoc/>
    public override object? ReadJson(
        JsonReader reader,
        Type objectType,
        object? existingValue,
        JsonSerializer serializer
    )
    {
        var json = JToken.Load(reader);
        return json.Type switch
        {
            JTokenType.Null => null,
            JTokenType.String => json.Value<string>(),
            _ => throw new JsonSerializationException($"{json} is not a text."),
        };
    }

    /// <inheritdoc/>
    public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer) =>
        writer.WriteValue((string?)value);
}
