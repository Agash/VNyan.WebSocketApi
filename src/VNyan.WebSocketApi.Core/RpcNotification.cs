#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi;

/// <summary>An event to send to clients. <see cref="VNyanEvents"/> makes them.</summary>
public sealed class RpcNotification
{
    internal RpcNotification(string name, JObject data)
    {
        Name = name;
        Frame = new JObject
        {
            ["jsonrpc"] = "2.0",
            ["method"] = "event",
            ["params"] = new JObject { ["name"] = name, ["data"] = data },
        }.ToString(Formatting.None);
    }

    /// <summary>Gets the event's name.</summary>
    public string Name { get; }

    /// <summary>Gets the message to send.</summary>
    public string Frame { get; }
}
