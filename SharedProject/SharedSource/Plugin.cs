using Barotrauma;
using Barotrauma.Plugins;
using Microsoft.Xna.Framework;
using Thermotrauma.Fluids;

namespace Thermotrauma;

public partial class Plugin : IBarotraumaPlugin
{
    public static readonly IDebugConsole DebugConsole = PluginServiceProvider.GetService<IDebugConsole>();
    public static readonly IItemComponentRegistrar ItemComponentRegistrar = PluginServiceProvider.GetService<IItemComponentRegistrar>();
    public static readonly IHarmonyProvider HarmonyProvider = PluginServiceProvider.GetService<IHarmonyProvider>();
    public static readonly IGameNetwork GameNetwork = PluginServiceProvider.GetService<IGameNetwork>();
    public static readonly ISimpleHookService HookService = PluginServiceProvider.GetService<ISimpleHookService>();

    public void Init()
    {
        DebugConsole.NewMessage("Plugin loaded", Color.Lime);

        ItemComponentRegistrar.RegisterItemComponent<FluidContainer>();
        ItemComponentRegistrar.RegisterItemComponent<FluidAnalyzer>();
        ItemComponentRegistrar.RegisterItemComponent<FluidVent>();
        ItemComponentRegistrar.RegisterItemComponent<FluidPump>();
        ItemComponentRegistrar.RegisterItemComponent<FluidFan>();
        ItemComponentRegistrar.RegisterItemComponent<FluidJunction>();
        ItemComponentRegistrar.RegisterItemComponent<FluidValve>();
        ItemComponentRegistrar.RegisterItemComponent<FluidHeater>();
        ItemComponentRegistrar.RegisterItemComponent<ReactorCoolant>();
        ItemComponentRegistrar.RegisterItemComponent<HeatExchanger>();
        ItemComponentRegistrar.RegisterItemComponent<InlineHeatExchanger>();
        ItemComponentRegistrar.RegisterItemComponent<FluidSensor>();
        ItemComponentRegistrar.RegisterItemComponent<RoomSensor>();
        ItemComponentRegistrar.RegisterItemComponent<CondenserScrubber>();
        ItemComponentRegistrar.RegisterItemComponent<ChemicalScrubber>();
        ItemComponentRegistrar.RegisterItemComponent<Electrolyser>();
        ItemComponentRegistrar.RegisterItemComponent<PressureRegulator>();
        ItemComponentRegistrar.RegisterItemComponent<TestBreather>();
        ItemComponentRegistrar.RegisterItemComponent<SabatierReactor>();
        ItemComponentRegistrar.RegisterItemComponent<FractioningTower>();
        ItemComponentRegistrar.RegisterItemComponent<GasLiquidSeparator>();
        ItemComponentRegistrar.RegisterItemComponent<RoomHeater>();
        ItemComponentRegistrar.RegisterItemComponent<IceMelter>();
        ItemComponentRegistrar.RegisterItemComponent<Cylinder>();
        ItemComponentRegistrar.RegisterItemComponent<CylinderFiller>();
        ItemComponentRegistrar.RegisterItemComponent<CylinderEvacuator>();
        ItemComponentRegistrar.RegisterItemComponent<Signals.PidController>();
        HarmonyProvider.PatchAll();
        GameNetwork.RegisterNetworkHeaders<ThermoNetHeader>();

        InitProjectSpecific();
    }

    public partial void InitProjectSpecific();

    public void Dispose() 
    { 
        DebugConsole.NewMessage("Plugin unloaded", Color.Red); 
    }

    public void OnContentLoaded()
    {
        
    }
}