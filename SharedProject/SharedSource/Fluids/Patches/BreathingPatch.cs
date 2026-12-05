using Barotrauma;
using HarmonyLib;

namespace Thermotrauma.Fluids;

/// <summary>
/// Characters breathe a fifth as much oxygen as in vanilla: about 400 times a real person's use rather than 2000.
/// Vanilla's rate is a constant compiled into Character.UpdateOxygen, so this hands back the rest of what was taken.
/// </summary>
[HarmonyPatch(typeof(Character), "UpdateOxygen")]
public static class BreathingPatch
{
    public const float ConsumptionMultiplier = 0.2f;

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
        if (used > 0.0f) { hull.Oxygen += used * (1.0f - ConsumptionMultiplier); }
    }
}
