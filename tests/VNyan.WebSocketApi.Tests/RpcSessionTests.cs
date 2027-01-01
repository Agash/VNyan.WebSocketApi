#pragma warning disable RS0030 // VNyan's side of the protocol is written with Newtonsoft.Json.
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi.Tests;

/// <summary>What the plugin answers, message by message (JSON-RPC 2.0).</summary>
/// <remarks>
/// A session belongs to one thread, VNyan's main thread. Newtonsoft.Json can miss a required field while two threads read
/// their first record at once, so these tests run alone.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class RpcSessionTests
{
    private const string Token = "secret";

    private readonly FakeApi _api = new();
    private readonly List<(string Method, Exception Exception)> _faults = [];
    private readonly RpcSession _session;

    public RpcSessionTests() =>
        _session = new(
            new("0.1.0", 1, "1.7.5c", "2022.3"),
            _api,
            new PairingGuard(Token, static () => TimeSpan.Zero),
            "127.0.0.1",
            (method, ex) => _faults.Add((method, ex))
        );

    [TestMethod]
    public void Handle_BeforePairing_RefusesEveryMethod()
    {
        Refuses(RpcErrorCode.Unauthorized, """{"jsonrpc":"2.0","id":1,"method":"avatar.get"}""");
        Refuses(
            RpcErrorCode.Unauthorized,
            """{"jsonrpc":"2.0","id":1,"method":"events.subscribe","params":{"events":["avatar.changed"]}}"""
        );
        Assert.IsEmpty(_api.Calls);
        Assert.IsFalse(_session.Wants("avatar.changed"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("secre")]
    [DataRow("secret!")]
    [DataRow("SECRET")]
    public void Pair_WithAnotherToken_IsRefused(string token)
    {
        Refuses(RpcErrorCode.Unauthorized, Pairing(token));

        Assert.IsFalse(_session.IsPaired);
    }

    [TestMethod]
    public void Pair_GuessingWithoutEnd_HasToWait()
    {
        for (int i = 0; i < PairingGuard.AllowedMistakes; i++)
        {
            Refuses(RpcErrorCode.Unauthorized, Pairing("guess"));
        }

        Refuses(RpcErrorCode.TooManyAttempts, Pairing(Token));
        Assert.IsFalse(_session.IsPaired);
    }

    [TestMethod]
    public void Pair_WhenThePluginHasNoToken_IsRefused()
    {
        RpcSession session = new(
            new("0", 1, "0", "0"),
            _api,
            new PairingGuard("", static () => TimeSpan.Zero),
            "127.0.0.1",
            (_, _) => { }
        );

        _ = session.Handle(Pairing(""));

        Assert.IsFalse(session.IsPaired);
    }

    [TestMethod]
    public void Pair_WithTheToken_TellsTheVersions()
    {
        JObject answer = Handle(Pairing(Token));

        Assert.AreEqual(
            """{"pluginVersion":"0.1.0","protocolVersion":1,"appVersion":"1.7.5c","unityVersion":"2022.3"}""",
            Field(answer, "result").ToString(Newtonsoft.Json.Formatting.None)
        );
        Assert.IsTrue(_session.IsPaired);
    }

    [TestMethod]
    public void Subscribe_KnownAndUnknownEvents_AnswersWithTheKnown()
    {
        Pair();

        JObject answer = Handle(
            """{"jsonrpc":"2.0","id":1,"method":"events.subscribe","params":{"events":["avatar.changed","made.up","trigger.called"]}}"""
        );
        _ = Handle(
            """{"jsonrpc":"2.0","id":2,"method":"events.unsubscribe","params":{"events":["avatar.changed"]}}"""
        );

        Assert.AreSequenceEqual(
            ["avatar.changed", "trigger.called"],
            Field(answer, "result").Values<string>()
        );
        Assert.IsTrue(_session.Wants("trigger.called"));
        Assert.IsFalse(_session.Wants("avatar.changed"));
        Assert.IsFalse(_session.Wants("made.up"));
    }

    [TestMethod]
    [DataRow("{", RpcErrorCode.ParseError)]
    [DataRow("[]", RpcErrorCode.InvalidRequest)]
    [DataRow("1", RpcErrorCode.InvalidRequest)]
    [DataRow("""{"id":1,"method":"avatar.get"}""", RpcErrorCode.InvalidRequest)]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":7}""", RpcErrorCode.InvalidRequest)]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":"no.such"}""", RpcErrorCode.MethodNotFound)]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"trigger.resetQueue","params":["alerts"]}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"trigger.resetQueue"}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"parameter.getNumber","params":{"name":5}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"parameter.setTexts","params":{"values":{"Title":5}}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"parameter.watchNumbers","params":{"names":[true]}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"trigger.call","params":{"name":"wave","numbers":["1"]}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"trigger.call","params":{"name":"wave","numbers":[1.5]}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"net.sendRpc","params":{"name":"wave","toSelf":"yes"}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"parameter.setNumbers","params":{"values":{"Speed":"fast"}}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"parameter.setNumbers","params":{"values":{"Speed":NaN}}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"trigger.call","params":{"name":"wave","texts":[null]}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"dictionary.setValues","params":{"name":"a","values":{"b":null}}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"pose.setRoot","params":{"position":[1,2]}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"audioLink.setThemeColors","params":{"colors":["red"]}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"pose.setBones","params":{"bones":[{"rotation":[0,0,0,1]}]}}""",
        RpcErrorCode.InvalidParameters
    )]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":"pose.clear"} {}""", RpcErrorCode.ParseError)]
    [DataRow(
        """{"jsonrpc":"2.0","id":1,"method":"pose.setBones","params":{"bones":[{"bone":"tail"}]}}""",
        RpcErrorCode.InvalidParameters
    )]
    public void Handle_MessageItCannotTake_TellsWhy(string message, RpcErrorCode code)
    {
        Pair();

        Refuses(code, message);

        Assert.IsEmpty(_api.Calls);
        Assert.IsEmpty(_faults);
    }

    [TestMethod]
    public void Handle_MethodFails_AnswersAndReports()
    {
        Pair();
        InvalidOperationException failure = new("Unity is busy.");
        _ = _api.Fails("Avatar.Get", failure);

        Refuses(RpcErrorCode.InternalError, """{"jsonrpc":"2.0","id":1,"method":"avatar.get"}""");

        Assert.AreEqual(("avatar.get", failure), Assert.ContainsSingle(_faults));
    }

    [TestMethod]
    public void Handle_Batch_AnswersEachRequestAndNoNotification()
    {
        Pair();
        _ = _api.Answers("Parameters.GetNumber", 1f);

        string answer = AnswerTo(
            """
            [
              {"jsonrpc":"2.0","id":"a","method":"parameter.getNumber","params":{"name":"x"}},
              {"jsonrpc":"2.0","method":"pose.clear"},
              {"jsonrpc":"2.0","id":2,"method":"missing"}
            ]
            """
        );

        var answers = JArray.Parse(answer);
        Assert.AreSequenceEqual(["a", "2"], answers.Select(static a => Field(a, "id").ToString()));
        Assert.AreEqual(1, Field(answers[0], "result").Value<int>());
        Assert.HasCount(2, _api.Calls);
    }

    [TestMethod]
    public void Handle_Notification_IsDoneWithoutAnAnswer()
    {
        Pair();

        Assert.IsNull(_session.Handle("""{"jsonrpc":"2.0","method":"pose.clear"}"""));
        Assert.IsNull(_session.Handle("""{"jsonrpc":"2.0","method":"no.such"}"""));

        _ = _api.Took("Pose.Clear");
    }

    [TestMethod]
    public void Handle_DeeplyNestedMessage_IsRefusedBeforeItIsRead() =>
        Refuses(RpcErrorCode.ParseError, new string('[', 100_000));

    [TestMethod]
    public void Three_FewerOrMoreValues_AreFilledOrRefused()
    {
        Assert.AreSequenceEqual([7, 0, 0], RpcParameters.Three([7], 0, "numbers"));
        Assert.AreSequenceEqual(["", "", ""], RpcParameters.Three(given: null, "", "texts"));
        RpcException error = Assert.ThrowsExactly<RpcException>(static () =>
            RpcParameters.Three([1, 2, 3, 4], 0, "numbers")
        );
        Assert.AreEqual(RpcErrorCode.InvalidParameters, error.Code);
    }

    private static string Pairing(string token) =>
        new JObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = 1,
            ["method"] = "auth.pair",
            ["params"] = new JObject { ["token"] = token },
        }.ToString();

    private static JToken Field(JToken json, string name) =>
        json[name] ?? throw new AssertFailedException($"There is no {name} in {json}.");

    private void Pair() => _ = _session.Handle(Pairing(Token));

    private JObject Handle(string message) => JObject.Parse(AnswerTo(message));

    private string AnswerTo(string message) =>
        _session.Handle(message) ?? throw new AssertFailedException("No answer.");

    private void Refuses(RpcErrorCode code, string message)
    {
        JObject answer = Handle(message);
        Assert.IsNull(answer["result"]);
        Assert.AreEqual((int)code, Field(Field(answer, "error"), "code").Value<int>());
    }
}
