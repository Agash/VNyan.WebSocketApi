using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using UnityEngine;

namespace VNyan.WebSocketApi;

/// <summary>
/// The plugin while VNyan runs. Unity updates it once a frame on the main thread, the only one on which VNyan and Unity
/// may be used, so everything the connections and VNyan's callbacks bring is done there.
/// </summary>
[SuppressMessage("Performance", "CA1812", Justification = "Unity makes it, with AddComponent.")]
internal sealed class ApiHost : MonoBehaviour
{
    private readonly ConcurrentQueue<Action> _toDo = new();
    private readonly List<ApiConnection> _connections = [];
    private ApiServer? _server;
    private AvatarMonitor? _avatar;

    /// <summary>Gets the layer with the bones the applications hold.</summary>
    public PoseLayer Pose { get; } = new();

    /// <summary>Gets the blend shapes of the meshes the applications hold.</summary>
    public MeshShapes Meshes { get; private set; } = null!;

    /// <summary>Gets VNyan's version.</summary>
    public string AppVersion { get; private set; } = string.Empty;

    /// <summary>Gets the version of Unity that VNyan runs on.</summary>
    public string UnityVersion { get; private set; } = string.Empty;

    /// <summary>Has something done on the main thread, in the order it is given. Any thread may call it.</summary>
    public void Post(Action action) => _toDo.Enqueue(action);

    /// <summary>Whether an application is to be sent an event.</summary>
    public bool IsWanted(string name) => _connections.Exists(c => c.Wants(name));

    /// <summary>Sends an event to every application that subscribed to it.</summary>
    public void Publish(RpcNotification notification)
    {
        foreach (ApiConnection connection in _connections)
        {
            if (connection.Wants(notification.Name))
            {
                connection.Post(notification.Frame);
            }
        }
    }

    public void Add(ApiConnection connection) => _connections.Add(connection);

    public void Remove(ApiConnection connection)
    {
        _ = _connections.Remove(connection);
        Pose.Held.Release(connection);
        Meshes.ReleaseAll(connection);
    }

    [SuppressMessage(
        "Design",
        "CA1031",
        Justification = "VNyan can throw anything, and the rest of the frame's work still has to be done."
    )]
    private static void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[WebSocketApi] {ex}");
        }
    }

    [SuppressMessage("Roslynator", "RCS1213", Justification = "Unity calls it.")]
    [SuppressMessage("Style", "IDE0051", Justification = "Unity calls it.")]
    private void Start()
    {
        AppVersion = Application.version;
        UnityVersion = Application.unityVersion;
        Meshes = gameObject.AddComponent<MeshShapes>();
        _server = new ApiServer(this);
        _avatar = new AvatarMonitor(this);
        VNyanCallbacks.Register(this);
        SettingsWindow window = new(_server);
        window.Register();
        _server.Start();
        window.ShowState();
    }

    [SuppressMessage("Roslynator", "RCS1213", Justification = "Unity calls it.")]
    [SuppressMessage("Style", "IDE0051", Justification = "Unity calls it.")]
    private void Update()
    {
        // What is added meanwhile waits for the next frame, so that a busy application cannot hold VNyan up.
        for (
            int waiting = _toDo.Count;
            waiting > 0 && _toDo.TryDequeue(out Action action);
            waiting--
        )
        {
            Run(action);
        }

        if (_avatar is not null)
        {
            Run(_avatar.Update);
        }

        foreach (ApiConnection connection in _connections)
        {
            Run(connection.Watches.Compare);
        }
    }

    [SuppressMessage("Roslynator", "RCS1213", Justification = "Unity calls it.")]
    [SuppressMessage("Style", "IDE0051", Justification = "Unity calls it.")]
    private void OnDestroy() => _server?.Stop();
}
