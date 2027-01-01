using System.Numerics;
using VNyanInterface;

namespace VNyan.WebSocketApi.Api;

/// <inheritdoc/>
internal sealed class NetApi : INetApi
{
    private static IVNyanNetInterface Net => VNyanInterface.VNyanInterface.VNyanNet;

    public NetPlayer[] Players() =>
        [.. Names().Select(static name => new NetPlayer(name, Net.getPlayerSlot(name)))];

    public void SetPlayerSlot(string player, int slot)
    {
        if (!Names().Contains(player, StringComparer.Ordinal))
        {
            throw RpcException.NotFound($"There is no player '{player}'.");
        }

        Net.setPlayerSlot(player, slot);
    }

    public PlayerSlot GetSlot(int slot) =>
        new(
            VNyanValues.FromVNyan(Net.getPlayerSlotPosition(slot)),
            VNyanValues.FromVNyan(Net.getPlayerSlotRotation(slot)),
            VNyanValues.FromVNyan(Net.getPlayerSlotScale(slot))
        );

    public void PlaceSlot(int slot, Vector3? position, Quaternion? rotation, Vector3? scale)
    {
        if (position is { } place)
        {
            Net.setPlayerSlotPosition(slot, VNyanValues.ToVNyan(place));
        }

        if (rotation is { } direction)
        {
            Net.setPlayerSlotRotation(slot, VNyanValues.ToVNyan(direction));
        }

        if (scale is { } size)
        {
            Net.setPlayerSlotScale(slot, VNyanValues.ToVNyan(size));
        }
    }

    public void SendRpc(string name, string[]? texts, float[]? numbers, bool? toSelf)
    {
        string[] t = RpcParameters.Three(texts, string.Empty, nameof(texts));
        float[] n = RpcParameters.Three(numbers, 0f, nameof(numbers));
        Net.sendRPC(name, t[0], t[1], t[2], n[0], n[1], n[2], toSelf ?? false);
    }

    private static List<string> Names() => Net.getPlayers() ?? [];
}
