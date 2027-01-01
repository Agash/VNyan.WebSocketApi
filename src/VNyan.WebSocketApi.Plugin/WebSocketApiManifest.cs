using UnityEngine;
using VNyanInterface;

namespace VNyan.WebSocketApi;

/// <summary>What VNyan finds in the DLL and starts once, when it starts itself.</summary>
public sealed class WebSocketApiManifest : IVNyanPluginManifest
{
    /// <inheritdoc/>
    public string PluginName => "WebSocketApi";

    /// <inheritdoc/>
    public string Version => PluginVersion;

    /// <inheritdoc/>
    public string Title => "WebSocket API";

    /// <inheritdoc/>
    public string Author => "Agash";

    /// <inheritdoc/>
    public string Website => "https://github.com/Agash/VNyan.WebSocketApi";

    /// <summary>Gets the version of the plugin, which is the one in the DLL's file properties.</summary>
    internal static string PluginVersion { get; } =
        typeof(WebSocketApiManifest).Assembly.GetName().Version.ToString(3);

    /// <inheritdoc/>
    public void InitializePlugin()
    {
        GameObject holder = new("WebSocket API");
        UnityEngine.Object.DontDestroyOnLoad(holder);
        _ = holder.AddComponent<ApiHost>();
    }

    /// <summary>The triggers the plugin always listens to, which VNyan offers in its nodes: none of its own.</summary>
    /// <returns>None.</returns>
    public List<string> GetListeningTriggers() => [];

    /// <summary>The triggers the plugin calls, which VNyan offers in its nodes: none, the applications decide.</summary>
    /// <returns>None.</returns>
    public List<string> GetCallingTriggers() => [];
}
