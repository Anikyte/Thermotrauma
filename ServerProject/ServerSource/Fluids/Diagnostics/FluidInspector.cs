using Barotrauma;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

/// <summary>Sends each client the port readings of the item it's inspecting, since only the server records them.</summary>
public static class FluidInspector
{
    private const float SyncInterval = 0.25f;

    private static readonly Dictionary<Client, ushort> watching = new();
    private static float syncTimer;

    public static void OnWatch(FluidWatchMessage message, Client client)
    {
        if (message.ItemId == Entity.NullEntityID) { watching.Remove(client); }
        else { watching[client] = message.ItemId; }
    }

    public static void UpdateNetworking(float deltaTime)
    {
        syncTimer -= deltaTime;
        if (syncTimer > 0.0f || watching.Count == 0) { return; }
        syncTimer = SyncInterval;
        foreach (var (client, itemId) in watching.ToList())
        {
            if (GameMain.Server?.ConnectedClients.Contains(client) != true)
            {
                watching.Remove(client);
                continue;
            }
            if (Entity.FindEntityByID(itemId) is not Item item) { continue; }
            Plugin.GameNetwork.SendToClient(client, ThermoNetHeader.FluidPorts, new FluidPortsMessage(itemId, PortReadings.Collect(item)));
        }
    }
}
