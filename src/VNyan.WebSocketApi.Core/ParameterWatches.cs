namespace VNyan.WebSocketApi;

/// <summary>
/// The parameters one application watches. VNyan tells nobody when a parameter changes, so they are compared with what
/// they were in the frame before.
/// </summary>
/// <param name="readNumber">Reads a number parameter.</param>
/// <param name="readText">Reads a text parameter.</param>
/// <param name="send">Sends the application a change.</param>
internal sealed class ParameterWatches(
    Func<string, float> readNumber,
    Func<string, string> readText,
    Action<RpcNotification> send
)
{
    private readonly Dictionary<string, float> _numbers = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string> _texts = [with(StringComparer.Ordinal)];

    public float WatchNumber(string name) => _numbers[name] = readNumber(name);

    public string WatchText(string name) => _texts[name] = readText(name);

    /// <summary>Ends the watches of some parameters, or all of them when null.</summary>
    public void End(IEnumerable<string>? names)
    {
        foreach (string name in names ?? [.. _numbers.Keys, .. _texts.Keys])
        {
            _ = _numbers.Remove(name);
            _ = _texts.Remove(name);
        }
    }

    /// <summary>Tells the application what has changed since the last time.</summary>
    public void Compare()
    {
        // The names are copied, since the values change on the way.
        foreach (string name in _numbers.Keys.ToArray())
        {
            float before = _numbers[name];
            float value = WatchNumber(name);

            // Equals, unlike ==, finds NaN equal to itself.
            if (!value.Equals(before))
            {
                send(VNyanEvents.NumberChanged(name, value));
            }
        }

        foreach (string name in _texts.Keys.ToArray())
        {
            string before = _texts[name];
            string value = WatchText(name);
            if (value != before)
            {
                send(VNyanEvents.TextChanged(name, value));
            }
        }
    }
}
