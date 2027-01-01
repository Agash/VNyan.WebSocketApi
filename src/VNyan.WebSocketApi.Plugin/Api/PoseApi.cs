using System.Numerics;

namespace VNyan.WebSocketApi.Api;

/// <inheritdoc/>
internal sealed class PoseApi(PoseLayer layer, ApiConnection connection) : IPoseApi
{
    public void SetBones(BonePose[] bones)
    {
        layer.Held.Hold(connection, bones);
        layer.Register();
    }

    public void SetRoot(Vector3? position, Quaternion? rotation)
    {
        layer.Held.HoldRoot(connection, position, rotation);
        layer.Register();
    }

    public void Clear() => layer.Held.Clear();
}
