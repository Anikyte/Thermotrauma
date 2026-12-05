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
    }
}
