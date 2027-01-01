using System.Net.WebSockets;
using System.Text;
using Microsoft.Extensions.Logging;

namespace VNyan.Client.Internal;

/// <summary>One connection to VNyan's own WebSocket receiver, which only takes messages.</summary>
internal sealed partial class ReceiverConnection : IAsyncDisposable
{
    private static readonly TimeSpan _closeTimeout = TimeSpan.FromSeconds(2);

    private readonly ClientWebSocket _socket;
    private readonly TimeProvider _time;
    private readonly ILogger _logger;
    private readonly Task _receiving;

    private ReceiverConnection(ClientWebSocket socket, TimeProvider time, ILogger logger)
    {
        _socket = socket;
        _time = time;
        _logger = logger;
        _receiving = ReceiveAsync();
    }

    /// <summary>Gets a value indicating whether a message can still be sent.</summary>
    public bool IsOpen => _socket.State is WebSocketState.Open && !_receiving.IsCompleted;

    public static async Task<ReceiverConnection> OpenAsync(
        Uri endpoint,
        TimeProvider time,
        ILogger logger,
        CancellationToken ct
    )
    {
        ClientWebSocket socket = new();
        try
        {
            await socket.ConnectAsync(endpoint, ct).ConfigureAwait(false);
            return new(socket, time, logger);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public async Task SendAsync(string message, CancellationToken ct) =>
        await _socket
            .SendAsync(
                Encoding.UTF8.GetBytes(message).AsMemory(),
                WebSocketMessageType.Text,
                endOfMessage: true,
                ct
            )
            .ConfigureAwait(false);

    public async ValueTask DisposeAsync()
    {
        await CloseAsync().ConfigureAwait(false);

        // Ends the receiving, whether VNyan answers the close or not.
        _socket.Dispose();
        await _receiving.ConfigureAwait(false);
    }

    [LoggerMessage(
        EventId = 6,
        Level = LogLevel.Debug,
        Message = "The connection to VNyan's WebSocket receiver ended without a proper close."
    )]
    private static partial void LogLost(ILogger logger, Exception exception);

    // Pings are answered and a close is noticed only while something receives.
    private async Task ReceiveAsync()
    {
        byte[] ignored = new byte[256];
        try
        {
            ValueWebSocketReceiveResult part;
            do
            {
                part = await _socket
                    .ReceiveAsync(ignored.AsMemory(), CancellationToken.None)
                    .ConfigureAwait(false);
            } while (part.MessageType is not WebSocketMessageType.Close);

            await CloseAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
            when (ex is WebSocketException or ObjectDisposedException or OperationCanceledException)
        {
            LogLost(_logger, ex);
        }
    }

    private async Task CloseAsync()
    {
        if (_socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            using CancellationTokenSource timeout = new(_closeTimeout, _time);
            try
            {
                await _socket
                    .CloseOutputAsync(
                        WebSocketCloseStatus.NormalClosure,
                        statusDescription: null,
                        timeout.Token
                    )
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
            {
                LogLost(_logger, ex);
            }
        }
    }
}
