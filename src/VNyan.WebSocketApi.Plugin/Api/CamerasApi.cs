using System.Numerics;
using VNyanInterface;

namespace VNyan.WebSocketApi.Api;

/// <inheritdoc/>
internal sealed class CamerasApi : ICamerasApi
{
    private static IRenderInterface Render => VNyanInterface.VNyanInterface.VNyanRender;

    public SpoutCamera[] List() =>
        [
            .. All()
                .Select(static c => new SpoutCamera(
                    c.getSourceName() ?? string.Empty,
                    VNyanValues.FromVNyan(c.getPosition()),
                    VNyanValues.FromVNyan(c.getRotation())
                )),
        ];

    public void Create(
        string sourceName,
        int width,
        int height,
        Vector3 position,
        Quaternion rotation,
        float focalLength,
        bool? linkToMain,
        bool? avatar,
        bool? world,
        bool? customObjects,
        bool? skybox
    )
    {
        if (width <= 0 || height <= 0 || focalLength <= 0)
        {
            throw RpcException.InvalidParameters(
                "'width', 'height' and 'focalLength' are greater than 0."
            );
        }

        if (sourceName.Length == 0 || Named(sourceName) is not null)
        {
            throw RpcException.InvalidParameters(
                $"A camera needs a name of its own, and '{sourceName}' is none."
            );
        }

        _ = Render.createSpout2Camera(
            width,
            height,
            sourceName,
            linkToMain ?? false,
            VNyanValues.ToVNyan(position),
            VNyanValues.ToVNyan(rotation),
            focalLength,
            avatar ?? true,
            world ?? true,
            customObjects ?? true,
            skybox ?? true
        );
    }

    public void Move(string sourceName, Vector3? position, Quaternion? rotation)
    {
        ISpout2Camera camera = Find(sourceName);
        if (position is { } place)
        {
            camera.setPosition(VNyanValues.ToVNyan(place));
        }

        if (rotation is { } direction)
        {
            camera.setRotation(VNyanValues.ToVNyan(direction));
        }
    }

    public void Remove(string sourceName) => Render.removeSpout2Camera(Find(sourceName));

    private static ISpout2Camera[] All() => Render.getSpout2Cameras() ?? [];

    private static ISpout2Camera? Named(string sourceName) =>
        Array.Find(All(), c => c.getSourceName() == sourceName);

    private static ISpout2Camera Find(string sourceName) =>
        Named(sourceName)
        ?? throw RpcException.NotFound($"There is no Spout2 camera '{sourceName}'.");
}
