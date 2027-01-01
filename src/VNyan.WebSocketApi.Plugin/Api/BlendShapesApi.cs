using VNyanInterface;

namespace VNyan.WebSocketApi.Api;

/// <inheritdoc/>
internal sealed class BlendShapesApi(MeshShapes meshes, ApiConnection connection) : IBlendShapesApi
{
    private static IAvatarInterface Avatar => VNyanInterface.VNyanInterface.VNyanAvatar;

    public Dictionary<string, float> List() =>
        Avatar.getBlendshapesInstant() ?? [with(StringComparer.Ordinal)];

    public float Get(string name) => Avatar.getBlendshapeLastFrame(name);

    public void SetOverrides(Dictionary<string, float> values)
    {
        foreach ((string name, float value) in values)
        {
            Avatar.setBlendshapeOverride(name, value);
        }
    }

    public void ClearOverrides(string[] names)
    {
        foreach (string name in names)
        {
            Avatar.clearBlendshapeOverride(name);
        }
    }

    public void SetMeshOverrides(Dictionary<string, float> values) =>
        meshes.Hold(connection, values);

    public void ClearMeshOverrides(string[] names) => meshes.Release(names);
}
