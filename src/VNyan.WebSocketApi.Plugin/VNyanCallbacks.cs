using VNyanInterface;

namespace VNyan.WebSocketApi;

/// <summary>
/// What VNyan tells plugins. Its documentation does not say on which thread, so each call goes on from the main thread. A
/// listener stays registered as long as VNyan runs, so there is one for all applications.
/// </summary>
internal sealed class VNyanCallbacks(ApiHost host)
    : ITriggerHandler,
        IRPCHandler,
        IConnectionHandler
{
    public static void Register(ApiHost host)
    {
        VNyanCallbacks callbacks = new(host);
        VNyanInterface.VNyanInterface.VNyanTrigger.registerTriggerListener(callbacks);
        VNyanInterface.VNyanInterface.VNyanNet.registerRPCListener(callbacks);
        VNyanInterface.VNyanInterface.VNyanNet.registerConnectionListener(callbacks);
    }

    /// <inheritdoc/>
    public void triggerCalled(
        string triggerName,
        int value1,
        int value2,
        int value3,
        string text1,
        string text2,
        string text3
    ) =>
        Publish(VNyanEvents.TriggerCalledName, () =>
            VNyanEvents.TriggerCalled(
                triggerName ?? string.Empty,
                [value1, value2, value3],
                [text1 ?? string.Empty, text2 ?? string.Empty, text3 ?? string.Empty]
            )
        );

    /// <inheritdoc/>
    public void rpcCalled(
        string rpcName,
        string playerName,
        string val1,
        string val2,
        string val3,
        float val4,
        float val5,
        float val6
    ) =>
        Publish(VNyanEvents.RpcCalledName, () =>
            VNyanEvents.RpcCalled(
                rpcName ?? string.Empty,
                playerName ?? string.Empty,
                [val1 ?? string.Empty, val2 ?? string.Empty, val3 ?? string.Empty],
                [val4, val5, val6]
            )
        );

    /// <inheritdoc/>
    public void playerConnected(string playerName) =>
        Publish(VNyanEvents.PlayerConnectedName, () =>
            VNyanEvents.PlayerConnected(playerName ?? string.Empty)
        );

    /// <inheritdoc/>
    public void playerDisconnected(string playerName) =>
        Publish(VNyanEvents.PlayerDisconnectedName, () =>
            VNyanEvents.PlayerDisconnected(playerName ?? string.Empty)
        );

    private void Publish(string name, Func<RpcNotification> make) =>
        host.Post(() =>
        {
            if (host.IsWanted(name))
            {
                host.Publish(make());
            }
        });
}
