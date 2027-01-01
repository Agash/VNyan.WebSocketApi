namespace VNyan.WebSocketApi.Tests;

/// <summary>What stays held when several applications hold something.</summary>
[TestClass]
public sealed class HeldValuesTests
{
    private readonly HeldValues<string, float> _held = new(StringComparer.Ordinal);
    private readonly object _first = new();
    private readonly object _second = new();

    [TestMethod]
    public void ReleaseAll_WithTwoApplications_GivesBackOnlyItsOwn()
    {
        _held.Hold(_first, "Smile", 1);
        _held.Hold(_first, "Blink", 1);
        _held.Hold(_second, "Smile", 0.5f);

        _held.ReleaseAll(_first);

        Assert.AreSequenceEqual([("Smile", 0.5f)], _held.All);
        Assert.IsFalse(_held.TryGet("Blink", out _));
    }

    [TestMethod]
    public void Release_OfAnotherApplication_GivesItBack()
    {
        _held.Hold(_first, "Smile", 1);

        _held.Release("Smile");
        _held.Release("Never held");

        Assert.AreEqual(0, _held.Count);
    }
}
