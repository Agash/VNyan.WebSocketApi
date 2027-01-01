using System.Diagnostics.CodeAnalysis;
using UnityEngine;
using VNyan.WebSocketApi.Api;

namespace VNyan.WebSocketApi;

/// <summary>
/// The blend shapes of the avatar's meshes that the applications hold. They are written to the meshes in every frame,
/// after the avatar's expressions, which write the shapes they consist of in every frame too. VNyan's own function for
/// this changes nothing on a VRM avatar.
/// </summary>
[DefaultExecutionOrder(32000)]
[SuppressMessage("Performance", "CA1812", Justification = "Unity makes it, with AddComponent.")]
internal sealed class MeshShapes : MonoBehaviour
{
    // Unity counts the weight of a shape in percent.
    private const float FullWeight = 100;

    private readonly HeldValues<string, float> _held = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<Target>> _targets = [with(StringComparer.Ordinal)];
    private GameObject? _avatar;

    public void Hold(object owner, Dictionary<string, float> values)
    {
        foreach ((string name, float value) in values)
        {
            _held.Hold(owner, name, value);
        }
    }

    /// <summary>Gives shapes back, whoever holds them.</summary>
    public void Release(string[] names)
    {
        foreach (string name in names)
        {
            _held.Release(name);
        }

        PutBack();
    }

    /// <summary>Gives back what one of the applications holds.</summary>
    public void ReleaseAll(object owner)
    {
        _held.ReleaseAll(owner);
        PutBack();
    }

    private static IEnumerable<Target> Find(GameObject avatar, string name)
    {
        foreach (
            SkinnedMeshRenderer renderer in avatar.GetComponentsInChildren<SkinnedMeshRenderer>(
                includeInactive: true
            )
        )
        {
            Mesh? mesh = renderer.sharedMesh;
            int index = mesh.IsGone() ? -1 : mesh.GetBlendShapeIndex(name);
            if (index >= 0)
            {
                yield return new(renderer, index, renderer.GetBlendShapeWeight(index));
            }
        }
    }

    // A shape that no expression uses stays as it was written, so it gets the weight it had.
    private void PutBack()
    {
        foreach (string name in _targets.Keys.Where(name => !_held.TryGet(name, out _)).ToArray())
        {
            foreach (Target target in _targets[name])
            {
                target.Write(target.Before);
            }

            _ = _targets.Remove(name);
        }
    }

    [SuppressMessage("Roslynator", "RCS1213", Justification = "Unity calls it.")]
    [SuppressMessage("Style", "IDE0051", Justification = "Unity calls it.")]
    private void LateUpdate()
    {
        if (_held.Count is 0)
        {
            return;
        }

        GameObject? avatar = AvatarApi.Current();
        if (!ReferenceEquals(avatar, _avatar))
        {
            _targets.Clear();
            _avatar = avatar;
        }

        if (avatar is null)
        {
            return;
        }

        foreach ((string name, float value) in _held.All)
        {
            if (!_targets.TryGetValue(name, out List<Target> targets))
            {
                targets = [.. Find(avatar, name)];
                _targets.Add(name, targets);
            }

            foreach (Target target in targets)
            {
                target.Write(value * FullWeight);
            }
        }
    }

    private sealed class Target(SkinnedMeshRenderer renderer, int index, float before)
    {
        /// <summary>Gets the weight before it was held.</summary>
        public float Before => before;

        public void Write(float weight)
        {
            if (!renderer.IsGone())
            {
                renderer.SetBlendShapeWeight(index, weight);
            }
        }
    }
}
