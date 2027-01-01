using System.Drawing;
using System.Numerics;
using VNyan.Client;

namespace VNyan.WebSocketApi.Tests;

/// <summary>Both generated sides together: what the client is given arrives in the plugin, and the other way round.</summary>
[TestClass]
public sealed class ProtocolTests(TestContext testContext)
{
    private CancellationToken Ct => testContext.CancellationToken;

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Numbers_AndTexts_ArriveByNameAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);
        _ = plugin
            .Api.Answers("Parameters.GetNumber", 0.1f)
            .Answers("BlendShapes.List", new Dictionary<string, float> { ["Joy"] = 0.25f })
            .Answers("Dictionaries.Get", new Dictionary<string, string> { ["a.b"] = "1" });

        Assert.AreEqual(0.1f, await client.Parameters.GetNumberAsync("Speed", Ct));
        KeyValuePair<string, float> joy = Assert.ContainsSingle(
            await client.BlendShapes.ListAsync(Ct)
        );
        KeyValuePair<string, string> entry = Assert.ContainsSingle(
            await client.Dictionaries.GetAsync("Names", Ct)
        );
        await client.Parameters.SetNumberAsync("Speed", 1.5f, Ct);
        await client.Dictionaries.SetValueAsync("Names", "first", "Mia", Ct);

        Assert.AreEqual(new("Joy", 0.25f), joy);
        Assert.AreEqual(new("a.b", "1"), entry);
        _ = plugin.Api.Took("Parameters.GetNumber");
        _ = plugin.Api.Took("BlendShapes.List");
        _ = plugin.Api.Took("Dictionaries.Get");
        Assert.AreEqual(
            1.5f,
            plugin.Api.Took<Dictionary<string, float>>("Parameters.SetNumbers", 0)["Speed"]
        );
        Assert.AreEqual(
            "Mia",
            plugin.Api.Took<Dictionary<string, string>>("Dictionaries.SetValues", 1)["first"]
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("2026-12-26T10:00:00Z")]
    [DataRow("/Date(1)/")]
    [DataRow("null")]
    [DataRow("")]
    [DataRow("42")]
    public async Task Text_LikeAnotherType_StaysTheSameAsync(string text)
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);
        _ = plugin.Api.Answers("Parameters.GetText", text);

        await client.Parameters.SetTextAsync("When", text, Ct);
        string read = await client.Parameters.GetTextAsync("When", Ct);

        Assert.AreEqual(
            text,
            plugin.Api.Took<Dictionary<string, string>>("Parameters.SetTexts", 0)["When"]
        );
        Assert.AreEqual(text, read);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task OptionalParameters_LeftOut_ArriveAsNullAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);

        await client.Triggers.CallAsync("wave", ct: Ct);
        await client.Triggers.EnqueueAsync(
            "alerts",
            "wave",
            TimeSpan.FromSeconds(1.5),
            [1, 2],
            ["Mia"],
            Ct
        );
        await client.Parameters.UnwatchAsync(ct: Ct);

        Assert.AreSequenceEqual(["wave", null, null], plugin.Api.Took("Triggers.Call"));
        object?[] queued = plugin.Api.Took("Triggers.Enqueue");
        Assert.AreSequenceEqual(["alerts", "wave", TimeSpan.FromSeconds(1.5)], queued[..3]);
        Assert.AreSequenceEqual([1, 2], Assert.IsInstanceOfType<int[]>(queued[3]));
        Assert.AreSequenceEqual(["Mia"], Assert.IsInstanceOfType<string[]>(queued[4]));
        Assert.AreSequenceEqual([null], plugin.Api.Took("Parameters.Unwatch"));
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task OptionalResult_MissingOrThere_ArrivesAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);
        _ = plugin
            .Api.AnswersNull("Dictionaries.GetValue")
            .Answers("Avatar.Get", new AvatarInfo(name: null, []));

        Assert.IsNull(await client.Dictionaries.GetValueAsync("Names", "missing", Ct));
        Assert.IsNull((await client.Avatar.GetAsync(Ct)).Name);

        _ = plugin
            .Api.Answers("Dictionaries.GetValue", "Mia")
            .Answers("Avatar.Get", new AvatarInfo("Fox", [new("Face", ["Fcl_ALL_Joy"])]));
        Client.AvatarInfo avatar = await client.Avatar.GetAsync(Ct);

        Assert.AreEqual("Mia", await client.Dictionaries.GetValueAsync("Names", "first", Ct));
        Assert.AreEqual("Fox", avatar.Name);
        Client.AvatarMesh mesh = Assert.ContainsSingle(avatar.Meshes);
        Assert.AreEqual("Face", mesh.Name);
        Assert.AreSequenceEqual(["Fcl_ALL_Joy"], mesh.BlendShapes);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Bones_WithOnlyARotationOrAPosition_ArriveAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);
        Quaternion rotation = new(0.1f, 0.2f, 0.3f, 0.9f);

        await client.Pose.SetBonesAsync(
            [
                new(Client.Bone.LeftUpperArm, rotation),
                new(Client.Bone.UpperChest, Position: new Vector3(1, 2, 3)),
            ],
            Ct
        );

        BonePose[] bones = plugin.Api.Took<BonePose[]>("Pose.SetBones", 0);
        Assert.HasCount(2, bones);
        Assert.AreEqual(Bone.LeftUpperArm, bones[0].Bone);
        Assert.AreEqual(rotation, bones[0].Rotation);
        Assert.IsNull(bones[0].Position);
        Assert.IsNull(bones[0].Scale);
        Assert.AreEqual(Bone.UpperChest, bones[1].Bone);
        Assert.IsNull(bones[1].Rotation);
        Assert.AreEqual(new Vector3(1, 2, 3), bones[1].Position);
    }

    [TestMethod]
    public void Bones_OnBothSides_AreTheSame() =>
        Assert.AreSequenceEqual(Enum.GetNames<Client.Bone>(), Enum.GetNames<Bone>());

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Cameras_AndColors_ArriveAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);
        _ = plugin
            .Api.Answers<SpoutCamera[]>(
                "Cameras.List",
                [new("Side", new(1, 2, 3), Quaternion.Identity)]
            )
            .Answers<Color[]>("AudioLink.ThemeColors", [Color.Red]);

        Client.SpoutCamera camera = Assert.ContainsSingle(await client.Cameras.ListAsync(Ct));
        await client.Cameras.MoveAsync("Side", rotation: Quaternion.Identity, ct: Ct);
        Color color = Assert.ContainsSingle(await client.AudioLink.ThemeColorsAsync(Ct));
        await client.AudioLink.SetThemeColorsAsync(
            [Color.FromArgb(255, 128, 64), Color.Black, Color.White, Color.Lime],
            Ct
        );

        Assert.AreEqual(new("Side", new(1, 2, 3), Quaternion.Identity), camera);
        _ = plugin.Api.Took("Cameras.List");
        Assert.AreSequenceEqual(
            ["Side", null, Quaternion.Identity],
            plugin.Api.Took("Cameras.Move")
        );
        Assert.AreEqual(Color.Red.ToArgb(), color.ToArgb());
        _ = plugin.Api.Took("AudioLink.ThemeColors");
        Assert.AreEqual(
            Color.FromArgb(255, 128, 64).ToArgb(),
            plugin.Api.Took<Color[]>("AudioLink.SetThemeColors", 0)[0].ToArgb()
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Number_ThatJsonHasNoFormFor_IsZeroOrRefusedAsync()
    {
        await using FakePlugin plugin = await FakePlugin.StartAsync(Ct);
        await using VNyanClient client = await plugin.ConnectAsync(Ct);
        _ = plugin.Api.Answers("BlendShapes.Get", float.NaN);

        Assert.AreEqual(0, await client.BlendShapes.GetAsync("Joy", Ct));
        _ = await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() =>
            client.BlendShapes.SetOverrideAsync("Joy", float.PositiveInfinity, Ct)
        );
    }
}
