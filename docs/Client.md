# Using VNyan.Client

Everything here needs the plugin and a connected `VNyanClient`, called `vnyan` below.

## Parameters

```csharp
await vnyan.Parameters.SetNumberAsync("Speed", 1.5f);
await vnyan.Parameters.SetTextAsync("Song", "Tea Time");
float speed = await vnyan.Parameters.GetNumberAsync("Speed");
```

The names ignore case. VNyan makes a parameter when it is set, has no list of them, and answers 0 or an empty text for
one it does not know.

Watch a parameter to hear of its changes:

```csharp
vnyan.NumberChanged += (_, e) => Console.WriteLine($"{e.Name} is now {e.Value}");
ImmutableDictionary<string, float> current = await vnyan.Parameters.WatchNumbersAsync(["Speed"]);
```

A watch ends with the connection, so ask again after connecting again.

## Dictionaries

```csharp
await vnyan.Dictionaries.SetValueAsync("Viewers", "first", "Mia");
string? first = await vnyan.Dictionaries.GetValueAsync("Viewers", "first");
```

## Triggers

A trigger is called with up to three whole numbers and three texts, as the Call Trigger node does.

```csharp
await vnyan.Triggers.CallAsync("wave", numbers: [3], texts: ["Mia"]);
await vnyan.Triggers.EnqueueAsync("alerts", "wave", wait: TimeSpan.FromSeconds(5));
```

`TriggerCalled` is raised for every trigger VNyan calls, your own calls included.

What VNyan can do only in a node graph, such as loading an avatar, playing an animation or throwing something, is a
trigger away: put a Trigger node with a name of yours before the node, and call the trigger.

## Blend shapes

```csharp
await vnyan.BlendShapes.SetOverrideAsync("Joy", 1);
await vnyan.BlendShapes.ClearOverrideAsync("Joy");
```

An override goes over the face tracking until it is cleared, also when your application is gone. Node graphs share the
overrides. Values go from 0 to 1; VNyan's own windows show them as 0 to 100.

`SetMeshOverrideAsync` holds a blend shape of the avatar's meshes, such as one no expression uses.
`vnyan.Avatar.GetAsync()` lists their names, in which upper and lower case differ. They are given back when the
connection ends.

## Bones

```csharp
await vnyan.Pose.SetBonesAsync(
[
    new(Bone.Head, Quaternion.CreateFromYawPitchRoll(0.3f, 0, 0)),
]);
await vnyan.Pose.ClearAsync();
```

Rotations and positions are relative to the bone above. What you do not hold stays as the tracking has it, and the bones
are given back when the connection ends.

## Cameras, VNyanNet and AudioLink

`vnyan.Cameras` lists, adds, moves and removes Spout2 cameras, each of which is a source another program can show.
`vnyan.Net` has the connected players and their slots, and `SendRpcAsync` reaches the RPC nodes of their graphs.
`vnyan.AudioLink` has the four theme colors.
