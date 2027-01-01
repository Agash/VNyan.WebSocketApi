namespace VNyan.Client;

/// <content>Shorter calls for a single blend shape.</content>
public sealed partial class BlendShapesApi
{
    /// <summary>Holds a blend shape at a value, over the tracking. Node graphs share these overrides.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="value">The value.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when VNyan has done it.</returns>
    /// <exception cref="VNyanException">VNyan refused it, did not answer in time, or is not connected.</exception>
    public Task SetOverrideAsync(string name, float value, CancellationToken ct = default) =>
        SetOverridesAsync(
            new Dictionary<string, float>(StringComparer.Ordinal) { [name] = value },
            ct
        );

    /// <summary>Gives a blend shape back to the tracking.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when VNyan has done it.</returns>
    /// <exception cref="VNyanException">VNyan refused it, did not answer in time, or is not connected.</exception>
    public Task ClearOverrideAsync(string name, CancellationToken ct = default) =>
        ClearOverridesAsync([name], ct);

    /// <summary>Holds a blend shape of the meshes at a weight, on every mesh of the avatar that has it.</summary>
    /// <param name="name">Its name in the mesh.</param>
    /// <param name="weight">The weight.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when VNyan has done it.</returns>
    /// <exception cref="VNyanException">VNyan refused it, did not answer in time, or is not connected.</exception>
    public Task SetMeshOverrideAsync(string name, float weight, CancellationToken ct = default) =>
        SetMeshOverridesAsync(
            new Dictionary<string, float>(StringComparer.Ordinal) { [name] = weight },
            ct
        );

    /// <summary>Ends the override of a blend shape of the meshes.</summary>
    /// <param name="name">Its name in the mesh.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when VNyan has done it.</returns>
    /// <exception cref="VNyanException">VNyan refused it, did not answer in time, or is not connected.</exception>
    public Task ClearMeshOverrideAsync(string name, CancellationToken ct = default) =>
        ClearMeshOverridesAsync([name], ct);
}
