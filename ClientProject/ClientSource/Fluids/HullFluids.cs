using Barotrauma;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public sealed partial class HullFluids
{
    public static void OnSyncReceived(HullFluidsMessage message)
    {
        if (Entity.FindEntityByID(message.HullId) is not Hull hull) { return; }
        Get(hull).ApplySync(
            message.LiquidTemperature,
            message.GasTemperature,
            message.Liquids.Select(a => (a.Fluid, a.Moles)),
            message.Gases.Select(a => (a.Fluid, a.Moles)));
    }

    /// <summary>Console command: prints the fluid state of the controlled character's hull.</summary>
    public static void PrintCurrentHull(string[] args)
    {
        foreach (var (text, color) in HullFluidsReadout.Describe(Character.Controlled?.CurrentHull, Character.Controlled?.WorldPosition.Y ?? 0.0f))
        {
            Plugin.DebugConsole.NewMessage(text, color);
        }
    }
}
