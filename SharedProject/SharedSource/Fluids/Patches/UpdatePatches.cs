using Barotrauma;
using HarmonyLib;

namespace Thermotrauma.Fluids;

/// <summary>Steps the pipe networks once per frame, after every entity has updated.</summary>
[HarmonyPatch(typeof(MapEntity), nameof(MapEntity.UpdateAll))]
public static class FluidNetworkUpdatePatch
{
    public static void Postfix(float deltaTime)
    {
        if (!HullSim.IsAuthority) { return; }
        FluidNetwork.Update(deltaTime);
        OxygenLedger.Update(deltaTime);
#if SERVER
        FluidInspector.UpdateNetworking(deltaTime);
#endif
    }
}

/// <summary>Steps heat transfer between hulls once per frame, after every entity has updated.</summary>
[HarmonyPatch(typeof(MapEntity), nameof(MapEntity.UpdateAll))]
public static class HeatTransferUpdatePatch
{
    public static void Postfix(float deltaTime)
    {
        if (!HullSim.IsAuthority) { return; }
        HeatTransfer.Update(deltaTime);
    }
}
