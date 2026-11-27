using Barotrauma;
using Barotrauma.Items.Components;
using HarmonyLib;
#if CLIENT
using Microsoft.Xna.Framework;
#endif

namespace Thermotrauma.Fluids;

/// <summary>Keeps pipes on fluid ports and wires off them.</summary>
public static class PipeRules
{
    public static bool CanConnect(Wire wire, Connection connection)
        => FluidNetwork.IsPipe(wire) == FluidNetwork.IsFluidPort(connection);

#if CLIENT
    public static void NotifyRejected(Wire wire)
    {
        GUI.AddMessage(FluidNetwork.IsPipe(wire)
            ? "Pipes can only connect to fluid ports."
            : "Wires can't connect to fluid ports.", Color.Orange);
    }
#endif
}

[HarmonyPatch(typeof(Wire), nameof(Wire.TryConnect))]
public static class WireTryConnectPatch
{
    public static bool Prefix(Wire __instance, Connection newConnection, bool sendNetworkEvent, ref bool __result)
    {
        if (newConnection == null || PipeRules.CanConnect(__instance, newConnection)) { return true; }
#if CLIENT
        if (sendNetworkEvent) { PipeRules.NotifyRejected(__instance); }
#endif
        __result = false;
        return false;
    }
}

[HarmonyPatch(typeof(Connection), nameof(Connection.TryAddLink))]
public static class ConnectionTryAddLinkPatch
{
    public static bool Prefix(Connection __instance, Wire wire, ref bool __result)
    {
        if (wire == null || PipeRules.CanConnect(wire, __instance)) { return true; }
        __result = false;
        return false;
    }
}
