#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi.Json;

/// <summary>True or false, which a text or a number is not.</summary>
internal sealed class FlagConverter : ValueConverter<bool>
{
    protected override bool Read(JToken json) =>
        json.Type is JTokenType.Boolean
            ? json.Value<bool>()
            : throw new JsonSerializationException($"{json} is neither true nor false.");

    protected override JToken Write(bool value) => new JValue(value);
}
