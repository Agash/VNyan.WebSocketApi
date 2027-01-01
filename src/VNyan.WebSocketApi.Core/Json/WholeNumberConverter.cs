#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi.Json;

/// <summary>A whole number. One with a fraction is refused instead of rounded.</summary>
internal sealed class WholeNumberConverter : ValueConverter<int>
{
    protected override int Read(JToken json) =>
        json.Type is JTokenType.Integer
        || (json.Type is JTokenType.Float && json.Value<double>() % 1 is 0)
            ? json.Value<int>()
            : throw new JsonSerializationException($"{json} is not a whole number.");

    protected override JToken Write(int value) => new JValue(value);
}
