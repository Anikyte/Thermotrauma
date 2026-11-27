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

/// <summary>
/// Pumps with fluid ports move hull liquid through pipes. Draining pushes the hull's liquid mix out of fluid_out
/// and stalls by whatever the network rejects. Filling requests from fluid_in, or takes from the sea if fluid_in
/// has no pipe. Pumps without fluid ports behave as in vanilla.
/// </summary>
[HarmonyPatch(typeof(Pump), nameof(Pump.Update))]
public static class PumpUpdatePatch
{
    public const string InPort = "fluid_in";
    public const string OutPort = "fluid_out";

    public static void Prefix(Pump __instance, out float __state)
    {
        __state = __instance.Item.CurrentHull?.WaterVolume ?? float.NaN;
    }

    public static void Postfix(Pump __instance, float __state)
    {
        // Clients predict vanilla flow; the server's hull and container state corrects them.
        if (GameMain.NetworkMember is { IsClient: true }) { return; }

        Item item = __instance.Item;
        Hull? hull = item.CurrentHull;
        if (hull == null || float.IsNaN(__state)) { return; }

        float delta = hull.WaterVolume - __state;
        if (delta == 0.0f) { return; }
        double liters = Math.Abs(delta) * FluidNetwork.LitersPerHullUnit;
        HullFluids fluids = HullFluids.Get(hull);

        if (delta < 0.0f)
        {
            Connection? outPort = FluidNetwork.FindPort(item, OutPort);
            if (outPort == null) { return; }
            FluidMixture offer = fluids.TakeLiquid(liters);
            double accepted = FluidNetwork.Push(outPort, offer);
            fluids.AddToPool(fluids.Liquids, offer);
            hull.WaterVolume += (float)((liters - accepted) / FluidNetwork.LitersPerHullUnit);
        }
        else
        {
            Connection? inPort = FluidNetwork.FindPort(item, InPort);
            if (!FluidNetwork.IsConnected(inPort)) { return; }
            FluidMixture received = FluidNetwork.Request(inPort!, liters);
            double got = received.TotalLiquidVolume;
            fluids.AddToPool(fluids.Liquids, received);
            hull.WaterVolume -= (float)((liters - got) / FluidNetwork.LitersPerHullUnit);
        }
    }
}
