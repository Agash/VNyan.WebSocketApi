using System.Drawing;
using VNyanInterface;

namespace VNyan.WebSocketApi.Api;

/// <inheritdoc/>
internal sealed class AudioLinkApi : IAudioLinkApi
{
    private static IAudioLinkInterface AudioLink => VNyanInterface.VNyanInterface.AudioLink;

    public Color[] ThemeColors() => AudioLink.getCustomThemeColors() ?? [];

    public void SetThemeColors(Color[] colors)
    {
        if (colors is not [Color first, Color second, Color third, Color fourth])
        {
            throw RpcException.InvalidParameters("'colors' is a list of four colors.");
        }

        AudioLink.setCustomThemeColors(first, second, third, fourth);
    }
}
