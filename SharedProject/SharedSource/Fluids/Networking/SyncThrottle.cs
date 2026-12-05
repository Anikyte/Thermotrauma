using Barotrauma.Items.Components;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

/// <summary>
/// Batches an item component's updates to clients. Fluid state can change every frame, so a component marks itself
/// dirty when something it sends has changed, and is synced at most once per interval.
/// </summary>
public sealed class SyncThrottle
{
    public const float DefaultInterval = 0.25f;

    private readonly float interval;
    private float timer;
    private bool dirty;

    public SyncThrottle(float interval = DefaultInterval)
    {
        this.interval = interval;
    }

    /// <summary>Something sent to clients has changed; sync at the next chance.</summary>
    public void MarkDirty() => dirty = true;

    /// <summary>
    /// Counts down the interval. True when it has passed and something changed: the component was marked dirty, or
    /// <paramref name="changed"/> is set. Clears the dirty flag when it returns true.
    /// </summary>
    public bool Tick(float deltaTime, bool changed = false)
    {
        timer -= deltaTime;
        if (timer > 0.0f || !(dirty || changed)) { return false; }
        timer = interval;
        dirty = false;
        return true;
    }

    /// <summary>On the server, sends <paramref name="component"/>'s state to clients when <see cref="Tick"/> says it's due. Does nothing elsewhere.</summary>
    public void Update<T>(T component, float deltaTime, bool changed = false) where T : ItemComponent, IServerSerializable
    {
#if SERVER
        if (Tick(deltaTime, changed)) { component.Item.CreateServerEvent(component); }
#endif
    }
}
