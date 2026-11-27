using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>Handheld readout of the fluids, temperature and pressure of the hull the item is in. Display only.</summary>
public partial class FluidAnalyzer : ItemComponent
{
    public FluidAnalyzer(Item item, ContentXElement element) : base(item, element)
    {
#if CLIENT
        CreateGUI();
#endif
    }
}
