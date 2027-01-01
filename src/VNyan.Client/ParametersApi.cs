namespace VNyan.Client;

/// <content>Shorter calls for a single parameter.</content>
public sealed partial class ParametersApi
{
    /// <summary>Sets a number parameter. One that does not exist yet does from then on.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="value">The number.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when VNyan has done it.</returns>
    /// <exception cref="VNyanException">VNyan refused it, did not answer in time, or is not connected.</exception>
    public Task SetNumberAsync(string name, float value, CancellationToken ct = default) =>
        SetNumbersAsync(
            new Dictionary<string, float>(StringComparer.Ordinal) { [name] = value },
            ct
        );

    /// <summary>Sets a text parameter. One that does not exist yet does from then on.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="value">The text.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when VNyan has done it.</returns>
    /// <exception cref="VNyanException">VNyan refused it, did not answer in time, or is not connected.</exception>
    public Task SetTextAsync(string name, string value, CancellationToken ct = default) =>
        SetTextsAsync(
            new Dictionary<string, string>(StringComparer.Ordinal) { [name] = value },
            ct
        );
}
