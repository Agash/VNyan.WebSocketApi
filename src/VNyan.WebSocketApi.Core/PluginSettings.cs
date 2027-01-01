using System.Globalization;
using System.Net;
using System.Security.Cryptography;

namespace VNyan.WebSocketApi;

/// <summary>What the plugin remembers.</summary>
/// <param name="Port">The port it listens on.</param>
/// <param name="Token">The token an application needs to pair.</param>
/// <param name="AllowsOtherComputers">Whether applications on other computers can connect.</param>
public sealed record PluginSettings(int Port, string Token, bool AllowsOtherComputers)
{
    private const int DefaultPort = 19072;

    /// <summary>Gets where it listens: on this computer only, unless other computers are allowed.</summary>
    public IPAddress Address => AllowsOtherComputers ? IPAddress.Any : IPAddress.Loopback;

    /// <summary>Whether a program without special rights can listen on a port.</summary>
    /// <param name="port">The port.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsPort(int port) => port is >= 1024 and <= 65535;

    /// <summary>Makes a pairing token.</summary>
    /// <returns>A token nobody can guess.</returns>
    public static string NewToken()
    {
        byte[] random = new byte[32];
        RandomNumberGenerator.Fill(random);
        return BitConverter.ToString(random).Replace("-", string.Empty, StringComparison.Ordinal);
    }

    /// <summary>Reads saved settings. What is missing or unusable gets its default, and the token is made.</summary>
    /// <param name="saved">The settings as VNyan keeps them.</param>
    /// <returns>The settings.</returns>
    public static PluginSettings Read(IReadOnlyDictionary<string, string> saved) =>
        new(
            int.TryParse(
                saved.GetValueOrDefault(nameof(Port)),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int port
            ) && IsPort(port)
                ? port
                : DefaultPort,
            saved.GetValueOrDefault(nameof(Token)) is { Length: > 0 } token ? token : NewToken(),
            bool.TryParse(saved.GetValueOrDefault(nameof(AllowsOtherComputers)), out bool allows)
                && allows
        );

    /// <summary>Writes them the way VNyan keeps settings.</summary>
    /// <returns>The settings as texts.</returns>
    public IReadOnlyDictionary<string, string> Write() =>
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [nameof(Port)] = Port.ToString(CultureInfo.InvariantCulture),
            [nameof(Token)] = Token,
            [nameof(AllowsOtherComputers)] = AllowsOtherComputers.ToString(),
        };
}
