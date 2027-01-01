#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi.Json;

/// <summary>A number.</summary>
internal sealed class NumberConverter : ValueConverter<float>
{
    protected override float Read(JToken json) => ReadNumber(json);

    protected override JToken Write(float value) => WriteNumbers(value)[0];
}
