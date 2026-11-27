using Barotrauma;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public sealed partial class HullFluids
{
    public static void OnSyncReceived(HullFluidsMessage message)
    {
        if (Entity.FindEntityByID(message.HullId) is not Hull hull) { return; }
        Get(hull).ApplySync(
            message.Temperature,
            message.Liquids.Select(a => (a.Fluid, a.Moles)),
            message.Gases.Select(a => (a.Fluid, a.Moles)));
    }

    /// <summary>Console command: prints the fluid state of the controlled character's hull.</summary>
    public static void PrintCurrentHull(string[] args)
    {
        Hull? hull = Character.Controlled?.CurrentHull;
        if (hull == null)
        {
            Plugin.DebugConsole.NewMessage("Not in a hull.", Color.Orange);
            return;
        }
        HullFluids fluids = Get(hull);
        Plugin.DebugConsole.NewMessage(
            $"{hull.DisplayName}: {fluids.Temperature:0.#} K, {fluids.Pressure / 1000.0:0.##} kPa, " +
            $"liquid {fluids.Liquids.TotalLiquidVolume:0.#} / {fluids.VolumeLiters:0.#} L", Color.White);
        foreach (var (type, moles) in fluids.Liquids.Moles)
        {
            Plugin.DebugConsole.NewMessage(
                $"  liquid {type.Name}: {moles:0.#} mol, {fluids.Liquids.GetLiquidVolume(type):0.#} L", Color.LightBlue);
        }
        foreach (var (type, moles) in fluids.Gases.Moles)
        {
            Plugin.DebugConsole.NewMessage(
                $"  gas {type.Name}: {moles:0.#} mol, {fluids.PartialPressure(moles) / 1000.0:0.##} kPa", Color.LightGreen);
        }
    }
}
