using Barotrauma;
using Barotrauma.Items.Components;
using HarmonyLib;

namespace Thermotrauma.Fluids;

[HarmonyPatch(typeof(Wire), nameof(Wire.TryConnect))]
public static class WireTryConnectPatch
{
    public static bool Prefix(Wire __instance, Connection newConnection, bool sendNetworkEvent, ref bool __result)
    {
        if (newConnection == null ||
            (PipeRules.CanConnect(__instance, newConnection) && PipeRules.HasValidDirection(__instance, newConnection)))
        {
            return true;
        }
#if CLIENT
        if (sendNetworkEvent) { PipeRules.NotifyRejected(__instance, newConnection); }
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
