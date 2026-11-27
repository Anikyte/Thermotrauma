using System.Xml.Linq;
using Barotrauma;
using HarmonyLib;

namespace Thermotrauma.Fluids;

internal static class HullSim
{
    /// <summary>Hull state is simulated on the server and in singleplayer; clients only receive it.</summary>
    public static bool IsAuthority => GameMain.NetworkMember is not { IsClient: true };
}

[HarmonyPatch(typeof(Hull), nameof(Hull.Update))]
public static class HullUpdatePatch
{
    public static void Postfix(Hull __instance, float deltaTime)
    {
        if (!HullSim.IsAuthority) { return; }
        HullFluids fluids = HullFluids.Get(__instance);
        fluids.Reconcile();
        fluids.VentToSea(deltaTime);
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

/// <summary>Water moving between two hulls through a gap carries its composition with it.</summary>
[HarmonyPatch(typeof(Gap), "UpdateRoomToRoom")]
public static class GapWaterPatch
{
    public static void Prefix(Hull hull1, Hull hull2, out (float, float) __state)
    {
        __state = (hull1.WaterVolume, hull2.WaterVolume);
    }

    public static void Postfix(Hull hull1, Hull hull2, (float, float) __state)
    {
        if (!HullSim.IsAuthority) { return; }
        float delta1 = hull1.WaterVolume - __state.Item1;
        float delta2 = hull2.WaterVolume - __state.Item2;
        if (delta1 > 0.0f && delta2 < 0.0f) { Move(hull2, hull1, Math.Min(delta1, -delta2)); }
        else if (delta2 > 0.0f && delta1 < 0.0f) { Move(hull1, hull2, Math.Min(delta2, -delta1)); }
    }

    private static void Move(Hull from, Hull to, float units)
    {
        FluidMixture moved = HullFluids.Get(from).TakeLiquid(units * FluidNetwork.LitersPerHullUnit);
        HullFluids target = HullFluids.Get(to);
        target.AddToPool(target.Liquids, moved);
    }
}

/// <summary>
/// Replaces vanilla oxygen spreading with pressure-driven flow of the whole gas mixture.
/// Vanilla oxygen in both hulls is updated from the result.
/// </summary>
[HarmonyPatch(typeof(Gap), "UpdateOxygen")]
public static class GapGasPatch
{
    /// <summary>Fraction of the pressure difference evened out per second through a fully open gap.</summary>
    public const float GasFlowRate = 2.0f;

    public static bool Prefix(Gap __instance, Hull hull1, Hull hull2, float deltaTime)
    {
        if (!HullSim.IsAuthority) { return true; }
        if (hull1 == null || hull2 == null) { return false; }

        // As in vanilla: no gas exchange through a horizontal gap that's underwater.
        if (__instance.IsHorizontal &&
            Math.Max(hull1.WorldSurface + hull1.WaveY[^1], hull2.WorldSurface + hull2.WaveY[0]) > __instance.WorldRect.Y)
        {
            return false;
        }

        HullFluids a = HullFluids.Get(hull1), b = HullFluids.Get(hull2);
        a.ReconcileOxygen();
        b.ReconcileOxygen();
        double n1 = a.Gases.TotalMoles, n2 = b.Gases.TotalMoles;
        double total = n1 + n2;
        if (total <= 0.0) { return false; }

        // Moles in hull1 at equal pressure: n/V·T equal on both sides.
        double w1 = a.GasVolumeLiters / Math.Max(a.Temperature, 1.0f);
        double w2 = b.GasVolumeLiters / Math.Max(b.Temperature, 1.0f);
        double equilibrium1 = total * w1 / (w1 + w2);

        double rate = Math.Min(1.0, __instance.Open * GasFlowRate * deltaTime);
        double move = (n1 - equilibrium1) * rate;
        if (move > 0.0)
        {
            b.AddToPool(b.Gases, a.TakeGas(move / n1));
        }
        else if (move < 0.0)
        {
            a.AddToPool(a.Gases, b.TakeGas(-move / n2));
        }

        a.WriteOxygen();
        b.WriteOxygen();
        return false;
    }
}
