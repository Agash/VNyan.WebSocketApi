#:project ../../src/VNyan.Client/VNyan.Client.csproj
#:property GenerateDocumentationFile=false
using System.Collections.Immutable;
using System.Numerics;
using VNyan.Client;

// Tries the API with a running VNyan, and puts back what it changes. Pass the pairing token from the plugin's window.
const string Name = "WebSocketApiSmoke";

await using VNyanClient vnyan = new(
    new()
    {
        Token = args is [string token]
            ? token
            : Environment.GetEnvironmentVariable("VNYAN_API_TOKEN") ?? string.Empty,
    }
);
TaskCompletionSource<TriggerCalledEventArgs> triggerCalled = new();
TaskCompletionSource<NumberChangedEventArgs> numberChanged = new();
vnyan.TriggerCalled += (_, e) =>
{
    if (e.Name == Name)
    {
        _ = triggerCalled.TrySetResult(e);
    }
};
vnyan.NumberChanged += (_, e) => numberChanged.TrySetResult(e);
await vnyan.ConnectAsync();
Console.WriteLine($"{vnyan.Server}");

_ = await vnyan.Parameters.WatchNumbersAsync([Name]);
await vnyan.Parameters.SetNumberAsync(Name, 42);
NumberChangedEventArgs number = await numberChanged.Task.WaitAsync(TimeSpan.FromSeconds(5));
Console.WriteLine(
    $"Parameter: read {await vnyan.Parameters.GetNumberAsync(Name)}, the event said {number.Value}"
);
await vnyan.Parameters.UnwatchAsync();
await vnyan.Parameters.SetNumberAsync(Name, 0);

await vnyan.Dictionaries.SetValueAsync(Name, "key", "value");
Console.WriteLine($"Dictionary: {await vnyan.Dictionaries.GetValueAsync(Name, "key")}");
await vnyan.Dictionaries.ClearAsync(Name);

await vnyan.Triggers.CallAsync(Name, [1, 2, 3], ["a", "b", "c"]);
TriggerCalledEventArgs trigger = await triggerCalled.Task.WaitAsync(TimeSpan.FromSeconds(5));
Console.WriteLine(
    $"Trigger: {string.Join(", ", trigger.Numbers)}, {string.Join(", ", trigger.Texts)}"
);

AvatarInfo avatar = await vnyan.Avatar.GetAsync();
Console.WriteLine(
    $"Avatar: {avatar.Name ?? "none"}, {avatar.Meshes.Length} meshes with blend shapes"
);
ImmutableDictionary<string, float> shapes = await vnyan.BlendShapes.ListAsync();
Console.WriteLine($"Blend shapes: {shapes.Count}");
if (avatar.Name is not null)
{
    foreach (float value in (float[])[0.5f, 1])
    {
        await vnyan.BlendShapes.SetOverrideAsync("Joy", value);
        await Task.Delay(TimeSpan.FromSeconds(1));
        Console.WriteLine($"Joy held at {value}: {await vnyan.BlendShapes.GetAsync("Joy")}");
    }

    await vnyan.BlendShapes.ClearOverrideAsync("Joy");
    await vnyan.Pose.SetBonesAsync([
        new(Bone.Head, Quaternion.CreateFromYawPitchRoll(0, 0, MathF.PI / 8)),
    ]);
    Console.WriteLine("The head is tilted for two seconds");
    await Task.Delay(TimeSpan.FromSeconds(2));
    await vnyan.Pose.ClearAsync();
}

Console.WriteLine($"Spout2 cameras: {(await vnyan.Cameras.ListAsync()).Length}");
Console.WriteLine($"Players: {(await vnyan.Net.PlayersAsync()).Length}");
Console.WriteLine("Everything works");
