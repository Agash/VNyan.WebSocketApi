#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi.Json;

/// <summary>Reads and writes a value type that JSON has no form of its own for.</summary>
/// <typeparam name="T">The type.</typeparam>
internal abstract class ValueConverter<T> : JsonConverter
    where T : struct
{
    /// <inheritdoc/>
    public override bool CanConvert(Type objectType) =>
        objectType == typeof(T) || objectType == typeof(T?);

    /// <inheritdoc/>
    public override object? ReadJson(
        JsonReader reader,
        Type objectType,
        object? existingValue,
        JsonSerializer serializer
    )
    {
        var json = JToken.Load(reader);
        return json.Type is JTokenType.Null && objectType == typeof(T?) ? null : Read(json);
    }

    /// <inheritdoc/>
    public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
    {
        if (value is T some)
        {
            Write(some).WriteTo(writer);
        }
        else
        {
            writer.WriteNull();
        }
    }

    /// <summary>Reads a number that is one: neither a text nor infinite.</summary>
    protected static float ReadNumber(JToken json) =>
        json.Type is JTokenType.Integer or JTokenType.Float && float.IsFinite(json.Value<float>())
            ? json.Value<float>()
            : throw new JsonSerializationException($"{json} is not a number.");

    /// <summary>Reads a list of so many numbers.</summary>
    protected static float[] ReadNumbers(JToken json, int count) =>
        json is JArray list && list.Count == count
            ? [.. list.Select(ReadNumber)]
            : throw new JsonSerializationException(
                $"{json} is not a list of {count.ToString(CultureInfo.InvariantCulture)} numbers."
            );

    /// <summary>Writes numbers. VNyan can have some that JSON has no form for, such as NaN; they become 0.</summary>
    protected static JArray WriteNumbers(params float[] values) =>
        [.. values.Select(static v => new JValue(float.IsFinite(v) ? v : 0))];

    protected abstract T Read(JToken json);

    protected abstract JToken Write(T value);
}
