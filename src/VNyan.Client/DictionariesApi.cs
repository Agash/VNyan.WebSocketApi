namespace VNyan.Client;

/// <content>A shorter call for a single value.</content>
public sealed partial class DictionariesApi
{
    /// <summary>Sets one value of a dictionary and leaves its others.</summary>
    /// <param name="name">The dictionary's name.</param>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when VNyan has done it.</returns>
    /// <exception cref="VNyanException">VNyan refused it, did not answer in time, or is not connected.</exception>
    public Task SetValueAsync(
        string name,
        string key,
        string value,
        CancellationToken ct = default
    ) =>
        SetValuesAsync(
            name,
            new Dictionary<string, string>(StringComparer.Ordinal) { [key] = value },
            ct
        );
}
