using Barotrauma;
using Barotrauma.Plugins;
using Thermotrauma.Fluids;

namespace Thermotrauma;

public partial class Plugin
{
    public partial void InitProjectSpecific()
    {
        HookService.RegisterHook<PluginClientJoinedRoundDelegate>(HullFluids.SendAllTo);
        GameNetwork.RegisterHandler<ThermoNetHeader, FluidWatchMessage>(ThermoNetHeader.FluidWatch, FluidInspector.OnWatch);
    }
}
