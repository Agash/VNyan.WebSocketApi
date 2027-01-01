#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi;

/// <summary>
/// The JSON-RPC 2.0 side of one connection: pairs it, keeps what it subscribed to, and answers its requests. It knows
/// nothing of the WebSocket and of VNyan.
/// </summary>
/// <remarks>Everything runs on VNyan's main thread, where Unity's objects can be used.</remarks>
/// <param name="info">What a client is told once it has paired.</param>
/// <param name="api">What answers the methods for this connection.</param>
/// <param name="pairing">Decides whether the client may pair.</param>
/// <param name="address">Where the client is.</param>
/// <param name="onFault">Told when a method failed in a way it did not expect.</param>
[SuppressMessage(
    "Design",
    "CA1031",
    Justification = "VNyan can throw anything, and the client has to get an answer."
)]
public sealed class RpcSession(
    ApiInfo info,
    IVNyanApi api,
    PairingGuard pairing,
    string address,
    Action<string, Exception> onFault
)
{
    // A text that looks like a date stays the text it is, and a client cannot exhaust the stack with nested lists.
    private static readonly JsonSerializerSettings _reading = new()
    {
        CheckAdditionalContent = true,
        DateParseHandling = DateParseHandling.None,
        MaxDepth = 64,
    };

    private readonly HashSet<string> _events = [with(StringComparer.Ordinal)];

    /// <summary>Gets a value indicating whether the client has presented the pairing token.</summary>
    public bool IsPaired { get; private set; }

    /// <summary>Whether the client is to be sent an event.</summary>
    /// <param name="name">The event's name.</param>
    /// <returns>Whether it is paired and subscribed.</returns>
    public bool Wants(string name) => IsPaired && _events.Contains(name);

    /// <summary>Answers a message with a request, a notification, or a batch of them.</summary>
    /// <param name="frame">The message.</param>
    /// <returns>The answer, or null when there is none to give.</returns>
    public string? Handle(string frame)
    {
        JToken message;
        try
        {
            message = JsonConvert.DeserializeObject<JToken>(frame, _reading) ?? JValue.CreateNull();
        }
        catch (JsonException ex)
        {
            return Error(id: null, RpcErrorCode.ParseError, ex.Message).ToString(Formatting.None);
        }

        if (message is not JArray { Count: > 0 } batch)
        {
            return Answer(message)?.ToString(Formatting.None);
        }

        JArray answers = [];
        foreach (JToken request in batch)
        {
            if (Answer(request) is { } answer)
            {
                answers.Add(answer);
            }
        }

        return answers.Count == 0 ? null : answers.ToString(Formatting.None);
    }

    private static JObject Error(JToken? id, RpcErrorCode code, string message) =>
        new()
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id ?? JValue.CreateNull(),
            ["error"] = new JObject { ["code"] = (int)code, ["message"] = message },
        };

    private JObject? Answer(JToken message)
    {
        if (
            message is not JObject request
            || request["jsonrpc"] is not JValue { Value: "2.0" }
            || request["method"] is not JValue { Value: string method }
        )
        {
            return Error(
                id: null,
                RpcErrorCode.InvalidRequest,
                "This is not a JSON-RPC 2.0 request."
            );
        }

        // A request without an id is a notification, which gets no answer (section 4.1).
        JToken? id = request["id"];
        try
        {
            JToken result = Call(method, request["params"]);
            return id is null
                ? null
                : new JObject
                {
                    ["jsonrpc"] = "2.0",
                    ["id"] = id,
                    ["result"] = result,
                };
        }
        catch (RpcException ex)
        {
            return id is null ? null : Error(id, ex.Code, ex.Message);
        }
        catch (Exception ex)
        {
            // Whatever failed in VNyan, the client gets an answer and does not wait.
            onFault(method, ex);
            return id is null ? null : Error(id, RpcErrorCode.InternalError, ex.Message);
        }
    }

    private JToken Call(string method, JToken? given)
    {
        JObject? parameters = given switch
        {
            null or { Type: JTokenType.Null } => null,
            JObject named => named,
            _ => throw RpcException.InvalidParameters("The parameters have to be named."),
        };
        if (method == "auth.pair")
        {
            IsPaired = false;
            pairing.Check(address, RpcParameters.Required<string>(parameters, "token"));
            IsPaired = true;
            return RpcJson.Write(info);
        }

        if (!IsPaired)
        {
            throw new RpcException(
                RpcErrorCode.Unauthorized,
                "Pair first, with auth.pair and the token that the plugin's window in VNyan copies."
            );
        }

        switch (method)
        {
            case "events.subscribe":
                _events.UnionWith(RpcParameters.Required<string[]>(parameters, "events"));
                _events.IntersectWith(VNyanEvents.Subscribable);
                return new JArray(_events.OrderBy(static e => e, StringComparer.Ordinal));
            case "events.unsubscribe":
                _events.ExceptWith(RpcParameters.Required<string[]>(parameters, "events"));
                return JValue.CreateNull();
            default:
                return VNyanApiDispatcher.Dispatch(api, method, parameters);
        }
    }
}
