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

/// <summary>
/// Hull fluids only carry over between rounds of a campaign. A sub saved in the editor, or loaded for any other
/// round, starts with the default atmosphere, so changing the defaults reaches every sub.
/// </summary>
internal static class HullPersistence
{
    public static bool Enabled => GameMain.GameSession?.Campaign != null;
}

[HarmonyPatch(typeof(Hull), nameof(Hull.Save))]
public static class HullSavePatch
{
    public static void Postfix(Hull __instance, XElement __result)
    {
        if (__result == null || !HullPersistence.Enabled) { return; }
        if (HullFluids.TryGet(__instance, out HullFluids fluids)) { fluids.Save(__result); }
    }
}

[HarmonyPatch(typeof(Hull), nameof(Hull.Load))]
public static class HullLoadPatch
{
    public static void Postfix(ContentXElement element, Hull __result)
    {
        if (__result != null && HullPersistence.Enabled) { HullFluids.Load(__result, element.Element); }
    }
}
