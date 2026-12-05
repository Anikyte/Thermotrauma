using Barotrauma;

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
}
