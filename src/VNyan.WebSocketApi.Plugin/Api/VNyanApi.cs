namespace VNyan.WebSocketApi.Api;

/// <summary>What VNyan does for one connection. Everything runs on VNyan's main thread.</summary>
internal sealed class VNyanApi(ApiHost host, ApiConnection connection) : IVNyanApi
{
    public IParametersApi Parameters { get; } = new ParametersApi(connection);

    public IDictionariesApi Dictionaries { get; } = new DictionariesApi();

    public ITriggersApi Triggers { get; } = new TriggersApi();

    public IBlendShapesApi BlendShapes { get; } = new BlendShapesApi(host.Meshes, connection);

    public IAvatarApi Avatar { get; } = new AvatarApi();

    public IPoseApi Pose { get; } = new PoseApi(host.Pose, connection);

    public ICamerasApi Cameras { get; } = new CamerasApi();

    public INetApi Net { get; } = new NetApi();

    public IAudioLinkApi AudioLink { get; } = new AudioLinkApi();
}
