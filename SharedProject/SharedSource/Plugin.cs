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

    public void Init()
    {
        DebugConsole.NewMessage("Plugin loaded", Color.Lime);

        ItemComponentRegistrar.RegisterItemComponent<FluidContainer>();
        HarmonyProvider.PatchAll();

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