using System.Numerics;
using VNyanInterface;

namespace VNyan.WebSocketApi;

/// <summary>Values of the protocol as VNyan takes them, and the other way round.</summary>
internal static class VNyanValues
{
    public static VNyanVector3 ToVNyan(Vector3 value) =>
        new()
        {
            X = value.X,
            Y = value.Y,
            Z = value.Z,
        };

    public static VNyanQuaternion ToVNyan(Quaternion value) =>
        new()
        {
            X = value.X,
            Y = value.Y,
            Z = value.Z,
            W = value.W,
        };

    public static Vector3 FromVNyan(VNyanVector3 value) => new(value.X, value.Y, value.Z);

    public static Quaternion FromVNyan(VNyanQuaternion value) =>
        new(value.X, value.Y, value.Z, value.W);

    /// <summary>A dictionary of VNyan, which can have a null in it.</summary>
    public static Dictionary<string, string> Texts(Dictionary<string, string?>? values) =>
        values?.ToDictionary(
            static v => v.Key,
            static v => v.Value ?? string.Empty,
            StringComparer.Ordinal
        ) ?? [with(StringComparer.Ordinal)];
}
