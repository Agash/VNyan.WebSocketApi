using System.Numerics;

namespace VNyan.WebSocketApi.Tests;

/// <summary>Which bones stay held when several applications hold some.</summary>
[TestClass]
public sealed class HeldBonesTests
{
    private readonly HeldBones _held = new();
    private readonly object _first = new();
    private readonly object _second = new();

    [TestMethod]
    public void Release_WithTwoApplications_GivesBackOnlyItsOwn()
    {
        _held.Hold(_first, [Pose(Bone.Head, 1), Pose(Bone.Jaw, 1)]);
        _held.Hold(_second, [Pose(Bone.Head, 2)]);
        _held.HoldRoot(_second, Vector3.One, rotation: null);

        _held.Release(_first);

        BonePose? head = _held.Find(Bone.Head);
        Assert.IsNotNull(head);
        Assert.AreEqual(new Vector3(2), head.Position);
        Assert.IsNull(_held.Find(Bone.Jaw));
        Assert.AreEqual(Vector3.One, _held.RootPosition);

        _held.Release(_second);

        Assert.IsFalse(_held.IsHolding);
        Assert.IsNull(_held.RootPosition);
    }

    [TestMethod]
    public void HoldRoot_WithNothing_GivesItBack()
    {
        _held.HoldRoot(_first, position: null, Quaternion.Identity);
        Assert.IsTrue(_held.IsHolding);

        _held.HoldRoot(_first, position: null, rotation: null);

        Assert.IsFalse(_held.IsHolding);
    }

    [TestMethod]
    public void Clear_TakesEverything()
    {
        _held.Hold(_first, [Pose(Bone.Head, 1)]);
        _held.HoldRoot(_second, Vector3.One, rotation: null);

        _held.Clear();

        Assert.IsFalse(_held.IsHolding);
    }

    private static BonePose Pose(Bone bone, float position) =>
        new(bone, rotation: null, new Vector3(position), scale: null);
}
