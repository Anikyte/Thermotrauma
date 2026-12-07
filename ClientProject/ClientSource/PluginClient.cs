using Barotrauma;
using Barotrauma.Plugins;
using Thermotrauma.Fluids;

namespace Thermotrauma;

public partial class Plugin
{
    public partial void InitProjectSpecific()
    {
        GameNetwork.RegisterHandler<ThermoNetHeader, HullFluidsMessage>(ThermoNetHeader.HullFluids, HullFluids.OnSyncReceived);
        DebugConsole.RegisterCommand("hullfluids", "hullfluids: Show the fluids, temperature and pressure of your current hull.",
            CommandFlags.DoNotRelayToServer, HullFluidsReadout.PrintCurrentHull);
        GameNetwork.RegisterHandler<ThermoNetHeader, FluidPortsMessage>(ThermoNetHeader.FluidPorts, FluidInspector.OnPortsReceived);
        DebugConsole.RegisterCommand("fluidinspector", "fluidinspector: Toggle the fluid debug panel shown for the fluid item you select, focus or point at.",
            CommandFlags.DoNotRelayToServer, FluidInspector.Toggle);
        DebugConsole.RegisterCommand("o2ledger", "o2ledger: Toggle a report every 10 s of where oxygen goes: made, into and out of rooms, breathed, lost to the sea.",
            CommandFlags.DoNotRelayToServer, OxygenLedger.Toggle);
    }
}
