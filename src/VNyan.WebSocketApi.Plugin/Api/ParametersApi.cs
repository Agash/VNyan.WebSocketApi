using VNyanInterface;

namespace VNyan.WebSocketApi.Api;

/// <inheritdoc/>
internal sealed class ParametersApi(ApiConnection connection) : IParametersApi
{
    private static IParameterInterface Parameters => VNyanInterface.VNyanInterface.VNyanParameter;

    public static float Number(string name) => Parameters.getVNyanParameterFloat(name);

    public static string Text(string name) =>
        Parameters.getVNyanParameterString(name) ?? string.Empty;

    public float GetNumber(string name) => Number(name);

    public string GetText(string name) => Text(name);

    public void SetNumbers(Dictionary<string, float> values)
    {
        foreach ((string name, float value) in values)
        {
            Parameters.setVNyanParameterFloat(name, value);
        }
    }

    public void SetTexts(Dictionary<string, string> values)
    {
        foreach ((string name, string value) in values)
        {
            Parameters.setVNyanParameterString(name, value);
        }
    }

    public string Fill(string text) => Parameters.fillStringWithParameters(text) ?? string.Empty;

    public HeartRate HeartRate() =>
        new(
            Parameters.getInternalParameter(InternalParameterType.Heartbeat),
            Parameters.getInternalParameter(InternalParameterType.Hearpercent)
        );

    public Dictionary<string, float> WatchNumbers(string[] names) =>
        names
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(static n => n, connection.Watches.WatchNumber, StringComparer.Ordinal);

    public Dictionary<string, string> WatchTexts(string[] names) =>
        names
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(static n => n, connection.Watches.WatchText, StringComparer.Ordinal);

    public void Unwatch(string[]? names) => connection.Watches.End(names);
}
