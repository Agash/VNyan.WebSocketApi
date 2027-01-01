#pragma warning disable RS0030 // VNyan's side of the protocol is written with Newtonsoft.Json.
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using VNyan.Client;
using VNyan.Client.DependencyInjection;

namespace VNyan.WebSocketApi.Tests;

/// <summary>The connection: pairing, events, and how it ends.</summary>
[TestClass]
public sealed class VNyanClientTests(TestContext testContext)
{
    private CancellationToken Ct => testContext.CancellationToken;

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Connect_WithTheToken_KnowsTheVersionsAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);

        await client.ConnectAsync(Ct);

        Assert.IsTrue(client.IsConnected);
        Assert.AreEqual(new Client.ApiInfo("0.1.0", 1, "1.7.5c", "2022.3.62f3"), client.Server);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Connect_WithTheWrongToken_IsRefusedAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);

        VNyanException error = await Assert.ThrowsExactlyAsync<VNyanException>(() =>
            plugin.ConnectAsync(Ct, static options => options.Token = "guess")
        );

        Assert.AreEqual(VNyanErrorCode.Unauthorized, error.Code);
        Assert.AreEqual("auth.pair", error.Method);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow(0, "Update the plugin")]
    [DataRow(2, "Update the application")]
    public async Task Connect_ToAnotherProtocol_SaysWhatToUpdateAsync(int protocol, string advice)
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(
            Ct,
            new ApiInfo("9.9", protocol, "1.7.5c", "2022.3")
        );

        await using VNyanClient client = new(
            new() { Endpoint = plugin.Endpoint, Token = FakePlugin.Token }
        );

        VNyanException error = await Assert.ThrowsExactlyAsync<VNyanException>(() =>
            client.ConnectAsync(Ct)
        );

        Assert.Contains(advice, error.Message);
        Assert.IsFalse(client.IsConnected);
        Assert.IsNotNull(client.Server);
        Assert.AreEqual("9.9", client.Server.PluginVersion);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Connect_NothingListens_SaysSoAsync()
    {
        await using VNyanClient client = new(new() { Endpoint = new("ws://127.0.0.1:1/") });

        VNyanException error = await Assert.ThrowsExactlyAsync<VNyanException>(() =>
            client.ConnectAsync(Ct)
        );

        Assert.Contains("127.0.0.1:1", error.Message);
        Assert.IsFalse(client.IsConnected);
        _ = await Assert.ThrowsExactlyAsync<VNyanException>(() => client.Avatar.GetAsync(Ct));
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Events_Sent_AreRaisedTypedAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);
        List<string> raised = [];
        TaskCompletionSource last = new(TaskCreationOptions.RunContinuationsAsynchronously);
        client.AvatarChanged += (_, e) => raised.Add($"avatar {e.Name ?? "none"}");
        client.TriggerCalled += (_, e) =>
            raised.Add(
                $"{e.Name} {string.Join('+', e.Texts)} {e.Numbers.Sum().ToString(CultureInfo.InvariantCulture)}"
            );
        client.PlayerConnected += (_, e) => raised.Add($"player {e.Player}");
        client.RpcCalled += (_, e) => raised.Add($"rpc {e.Name} {e.Player} {e.Numbers.Length}");
        client.NumberChanged += (_, e) =>
            raised.Add($"{e.Name} {e.Value.ToString(CultureInfo.InvariantCulture)}");
        client.TextChanged += (_, e) => raised.Add($"{e.Name} {e.Value}");
        client.UnknownEventReceived += (_, e) =>
        {
            raised.Add($"unknown {e.Name}");
            last.SetResult();
        };

        // A key twice: neither of the two avatars is reported.
        await plugin.SendAsync(
            """{"method":"event","params":{"name":"avatar.changed","data":{"name":"One","name":"Two"}}}""",
            Ct
        );
        await plugin.PublishAsync(VNyanEvents.AvatarChanged("Fox"), Ct);
        await plugin.PublishAsync(VNyanEvents.AvatarChanged(name: null), Ct);
        await plugin.PublishAsync(VNyanEvents.TriggerCalled("hit", [1, 2, 0], ["a", "b", ""]), Ct);
        await plugin.PublishAsync(VNyanEvents.PlayerConnected("Mia"), Ct);
        await plugin.PublishAsync(VNyanEvents.RpcCalled("hug", "Mia", ["", "", ""], [1, 2, 3]), Ct);
        await plugin.PublishAsync(
            VNyanEvents.NumberChanged("Speed", 1.5f),
            Ct,
            isSubscribable: false
        );
        await plugin.PublishAsync(
            VNyanEvents.TextChanged("Song", "Tea"),
            Ct,
            isSubscribable: false
        );
        await plugin.SendAsync(
            """{"jsonrpc":"2.0","method":"event","params":{"name":"new.thing","data":{}}}""",
            Ct
        );
        await last.Task.WaitAsync(Ct);

        Assert.AreSequenceEqual(
            [
                "avatar Fox",
                "avatar none",
                "hit a+b+ 3",
                "player Mia",
                "rpc hug Mia 3",
                "Speed 1.5",
                "Song Tea",
                "unknown new.thing",
            ],
            raised
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Events_OnlySome_LeavesTheOthersOutAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct, static options =>
            options.Events = [VNyanEventNames.AvatarChanged]
        );
        TaskCompletionSource opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
        bool hasChanged = false;
        client.TriggerCalled += (_, _) => hasChanged = true;
        client.AvatarChanged += (_, _) => opened.SetResult();

        await plugin.PublishAsync(VNyanEvents.TriggerCalled("wave", [0, 0, 0], ["", "", ""]), Ct);
        await plugin.PublishAsync(VNyanEvents.AvatarChanged("Fox"), Ct);
        await opened.Task.WaitAsync(Ct);

        Assert.IsFalse(hasChanged);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Events_UnreadableOrWithAFailingHandler_LeaveTheConnectionAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);
        _ = plugin.Api.Answers("Parameters.GetNumber", 3f);
        client.AvatarChanged += static (_, _) => throw new InvalidOperationException("Handler");

        await plugin.SendAsync("no json", Ct);
        await plugin.SendAsync("""{"method":"event","params":{}}""", Ct);
        await plugin.SendAsync(
            """{"method":"event","params":{"name":"trigger.called","data":{"name":1}}}""",
            Ct
        );
        await plugin.PublishAsync(VNyanEvents.AvatarChanged("Fox"), Ct);

        Assert.AreEqual(3, await client.Parameters.GetNumberAsync("Speed", Ct));
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Call_Refused_CarriesTheReasonAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);
        _ = plugin.Api.Fails("Cameras.Remove", RpcException.NotFound("There is no such camera."));

        VNyanException missing = await Assert.ThrowsExactlyAsync<VNyanException>(() =>
            client.Cameras.RemoveAsync("Side", Ct)
        );
        VNyanException unknown = await Assert.ThrowsExactlyAsync<VNyanException>(() =>
            client.CallAsync("future.method", ct: Ct)
        );

        Assert.AreEqual(VNyanErrorCode.NotFound, missing.Code);
        Assert.AreEqual("camera.remove", missing.Method);
        Assert.Contains("There is no such camera.", missing.Message);
        Assert.AreEqual(VNyanErrorCode.MethodNotFound, unknown.Code);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Call_AnyMethod_GivesTheRawResultAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);
        _ = plugin.Api.Answers("Parameters.GetText", "wave");

        JsonElement text = await client.CallAsync(
            "parameter.getText",
            new() { ["name"] = "Song" },
            Ct
        );

        Assert.AreEqual("\"wave\"", text.GetRawText());
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Call_NoAnswer_EndsAfterTheTimeoutAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct, isSilent: true);
        await using VNyanClient client = await plugin.ConnectAsync(Ct, static options =>
            options.RequestTimeout = TimeSpan.FromSeconds(1)
        );

        VNyanException error = await Assert.ThrowsExactlyAsync<VNyanException>(() =>
            client.Pose.ClearAsync(Ct)
        );

        Assert.IsInstanceOfType<TimeoutException>(error.InnerException);
        Assert.AreEqual("pose.clear", error.Method);
        Assert.IsTrue(client.IsConnected);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task VNyanEnds_WaitingCallsFailAndItConnectsAgainAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct, isSilent: true);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);
        TaskCompletionSource disconnected = new(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Disconnected += (_, _) => disconnected.TrySetResult();
        Task clearing = client.Pose.ClearAsync(Ct);

        await plugin.AbortAsync(Ct);

        _ = await Assert.ThrowsExactlyAsync<VNyanException>(() => clearing);
        await disconnected.Task.WaitAsync(Ct);
        Assert.IsFalse(client.IsConnected);
        await client.ConnectAsync(Ct);
        Assert.IsTrue(client.IsConnected);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Disconnect_ThenDispose_RefusesCallsAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        VNyanClient client = await plugin.ConnectAsync(Ct);

        await client.DisconnectAsync(Ct);
        _ = await Assert.ThrowsExactlyAsync<VNyanException>(() => client.Pose.ClearAsync(Ct));

        await client.DisposeAsync();
        _ = await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() =>
            client.Pose.ClearAsync(Ct)
        );
        _ = await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => client.ConnectAsync(Ct));
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task AddVNyanClient_Configured_IsOneClientWithTheOptionsAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using ServiceProvider services = new ServiceCollection()
            .AddVNyanClient(options =>
            {
                options.Endpoint = plugin.Endpoint;
                options.Token = FakePlugin.Token;
            })
            .BuildServiceProvider();

        VNyanClient client = services.GetRequiredService<VNyanClient>();
        await client.ConnectAsync(Ct);

        Assert.IsTrue(client.IsConnected);
        Assert.AreSame(client, services.GetRequiredService<VNyanClient>());
    }
}
