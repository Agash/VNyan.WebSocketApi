using UnityEngine;

namespace VNyan.WebSocketApi.Api;

/// <inheritdoc/>
internal sealed class AvatarApi : IAvatarApi
{
    /// <summary>The avatar's object, or null when none is loaded.</summary>
    public static GameObject? Current() =>
        VNyanInterface.VNyanInterface.VNyanAvatar.getAvatarObject() is GameObject avatar
        && !avatar.IsGone()
            ? avatar
            : null;

    public AvatarInfo Get() =>
        Current() is { } avatar
            ? new(
                avatar.name,
                [
                    .. avatar
                        .GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true)
                        .Select(static r => new AvatarMesh(r.name, BlendShapes(r)))
                        .Where(static m => m.BlendShapes.Length > 0),
                ]
            )
            : new(name: null, []);

    private static string[] BlendShapes(SkinnedMeshRenderer renderer)
    {
        Mesh? mesh = renderer.sharedMesh;
        return mesh.IsGone()
            ? []
            : [.. Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName)];
    }
}
