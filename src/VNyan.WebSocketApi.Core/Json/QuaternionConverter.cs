#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using System.Numerics;
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi.Json;

/// <summary>A rotation: <c>[x, y, z, w]</c>.</summary>
internal sealed class QuaternionConverter : ValueConverter<Quaternion>
{
    protected override Quaternion Read(JToken json)
    {
        float[] parts = ReadNumbers(json, 4);
        return new(parts[0], parts[1], parts[2], parts[3]);
    }

    protected override JToken Write(Quaternion value) =>
        WriteNumbers(value.X, value.Y, value.Z, value.W);
}
