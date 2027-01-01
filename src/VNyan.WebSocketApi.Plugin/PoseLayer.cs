using UnityEngine;
using VNyanInterface;
using Quaternion = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace VNyan.WebSocketApi;

/// <summary>
/// The held bones as a pose layer of VNyan. Everything that is not held goes through as it came. A layer stays registered
/// as long as VNyan runs, so there is one for all applications, registered with the first bone.
/// </summary>
internal sealed class PoseLayer : IPoseLayer
{
    // VNyan's bones have the numbers of Unity's, whose names the protocol uses.
    private static readonly Dictionary<int, Bone> _bones = Enum.GetValues(typeof(Bone))
        .Cast<Bone>()
        .ToDictionary(static b => (int)Enum.Parse<HumanBodyBones>(b.ToString()));

    private PoseLayerFrame _frame = new();
    private bool _isRegistered;

    /// <summary>Gets what the applications hold.</summary>
    public HeldBones Held { get; } = new();

    public void Register()
    {
        if (!_isRegistered)
        {
            VNyanInterface.VNyanInterface.VNyanAvatar.registerPoseLayer(this);
            _isRegistered = true;
        }
    }

    /// <inheritdoc/>
    public void doUpdate(in PoseLayerFrame frame) => _frame = frame;

    /// <inheritdoc/>
    public VNyanVector3 getBonePosition(int i) =>
        Find(i)?.Position is { } position
            ? VNyanValues.ToVNyan(position)
            : Passed(_frame.BonePosition, i) ?? VNyanValues.ToVNyan(Vector3.Zero);

    /// <inheritdoc/>
    public VNyanQuaternion getBoneRotation(int i) =>
        Find(i)?.Rotation is { } rotation
            ? VNyanValues.ToVNyan(rotation)
            : Passed(_frame.BoneRotation, i) ?? VNyanValues.ToVNyan(Quaternion.Identity);

    /// <inheritdoc/>
    public VNyanVector3 getBoneScaleMultiplier(int i) =>
        Find(i)?.Scale is { } scale
            ? VNyanValues.ToVNyan(scale)
            : Passed(_frame.BoneScaleMultiplier, i) ?? VNyanValues.ToVNyan(Vector3.One);

    /// <inheritdoc/>
    public VNyanVector3 getRootPosition() =>
        Held.RootPosition is { } position ? VNyanValues.ToVNyan(position) : _frame.RootPosition;

    /// <inheritdoc/>
    public VNyanQuaternion getRootRotation() =>
        Held.RootRotation is { } rotation ? VNyanValues.ToVNyan(rotation) : _frame.RootRotation;

    /// <inheritdoc/>
    public bool isActive() => Held.IsHolding;

    private static T? Passed<T>(Dictionary<int, T>? values, int bone)
        where T : class =>
        values is not null && values.TryGetValue(bone, out T value) ? value : null;

    private BonePose? Find(int number) =>
        _bones.TryGetValue(number, out Bone bone) ? Held.Find(bone) : null;
}
