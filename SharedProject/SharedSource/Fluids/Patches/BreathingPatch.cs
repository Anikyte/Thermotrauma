using Barotrauma;
using HarmonyLib;

namespace Thermotrauma.Fluids;

/// <summary>
/// Characters breathe a fifth as much oxygen as in vanilla. At the room scale in FluidNetwork.LitersPerHullUnit, about 160 times a
/// real person's use, so a sealed room still goes bad within minutes.
/// Vanilla's rate is a constant compiled into Character.UpdateOxygen, so this hands back the rest of what was taken.
/// What they do take in, they breathe back out as CO₂ at body temperature.
/// </summary>
[HarmonyPatch(typeof(Character), "UpdateOxygen")]
public static class BreathingPatch
{
    public const float ConsumptionMultiplier = 0.2f;

    /// <summary>Moles of CO₂ breathed out per mole of O₂ taken in.</summary>
    public const float RespiratoryQuotient = 0.85f;

    /// <summary>Temperature of breathed-out gas, K.</summary>
    public const float ExhaleTemperature = 310.0f;

    /// <summary>O₂ one person takes in, mol/s.</summary>
    public static double OxygenPerPerson => Hull.OxygenConsumptionSpeed * ConsumptionMultiplier * HullFluids.MolesO2PerOxygenUnit;

    public static void Prefix(Character __instance, out (Hull? Hull, float Oxygen) __state)
    {
        Hull? hull = __instance.AnimController?.CurrentHull;
        __state = (hull, hull?.Oxygen ?? 0.0f);
    }

    public static void Postfix(Character __instance, (Hull? Hull, float Oxygen) __state)
    {
        if (__state.Hull is not Hull hull || __instance.AnimController?.CurrentHull != hull) { return; }
        float used = __state.Oxygen - hull.Oxygen;
        if (used <= 0.0f) { return; }
        hull.Oxygen += used * (1.0f - ConsumptionMultiplier);
        OxygenLedger.Breathed += used * ConsumptionMultiplier * HullFluids.MolesO2PerOxygenUnit;
        if (HullSim.IsAuthority) { Exhale(hull, used * ConsumptionMultiplier * HullFluids.MolesO2PerOxygenUnit); }
    }

    /// <summary>Breathes out the CO₂ for <paramref name="oxygen"/> moles of O₂ taken in.</summary>
    public static void Exhale(Hull hull, double oxygen, float respiratoryQuotient = RespiratoryQuotient, float temperature = ExhaleTemperature)
    {
        if (oxygen <= 0.0) { return; }
        var breath = new FluidMixture { Temperature = temperature };
        breath.Add(FluidTypes.CarbonDioxide, oxygen * respiratoryQuotient);
        FluidEnvironment.AddGas(hull, breath);
    }
}
