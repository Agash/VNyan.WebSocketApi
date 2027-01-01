using UnityEngine;
using VNyan.WebSocketApi.Api;
using WebSocketSharp;
using WebSocketSharp.Server;

namespace VNyan.WebSocketApi;

/// <summary>
/// The connection of one application. The WebSocket server calls it on threads of its own; everything it does with VNyan
/// happens on the main thread.
/// </summary>
internal sealed class ApiConnection : WebSocketBehavior
{
    private readonly Queue<string> _toSend = new();
    private ApiHost? _host;
    private PairingGuard? _pairing;
    private RpcSession? _session;
    private bool _isSending;

    public ApiConnection() =>
        Watches = new(ParametersApi.Number, ParametersApi.Text, change => Post(change.Frame));

    /// <summary>Gets the parameters it watches.</summary>
    public ParameterWatches Watches { get; }

    public void Initialize(ApiHost host, PairingGuard pairing)
    {
        _host = host;
        _pairing = pairing;
    }

    public bool Wants(string name) => _session?.Wants(name) == true;

    /// <summary>
    /// Sends a message, unless the application has disconnected. Messages go out one after the other, since the server
    /// would send those that overlap in any order, and without holding up VNyan's main thread.
    /// </summary>
    public void Post(string frame)
    {
        lock (_toSend)
        {
            _toSend.Enqueue(frame);
            if (_isSending)
            {
                return;
            }

            _isSending = true;
        }

        SendNext();
    }

    protected override void OnOpen()
    {
        if (_host is not { } host || _pairing is not { } pairing)
        {
            return;
        }

        _session = new RpcSession(
            new ApiInfo(
                WebSocketApiManifest.PluginVersion,
                VNyanApiDispatcher.ProtocolVersion,
                host.AppVersion,
                host.UnityVersion
            ),
            new VNyanApi(host, this),
            pairing,
            UserEndPoint.Address.ToString(),
            static (method, ex) => Debug.LogError($"[WebSocketApi] {method} failed: {ex}")
        );
        host.Post(() => host.Add(this));
    }

    protected override void OnClose(CloseEventArgs e) => _host?.Post(() => _host.Remove(this));

    protected override void OnMessage(MessageEventArgs e)
    {
        // Messages are text. Without one the session answers that it cannot read it.
        string frame = e.IsText ? e.Data : string.Empty;
        _host?.Post(() =>
        {
            if (ReadyState is WebSocketState.Open && _session?.Handle(frame) is { } answer)
            {
                Post(answer);
            }
        });
    }

    private void SendNext()
    {
        string frame;
        lock (_toSend)
        {
            if (ReadyState is not WebSocketState.Open)
            {
                _toSend.Clear();
            }

            if (!_toSend.TryDequeue(out frame))
            {
                _isSending = false;
                return;
            }
        }

        SendAsync(frame, _ => SendNext());
    }
}
