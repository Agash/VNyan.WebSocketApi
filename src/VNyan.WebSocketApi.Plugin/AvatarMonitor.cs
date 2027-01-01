using UnityEngine;
using VNyan.WebSocketApi.Api;

namespace VNyan.WebSocketApi;

/// <summary>
/// Notices another avatar, which VNyan has no callback for. It looks a few times a second, and only while an application
/// wants to know.
/// </summary>
internal sealed class AvatarMonitor(ApiHost host)
{
    private const float Interval = 0.1f;

    private float _next;
    private bool _isKnown;
    private GameObject? _avatar;

    public void Update()
    {
        if (!host.IsWanted(VNyanEvents.AvatarChangedName))
        {
            _isKnown = false;
            _avatar = null;
            return;
        }

        if (Time.unscaledTime < _next)
        {
            return;
        }

        _next = Time.unscaledTime + Interval;
        GameObject? now = AvatarApi.Current();
        bool hasChanged = _isKnown && !ReferenceEquals(now, _avatar);
        _avatar = now;
        _isKnown = true;
        if (hasChanged)
        {
            host.Publish(VNyanEvents.AvatarChanged(now?.name));
        }
    }
}
