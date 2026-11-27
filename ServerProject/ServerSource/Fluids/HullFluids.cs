using Barotrauma;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public sealed partial class HullFluids
{
    private const float SyncInterval = 1.0f;
    private bool dirty = true;
    private float syncTimer;

    partial void MarkDirty() => dirty = true;

    /// <summary>Sends the state to clients at most once per <see cref="SyncInterval"/>, when it has changed.</summary>
    public void UpdateNetworking(float deltaTime)
    {
        syncTimer -= deltaTime;
        if (!dirty || syncTimer > 0.0f) { return; }
        syncTimer = SyncInterval;
        dirty = false;
        Plugin.GameNetwork.Broadcast(ThermoNetHeader.HullFluids, ToMessage());
    }

    /// <summary>Gives a client joining mid-round the full state of every hull.</summary>
    public static void SendAllTo(Client client)
    {
        foreach (Hull hull in Hull.HullList)
        {
            Plugin.GameNetwork.SendToClient(client, ThermoNetHeader.HullFluids, Get(hull).ToMessage());
        }
    }
}
