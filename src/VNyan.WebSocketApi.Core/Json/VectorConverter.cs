#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using System.Numerics;
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi.Json;

/// <summary>A vector: <c>[x, y, z]</c>.</summary>
internal sealed class VectorConverter : ValueConverter<Vector3>
{
    protected override Vector3 Read(JToken json)
    {
        float[] parts = ReadNumbers(json, 3);
        return new(parts[0], parts[1], parts[2]);
    }

    protected override JToken Write(Vector3 value) => WriteNumbers(value.X, value.Y, value.Z);
}
