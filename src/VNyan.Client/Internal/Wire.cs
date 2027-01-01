using System.Collections.Immutable;
using System.Drawing;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace VNyan.Client.Internal;

/// <summary>Reads and writes the types of the protocol. What has another form throws.</summary>
internal static class Wire
{
    public static T Required<T>(JsonElement json, string name, Func<JsonElement, T> read) =>
        json.TryGetProperty(name, out JsonElement value)
            ? read(value)
            : throw new JsonException($"'{name}' is missing.");

    public static T? Optional<T>(JsonElement json, string name, Func<JsonElement, T> read)
        where T : class =>
        json.TryGetProperty(name, out JsonElement value)
        && value.ValueKind is not JsonValueKind.Null
            ? read(value)
            : null;

    public static T? OptionalValue<T>(JsonElement json, string name, Func<JsonElement, T> read)
        where T : struct =>
        json.TryGetProperty(name, out JsonElement value)
        && value.ValueKind is not JsonValueKind.Null
            ? read(value)
            : null;

    public static ImmutableArray<T> RequiredList<T>(
        JsonElement json,
        string name,
        Func<JsonElement, T> read
    ) => Required(json, name, value => ReadList(value, read));

    public static ImmutableArray<T> ReadList<T>(JsonElement json, Func<JsonElement, T> read) =>
        [.. json.EnumerateArray().Select(read)];

    public static string ReadText(JsonElement json) =>
        json.GetString() ?? throw new JsonException("A text is null.");

    public static int ReadInteger(JsonElement json) => json.GetInt32();

    public static long ReadLongInteger(JsonElement json) => json.GetInt64();

    public static float ReadNumber(JsonElement json) => json.GetSingle();

    public static bool ReadBoolean(JsonElement json) => json.GetBoolean();

    public static TimeSpan ReadDuration(JsonElement json) =>
        TimeSpan.FromMilliseconds(json.GetInt64());

    public static Vector3 ReadVector(JsonElement json) =>
        ReadList(json, ReadNumber) is [float x, float y, float z]
            ? new(x, y, z)
            : throw new JsonException("A vector is not a list of three numbers.");

    public static Quaternion ReadQuaternion(JsonElement json) =>
        ReadList(json, ReadNumber) is [float x, float y, float z, float w]
            ? new(x, y, z, w)
            : throw new JsonException("A rotation is not a list of four numbers.");

    public static Color ReadColor(JsonElement json) =>
        json.GetString() is ['#', .. { Length: 6 } digits]
        && int.TryParse(
            digits,
            NumberStyles.AllowHexSpecifier,
            CultureInfo.InvariantCulture,
            out int rgb
        )
            ? Color.FromArgb(unchecked((int)0xFF000000) | rgb)
            : throw new JsonException("A color is not written as #rrggbb.");

    public static ImmutableDictionary<string, float> ReadNumbers(JsonElement json) =>
        ReadDictionary(json, ReadNumber);

    public static ImmutableDictionary<string, string> ReadTexts(JsonElement json) =>
        ReadDictionary(json, ReadText);

    public static JsonElement ReadJson(JsonElement json) => json;

    public static JsonNode WriteText(string value) => JsonValue.Create(value);

    public static JsonNode WriteInteger(int value) => JsonValue.Create(value);

    public static JsonNode WriteNumber(float value) =>
        float.IsFinite(value)
            ? JsonValue.Create(value)
            : throw new ArgumentOutOfRangeException(
                nameof(value),
                value,
                "VNyan takes finite numbers only."
            );

    public static JsonNode WriteBoolean(bool value) => JsonValue.Create(value);

    public static JsonNode WriteDuration(TimeSpan value) =>
        JsonValue.Create((long)value.TotalMilliseconds);

    public static JsonNode WriteVector(Vector3 value) =>
        WriteList([value.X, value.Y, value.Z], WriteNumber);

    public static JsonNode WriteQuaternion(Quaternion value) =>
        WriteList([value.X, value.Y, value.Z, value.W], WriteNumber);

    public static JsonNode WriteColor(Color value) =>
        JsonValue.Create($"#{value.ToArgb() & 0xFFFFFF:x6}");

    public static JsonNode WriteNumbers(IReadOnlyDictionary<string, float> values) =>
        WriteDictionary(values, WriteNumber);

    public static JsonNode WriteTexts(IReadOnlyDictionary<string, string> values) =>
        WriteDictionary(values, WriteText);

    public static JsonArray WriteList<T>(IEnumerable<T> values, Func<T, JsonNode?> write) =>
        [.. values.Select(write)];

    private static ImmutableDictionary<string, T> ReadDictionary<T>(
        JsonElement json,
        Func<JsonElement, T> read
    ) =>
        json.EnumerateObject()
            .ToImmutableDictionary(static p => p.Name, p => read(p.Value), StringComparer.Ordinal);

    private static JsonObject WriteDictionary<T>(
        IReadOnlyDictionary<string, T> values,
        Func<T, JsonNode> write
    ) => new(values.Select(v => KeyValuePair.Create<string, JsonNode?>(v.Key, write(v.Value))));
}
