using System.Xml.Linq;
using Barotrauma;
using HarmonyLib;

namespace Thermotrauma.Fluids;

[HarmonyPatch(typeof(Hull), nameof(Hull.Update))]
public static class HullUpdatePatch
{
    public static void Postfix(Hull __instance, float deltaTime)
    {
        if (!HullSim.IsAuthority) { return; }
        HullFluids fluids = HullFluids.Get(__instance);
        fluids.Reconcile();
        fluids.VentToSea(deltaTime);
        fluids.UpdatePhases(deltaTime, writeBack: true);
#if SERVER
        fluids.UpdateNetworking(deltaTime);
#endif
    }
}

[HarmonyPatch(typeof(Hull), nameof(Hull.Save))]
public static class HullSavePatch
{
    public static void Postfix(Hull __instance, XElement __result)
    {
        if (__result != null && HullFluids.TryGet(__instance, out HullFluids fluids)) { fluids.Save(__result); }
    }
}

[HarmonyPatch(typeof(Hull), nameof(Hull.Load))]
public static class HullLoadPatch
{
    public static void Postfix(ContentXElement element, Hull __result)
    {
        if (__result != null) { HullFluids.Load(__result, element.Element); }
    }
}
