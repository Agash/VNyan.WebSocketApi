using VNyanInterface;

namespace VNyan.WebSocketApi.Api;

/// <inheritdoc/>
internal sealed class TriggersApi : ITriggersApi
{
    private static ITriggerInterface Triggers => VNyanInterface.VNyanInterface.VNyanTrigger;

    public void Call(string name, int[]? numbers, string[]? texts)
    {
        int[] n = RpcParameters.Three(numbers, 0, nameof(numbers));
        string[] t = RpcParameters.Three(texts, string.Empty, nameof(texts));
        Triggers.callTrigger(name, n[0], n[1], n[2], t[0], t[1], t[2]);
    }

    public void Enqueue(string queue, string name, TimeSpan? wait, int[]? numbers, string[]? texts)
    {
        double milliseconds = wait?.TotalMilliseconds ?? 0;
        if (milliseconds is < 0 or > int.MaxValue)
        {
            throw RpcException.InvalidParameters("'wait' is at most 24 days and not negative.");
        }

        int[] n = RpcParameters.Three(numbers, 0, nameof(numbers));
        string[] t = RpcParameters.Three(texts, string.Empty, nameof(texts));
        Triggers.enqueueTrigger(queue, (int)milliseconds, name, n[0], n[1], n[2], t[0], t[1], t[2]);
    }

    public void ResetQueue(string queue) => Triggers.resetQueue(queue);
}
