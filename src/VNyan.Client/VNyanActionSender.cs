using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using VNyan.Client.Internal;

namespace VNyan.Client;

/// <summary>
/// Sends actions to VNyan's Rest API, which needs no plugin: the API Message nodes of the user's graphs with the action's
/// name run, and get the payload as a dictionary. VNyan listens as soon as it runs.
/// </summary>
/// <param name="http">Sends the requests. It belongs to the caller.</param>
/// <param name="endpoint">
/// The address, <see cref="DefaultEndpoint"/> when null. The port is in VNyan under Settings, Misc, REST API Port.
/// </param>
public sealed class VNyanActionSender(HttpClient http, Uri? endpoint = null)
{
    private readonly Uri _endpoint = endpoint ?? DefaultEndpoint;

    /// <summary>Gets the address VNyan listens on unless the user changes it.</summary>
    public static Uri DefaultEndpoint { get; } = new("http://localhost:8069/");

    /// <summary>Sends an action.</summary>
    /// <param name="action">The name the API Message node has.</param>
    /// <param name="payload">What goes with it, which the node puts into a dictionary.</param>
    /// <param name="ct">Cancels the sending.</param>
    /// <returns>
    /// The status VNyan answered with. VNyan's documentation does not say what it answers, and no answer tells whether a
    /// node was there for the action.
    /// </returns>
    /// <exception cref="VNyanException">VNyan could not be reached or did not answer in time.</exception>
    public async Task<HttpStatusCode> SendAsync(
        string action,
        IReadOnlyDictionary<string, string>? payload = null,
        CancellationToken ct = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        JsonObject message = new()
        {
            ["action"] = action,
            ["payload"] = payload is null ? new JsonObject() : Wire.WriteTexts(payload),
        };
        using StringContent content = new(
            message.ToJsonString(),
            Encoding.UTF8,
            "application/json"
        );
        try
        {
            using HttpResponseMessage answer = await http.PostAsync(_endpoint, content, ct)
                .ConfigureAwait(false);
            return answer.StatusCode;
        }
        catch (Exception ex)
            when (ex is HttpRequestException
                || (ex is OperationCanceledException && !ct.IsCancellationRequested)
            )
        {
            throw new VNyanException(
                $"Could not send '{action}' to VNyan's Rest API at {_endpoint.AbsoluteUri}. Is VNyan running?",
                ex
            );
        }
    }
}
