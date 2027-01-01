using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using UnityEngine;
using WebSocketSharp.Server;

namespace VNyan.WebSocketApi;

/// <summary>The WebSocket server with its settings, which VNyan keeps in a file of its profile.</summary>
internal sealed class ApiServer(ApiHost host)
{
    private const string FileName = "WebSocketApi.cfg";

    private PluginSettings _settings = Load();
    private WebSocketServer? _server;

    /// <summary>Gets the port it listens on, or would.</summary>
    public int Port => _settings.Port;

    /// <summary>Gets the pairing token.</summary>
    public string Token => _settings.Token;

    /// <summary>Gets a value indicating whether applications on other computers can connect.</summary>
    public bool AllowsOtherComputers => _settings.AllowsOtherComputers;

    /// <summary>Gets what the user is told about it.</summary>
    public string State { get; private set; } = string.Empty;

    /// <summary>Starts it, and disconnects every application when it listened already.</summary>
    [SuppressMessage(
        "Design",
        "CA1031",
        Justification = "Whatever failed, the user is told that the plugin does not listen, and VNyan goes on."
    )]
    public void Start()
    {
        Stop();
        PairingGuard pairing = new(Token, static () =>
            TimeSpan.FromSeconds(Time.realtimeSinceStartupAsDouble)
        );
        string port = Port.ToString(CultureInfo.InvariantCulture);
        try
        {
            WebSocketServer server = new(_settings.Address, Port);
            server.AddWebSocketService<ApiConnection>("/", connection =>
                connection.Initialize(host, pairing)
            );
            server.Start();
            _server = server;
            string reach = AllowsOtherComputers ? "other computers too" : "this computer only";
            State = $"Listening on port {port}, {reach}";
            Debug.Log($"[WebSocketApi] Listening on ws://{_settings.Address}:{port}/");
        }
        catch (Exception ex)
        {
            State = $"Port {port} cannot be used";
            Debug.LogError($"[WebSocketApi] Could not listen on port {port}: {ex}");
        }
    }

    public void Stop()
    {
        _server?.Stop();
        _server = null;
    }

    /// <summary>Listens on another port.</summary>
    public void ChangePort(int port) => Change(_settings with { Port = port });

    /// <summary>Makes another pairing token, which disconnects every application.</summary>
    public void RenewToken() => Change(_settings with { Token = PluginSettings.NewToken() });

    /// <summary>Lets applications on other computers connect, or only those on this one.</summary>
    public void AllowOtherComputers(bool allows) =>
        Change(_settings with { AllowsOtherComputers = allows });

    private static PluginSettings Load()
    {
        // VNyan answers with null when there is no file. The token made then has to be the same at the next start.
        Dictionary<string, string>? saved =
            VNyanInterface.VNyanInterface.VNyanSettings.loadSettings(FileName);
        var settings = PluginSettings.Read(saved ?? [with(StringComparer.Ordinal)]);
        Save(settings);
        return settings;
    }

    private static void Save(PluginSettings settings) =>
        VNyanInterface.VNyanInterface.VNyanSettings.saveSettings(
            FileName,
            new(settings.Write(), StringComparer.Ordinal)
        );

    private void Change(PluginSettings settings)
    {
        _settings = settings;
        Save(settings);
        Start();
    }
}
