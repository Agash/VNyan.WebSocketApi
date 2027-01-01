using VNyanInterface;

namespace VNyan.WebSocketApi.Api;

/// <inheritdoc/>
internal sealed class DictionariesApi : IDictionariesApi
{
    private static IParameterInterface Parameters => VNyanInterface.VNyanInterface.VNyanParameter;

    public Dictionary<string, string> Get(string name) =>
        VNyanValues.Texts(Parameters.getVNyanDictionaryCopy(name));

    public string? GetValue(string name, string key) =>
        Parameters.getVNyanDictionaryValue(name, key);

    public void SetValues(string name, Dictionary<string, string> values)
    {
        foreach ((string key, string value) in values)
        {
            Parameters.setVNyanDictionaryValue(name, key, value);
        }
    }

    public void Clear(string name) => Parameters.clearVNyanDictionary(name);
}
