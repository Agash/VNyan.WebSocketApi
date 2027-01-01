using System.Diagnostics.CodeAnalysis;
using System.Net.WebSockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using VNyan.Client.Internal;

namespace VNyan.Client;

/// <summary>
/// Sends messages to VNyan's WebSocket receiver, which needs no plugin: the WebSocket Command nodes of the user's graphs
/// run. The user starts the receiver in VNyan under Settings, Misc, WebSockets.
/// </summary>
/// <remarks>
/// It connects with the first message, and again with the next one after the connection was lost. VNyan sends nothing back.
/// </remarks>
/// <param name="endpoint">The address, <see cref="DefaultEndpoint"/> when null. The port is in VNyan beside the receiver.</param>
/// <param name="timeProvider">The clock the wait for closing runs on, the system's when null.</param>
/// <param name="logger">The logger.</param>
public sealed class VNyanMessageSender(
    Uri? endpoint = null,
    TimeProvider? timeProvider = null,
    ILogger<VNyanMessageSender>? logger = null
) : IAsyncDisposable
{
    private readonly Uri _endpoint = endpoint ?? DefaultEndpoint;
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;
    private readonly ILogger _logger = logger ?? NullLogger<VNyanMessageSender>.Instance;

    [SuppressMessage(
        "Usage",
        "CA2213",
        Justification = "Holds nothing to free while its wait handle is unused, and a caller may still release it."
    )]
    private readonly SemaphoreSlim _sending = new(1, 1);
    private ReceiverConnection? _connection;
    private bool _isDisposed;

    /// <summary>Gets the address VNyan listens on unless the user changes it.</summary>
    public static Uri DefaultEndpoint { get; } = new("ws://localhost:8000/vnyan");

    /// <summary>Sends a text.</summary>
    /// <param name="message">
    /// The text. It starts with the Command Text of the WebSocket Command node to run; a node without one runs for every
    /// text.
    /// </param>
    /// <param name="ct">Cancels the sending.</param>
    /// <returns>A task that ends when the text is sent.</returns>
    /// <exception cref="VNyanException">VNyan could not be reached.</exception>
    public async Task SendAsync(string message, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        await _sending.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            if (_connection is not { IsOpen: true })
            {
                await CloseAsync().ConfigureAwait(false);
                _connection = await ReceiverConnection
                    .OpenAsync(_endpoint, _time, _logger, ct)
                    .ConfigureAwait(false);
            }

            await _connection.SendAsync(message, ct).ConfigureAwait(false);
        }
        catch (WebSocketException ex)
        {
            throw new VNyanException(
                $"Could not send to VNyan at {_endpoint.AbsoluteUri}. Is it running, with the receiver started under Settings, Misc, WebSockets?",
                ex
            );
        }
        finally
        {
            _ = _sending.Release();
        }
    }

    /// <summary>Sends texts by key. Only a WebSocket Command node without a Command Text takes them, as a dictionary.</summary>
    /// <param name="values">The texts by key.</param>
    /// <param name="ct">Cancels the sending.</param>
    /// <returns>A task that ends when the texts are sent.</returns>
    /// <exception cref="VNyanException">VNyan could not be reached.</exception>
    public Task SendAsync(
        IReadOnlyDictionary<string, string> values,
        CancellationToken ct = default
    )
    {
        ArgumentNullException.ThrowIfNull(values);
        return SendAsync(Wire.WriteTexts(values).ToJsonString(), ct);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await _sending.WaitAsync().ConfigureAwait(false);
        try
        {
            _isDisposed = true;
            await CloseAsync().ConfigureAwait(false);
        }
        finally
        {
            _ = _sending.Release();
        }
    }

    private async Task CloseAsync()
    {
        if (_connection is { } connection)
        {
            _connection = null;
            await connection.DisposeAsync().ConfigureAwait(false);
        }
    }
}
