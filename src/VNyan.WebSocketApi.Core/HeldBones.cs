using System.Numerics;

namespace VNyan.WebSocketApi;

/// <summary>The bones the applications hold, and who holds them. The one who held a bone last has it.</summary>
internal sealed class HeldBones
{
    private readonly Dictionary<Bone, (object Owner, BonePose Pose)> _bones = [];
    private (object Owner, Vector3? Position, Quaternion? Rotation)? _root;

    /// <summary>Gets a value indicating whether anything is held.</summary>
    public bool IsHolding => _bones.Count > 0 || _root is not null;

    /// <summary>Gets the position the root is held at, or null when it is not.</summary>
    public Vector3? RootPosition => _root?.Position;

    /// <summary>Gets the rotation the root is held at, or null when it is not.</summary>
    public Quaternion? RootRotation => _root?.Rotation;

    /// <summary>How a bone is held, or null when it is not.</summary>
    public BonePose? Find(Bone bone) =>
        _bones.TryGetValue(bone, out (object Owner, BonePose Pose) held) ? held.Pose : null;

    public void Hold(object owner, IEnumerable<BonePose> bones)
    {
        foreach (BonePose pose in bones)
        {
            _bones[pose.Bone] = (owner, pose);
        }
    }

    /// <summary>Holds the root; with neither a position nor a rotation it is given back.</summary>
    public void HoldRoot(object owner, Vector3? position, Quaternion? rotation) =>
        _root = position is null && rotation is null ? null : (owner, position, rotation);

    public void Clear()
    {
        _bones.Clear();
        _root = null;
    }

    /// <summary>Gives back what one of them holds.</summary>
    public void Release(object owner)
    {
        foreach (
            Bone bone in _bones
                .Where(held => held.Value.Owner == owner)
                .Select(static held => held.Key)
                .ToArray()
        )
        {
            _ = _bones.Remove(bone);
        }

        if (_root?.Owner == owner)
        {
            _root = null;
        }
    }
}
