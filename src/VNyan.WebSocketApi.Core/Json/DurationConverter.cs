#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi.Json;

/// <summary>A time span, in milliseconds.</summary>
internal sealed class DurationConverter : ValueConverter<TimeSpan>
{
    protected override TimeSpan Read(JToken json) => TimeSpan.FromMilliseconds(ReadNumber(json));

    protected override JToken Write(TimeSpan value) => new JValue((long)value.TotalMilliseconds);
}
