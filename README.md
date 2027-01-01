# VNyan.WebSocketApi

A [VNyan](https://vnyan.net) plugin that serves a JSON-RPC 2.0 API over a WebSocket, and
**VNyan.Client**, the .NET client for it. Streaming and automation tools read and control VNyan with it: parameters,
triggers, dictionaries, blend shapes, bones, Spout2 cameras and VNyanNet.

| Package or file | What it is |
| --- | --- |
| `Agash.VNyan.WebSocketApi.dll` | The plugin. It goes into VNyan's `Items\Assemblies` folder. |
| `VNyan.Client` | The client, for .NET 11 and .NET 10. Works with trimming and Native AOT. |
| `VNyan.Client.DependencyInjection` | `AddVNyanClient` for Microsoft.Extensions.DependencyInjection. |

## What works without the plugin

VNyan has receivers of its own. They only take messages: VNyan does not say whether anything happened, and tells nothing
by itself. `VNyan.Client` sends to two of them:

| Receiver | Class | Reaches |
| --- | --- | --- |
| Rest API, port 8069 | `VNyanActionSender` | API Message nodes |
| WebSocket, port 8000, started in VNyan under Settings, Misc | `VNyanMessageSender` | WebSocket Command nodes |

```csharp
using HttpClient http = new();
VNyanActionSender actions = new(http);
await actions.SendAsync("spin", new Dictionary<string, string> { ["speed"] = "10" });

await using VNyanMessageSender messages = new();
await messages.SendAsync("wave");
```

VNyan also takes parameters over OSC and motion over the VMC protocol, for which there are libraries of their own.

Everything below needs the plugin: reading anything, events, calling triggers directly, blend shapes, bones and cameras.

## Installing the plugin

1. Download `Agash.VNyan.WebSocketApi.dll` from the [releases](https://github.com/Agash/VNyan.WebSocketApi/releases) and
   put it into `Items\Assemblies` in VNyan's folder.
2. In VNyan, open Settings, Misc and allow third-party plugins.
3. Start VNyan again.
4. Open Plugins, WebSocket API, and press **Copy pairing token**. The window also has the port, 19072 unless you change it.

It needs VNyan 1.7.5 or newer.

### VNyan on another computer

The plugin accepts applications on its own computer only. For a setup with two computers:

1. Turn on **Allow other computers** in the plugin's window.
2. Let the firewall of VNyan's computer accept incoming connections on the plugin's TCP port, for private networks only.
3. Connect to that computer: `new() { Endpoint = new("ws://192.168.1.20:19072/"), Token = token }`.

**The connection is not encrypted.** Anyone who can read the network's traffic can read the pairing token with it and
control VNyan, so use it in a network you trust and never forward the port to the internet. Pairing stays required, and
five wrong tokens make an address wait for a minute.

## Connecting

```csharp
await using VNyanClient vnyan = new(new() { Token = token });
await vnyan.ConnectAsync();

vnyan.TriggerCalled += (_, e) => Console.WriteLine($"{e.Name} was called");
await vnyan.Triggers.CallAsync("wave", numbers: [3], texts: ["Mia"]);
```

`ConnectAsync` pairs and subscribes to the events. A call that VNyan refuses throws a `VNyanException` whose `Code` says
why, `NotFound` or `Unauthorized` for example. When the connection ends, waiting calls fail and `Disconnected` is raised;
`ConnectAsync` connects again.

With dependency injection:

```csharp
using VNyan.Client.DependencyInjection;

services.AddVNyanClient(options => options.Token = token);
```

[docs/Client.md](docs/Client.md) shows what the client can do, and [docs/Plugin.md](docs/Plugin.md) how the plugin works
and is built.

## The protocol

Every method, record and event is described in [`protocol/vnyan-api.txt`](protocol/vnyan-api.txt). A source generator
writes the plugin's side and the client's from it. For a client in another language it is all there is to know, along
with [JSON-RPC 2.0](https://www.jsonrpc.org/specification): send each message as a text frame, with named parameters,
and pair first.

```json
{"jsonrpc":"2.0","id":1,"method":"auth.pair","params":{"token":"..."}}
{"jsonrpc":"2.0","id":2,"method":"events.subscribe","params":{"events":["trigger.called"]}}
{"jsonrpc":"2.0","id":3,"method":"trigger.call","params":{"name":"wave","numbers":[3],"texts":["Mia"]}}
```

An event arrives as a notification with its name and data:

```json
{"jsonrpc":"2.0","method":"event","params":{"name":"trigger.called","data":{"name":"wave","numbers":[3,0,0],"texts":["Mia","",""]}}}
```

`vnyan.CallAsync` calls a method the client has none for, and `UnknownEventReceived` gets such events.

## License

MIT
