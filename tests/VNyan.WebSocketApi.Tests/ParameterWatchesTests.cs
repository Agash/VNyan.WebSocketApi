namespace VNyan.WebSocketApi.Tests;

/// <summary>What an application is told of the parameters it watches, frame by frame.</summary>
[TestClass]
public sealed class ParameterWatchesTests
{
    private readonly Dictionary<string, float> _numbers = new() { ["Speed"] = 1, ["Mood"] = 1 };
    private readonly Dictionary<string, string> _texts = new() { ["Song"] = "Tea" };
    private readonly List<string> _sent = [];
    private readonly ParameterWatches _watches;

    public ParameterWatchesTests() =>
        _watches = new(
            name => _numbers[name],
            name => _texts[name],
            change => _sent.Add(change.Frame)
        );

    [TestMethod]
    public void Compare_OneChanges_SendsItOnce()
    {
        _ = _watches.WatchNumber("Speed");
        _ = _watches.WatchNumber("Mood");
        _ = _watches.WatchText("Song");
        _watches.Compare();
        Assert.IsEmpty(_sent);

        _numbers["Speed"] = 2;
        _texts["Song"] = "Rain";
        _watches.Compare();
        _watches.Compare();

        Assert.HasCount(2, _sent);
        Assert.Contains("""{"name":"Speed","value":2.0}""", _sent[0]);
        Assert.Contains("""{"name":"Song","value":"Rain"}""", _sent[1]);
    }

    [TestMethod]
    public void Compare_ValueThatIsNoNumber_IsNoChangeInEveryFrame()
    {
        _numbers["Speed"] = float.NaN;
        _ = _watches.WatchNumber("Speed");

        _watches.Compare();

        Assert.IsEmpty(_sent);
    }

    [TestMethod]
    [DataRow(false, 1)]
    [DataRow(true, 0)]
    public void End_SomeOrAll_LeavesTheOthers(bool all, int expected)
    {
        _ = _watches.WatchNumber("Speed");
        _ = _watches.WatchNumber("Mood");
        _ = _watches.WatchText("Song");

        _watches.End(all ? null : ["Speed", "Song"]);
        _numbers["Speed"] = 2;
        _numbers["Mood"] = 2;
        _texts["Song"] = "Rain";
        _watches.Compare();

        Assert.HasCount(expected, _sent);
    }
}
