using Barotrauma;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>Human-readable summary of a hull's fluids, shared by the analyzer item and the console command.</summary>
public static class HullFluidsReadout
{
    public static List<(string Text, Color Color)> Describe(Hull? hull, float worldY)
    {
        var result = new List<(string, Color)>();
        if (hull == null)
        {
            result.Add(("Open sea", Color.White));
            result.Add(($"Depth: {FluidEnvironment.DepthAt(worldY):0} m", Color.White));
            result.Add(($"Pressure: {FluidEnvironment.SeaPressureAt(worldY) / 1000.0:0.#} kPa", Color.White));
            result.Add(($"Temperature: {FluidNetwork.AmbientTemperature:0.#} K", Color.White));
            result.Add(($"Liquid: {FluidNetwork.SeaFluid.Name}", Opaque(FluidNetwork.SeaFluid.Color)));
            return result;
        }
        if (!HullFluids.TryGet(hull, out HullFluids fluids))
        {
            result.Add(("Waiting for readings...", Color.Orange));
            return result;
        }

        result.Add(($"{hull.DisplayName}", Color.White));
        result.Add(($"Pressure: {fluids.Pressure / 1000.0:0.#} kPa", Color.White));

        double liquid = fluids.Liquids.TotalLiquidVolume;
        double fill = fluids.VolumeLiters <= 0.0 ? 0.0 : liquid / fluids.VolumeLiters * 100.0;
        result.Add(($"Liquid: {liquid:0} L ({fill:0.#}% full){TemperatureText(fluids.Liquids)}", Color.LightBlue));
        foreach (var (type, _) in fluids.Liquids.Moles.OrderByDescending(kvp => fluids.Liquids.GetLiquidVolume(kvp.Key)))
        {
            result.Add(($"   {type.Name}: {fluids.Liquids.GetLiquidVolume(type) / liquid * 100.0:0.#}%", Opaque(type.Color)));
        }

        double gas = fluids.Gases.TotalMoles;
        result.Add(($"Gas:{TemperatureText(fluids.Gases)}", Color.LightGreen));
        foreach (var (type, moles) in fluids.Gases.Moles.OrderByDescending(kvp => kvp.Value))
        {
            result.Add(($"   {type.Name}: {moles / gas * 100.0:0.#}% ({fluids.PartialPressure(moles) / 1000.0:0.#} kPa)", Color.LightGreen));
        }
        return result;
    }

    private static string TemperatureText(FluidMixture pool) => pool.IsEmpty ? "" : $", {pool.Temperature:0.#} K";

    private static Color Opaque(Color color)
    {
        // Lift very dark fluid colors so they stay readable on the dark UI.
        Color c = new Color(color.R, color.G, color.B, (byte)255);
        return Color.Lerp(c, Color.White, 0.35f);
    }

    /// <summary>Console command: prints the fluid state of the controlled character's hull.</summary>
    public static void PrintCurrentHull(string[] args)
    {
        foreach (var (text, color) in Describe(Character.Controlled?.CurrentHull, Character.Controlled?.WorldPosition.Y ?? 0.0f))
        {
            Plugin.DebugConsole.NewMessage(text, color);
        }
    }
}
