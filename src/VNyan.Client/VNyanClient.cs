using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using VNyan.Client.Internal;

namespace VNyan.Client;

/// <summary>
/// Reads and controls VNyan through the WebSocket API plugin. The client can be used from several threads at once. Every
/// call throws a <see cref="VNyanException"/> when VNyan refuses it, does not answer in time, or is not connected.
/// </summary>
/// <param name="options">Where the plugin listens, the token to pair with, and how long to wait.</param>
/// <param name="logger">The logger.</param>
public sealed partial class VNyanClient(
    VNyanClientOptions? options = null,
    ILogger<VNyanClient>? logger = null
) : IAsyncDisposable
{
    private readonly VNyanClientOptions _options = options ?? new();
    private readonly ILogger _logger = logger ?? NullLogger<VNyanClient>.Instance;

    [SuppressMessage(
        "Usage",
        "CA2213",
        Justification = "Holds nothing to free while its wait handle is unused, and a caller may still release it."
    )]
    private readonly SemaphoreSlim _changing = new(1, 1);
    private VNyanConnection? _connection;
    private bool _isDisposed;

    /// <summary>Occurs when the plugin sends an event none of the others is for.</summary>
    public event EventHandler<UnknownEventReceivedEventArgs>? UnknownEventReceived;

    /// <summary>Occurs when a connection has ended, whichever side ended it.</summary>
    public event EventHandler? Disconnected;

    /// <summary>Gets a value indicating whether VNyan is connected and paired.</summary>
    public bool IsConnected => _connection is { Completion.IsCompleted: false };

    /// <summary>
    /// Gets the versions of VNyan and its plugin, or null before the first pairing. They are known even when
    /// <see cref="ConnectAsync"/> fails because the plugin speaks another version of the protocol.
    /// </summary>
    public ApiInfo? Server { get; private set; }

    /// <summary>Connects to the plugin, pairs, and subscribes to the events. Does nothing when connected already.</summary>
    /// <param name="ct">Cancels the connecting.</param>
    /// <returns>A task that ends when VNyan is connected.</returns>
    /// <exception cref="VNyanException">
    /// VNyan or its plugin is not running, the token is wrong (<see cref="VNyanErrorCode.Unauthorized"/>), or the plugin
    /// is of a version this client does not speak with.
    /// </exception>
    [SuppressMessage(
        "Reliability",
        "CA2000",
        Justification = "The connection is disposed when pairing fails, and belongs to the client from then on."
    )]
    public async Task ConnectAsync(CancellationToken ct = default)
    {
        await _changing.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            if (IsConnected)
            {
                return;
            }

            await CloseAsync().ConfigureAwait(false);
            VNyanConnection connection = await VNyanConnection
                .OpenAsync(_options, _logger, OnEvent, ct)
                .ConfigureAwait(false);
            try
            {
                await PairAsync(connection, ct).ConfigureAwait(false);
            }
            catch
            {
                await connection.DisposeAsync().ConfigureAwait(false);
                throw;
            }

            _connection = connection;
            LogConnected(_logger, Server?.AppVersion, _options.Endpoint, Server?.PluginVersion);
            _ = ReportEndAsync(connection);
        }
        finally
        {
            _ = _changing.Release();
        }
    }

    /// <summary>Closes the connection. <see cref="ConnectAsync"/> opens a new one.</summary>
    /// <param name="ct">Cancels the wait for a connecting that is under way.</param>
    /// <returns>A task that ends when the connection is closed.</returns>
    public async Task DisconnectAsync(CancellationToken ct = default)
    {
        await _changing.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await CloseAsync().ConfigureAwait(false);
        }
        finally
        {
            _ = _changing.Release();
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await _changing.WaitAsync().ConfigureAwait(false);
        try
        {
            _isDisposed = true;
            await CloseAsync().ConfigureAwait(false);
        }
        finally
        {
            _ = _changing.Release();
        }
    }

    /// <summary>Calls a method this client has no method for, such as one of a newer plugin.</summary>
    /// <param name="method">The method's name.</param>
    /// <param name="parameters">Its named parameters.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The result as the plugin sent it.</returns>
    /// <exception cref="VNyanException">VNyan refused it, did not answer in time, or is not connected.</exception>
    public Task<JsonElement> CallAsync(
        string method,
        JsonObject? parameters = null,
        CancellationToken ct = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        return CallAsync(method, parameters ?? [], Wire.ReadJson, ct);
    }

    internal Task<T> CallAsync<T>(
        string method,
        JsonObject parameters,
        Func<JsonElement, T> read,
        CancellationToken ct
    )
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return _connection is { Completion.IsCompleted: false } connection
            ? connection.CallAsync(method, parameters, read, ct)
            : throw new VNyanException("VNyan is not connected.") { Method = method };
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Connected to VNyan {VNyanVersion} at {Endpoint}, plugin {PluginVersion}."
    )]
    private static partial void LogConnected(
        ILogger logger,
        string? vnyanVersion,
        Uri endpoint,
        string? pluginVersion
    );

    [LoggerMessage(
        EventId = 5,
        Level = LogLevel.Error,
        Message = "The event {EventName} could not be read, or its handler failed."
    )]
    private static partial void LogEventFailed(
        ILogger logger,
        string eventName,
        Exception exception
    );

    private async Task PairAsync(VNyanConnection connection, CancellationToken ct)
    {
        ApiInfo server = await connection
            .CallAsync("auth.pair", new() { ["token"] = _options.Token }, ApiInfo.Read, ct)
            .ConfigureAwait(false);
        Server = server;
        if (server.ProtocolVersion != ProtocolVersion)
        {
            string spoken = server.ProtocolVersion.ToString(CultureInfo.InvariantCulture);
            string known = ProtocolVersion.ToString(CultureInfo.InvariantCulture);
            string older =
                server.ProtocolVersion > ProtocolVersion ? "application" : "plugin in VNyan";
            throw new VNyanException(
                $"VNyan's WebSocket API plugin speaks version {spoken} of the protocol and this client version {known}. Update the {older}."
            );
        }

        _ = await connection
            .CallAsync(
                "events.subscribe",
                new()
                {
                    ["events"] = Wire.WriteList(
                        _options.Events ?? VNyanEventNames.All,
                        Wire.WriteText
                    ),
                },
                Wire.ReadJson,
                ct
            )
            .ConfigureAwait(false);
    }

    private async Task CloseAsync()
    {
        if (_connection is { } connection)
        {
            _connection = null;
            await connection.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task ReportEndAsync(VNyanConnection connection)
    {
        await connection.Completion.ConfigureAwait(false);
        Guard(nameof(Disconnected), () => Disconnected?.Invoke(this, EventArgs.Empty));
    }

    private void OnEvent(string name, JsonElement data) => Guard(name, () =>
        {
            if (!Raise(name, data))
            {
                UnknownEventReceived?.Invoke(this, new(name, data));
            }
        });

    [SuppressMessage(
        "Design",
        "CA1031",
        Justification = "The application's handlers can throw anything, which must not end the connection."
    )]
    private void Guard(string eventName, Action raise)
    {
        try
        {
            raise();
        }
        catch (Exception ex)
        {
            LogEventFailed(_logger, eventName, ex);
        }
    }
}
