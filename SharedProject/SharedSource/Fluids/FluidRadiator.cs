using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// Fins that fluid flows through, fluid_in to fluid_out, shedding or picking up heat from whatever surrounds them:
/// the room's gas, its liquid if they're submerged, or the sea outside. Liquid around them carries heat far better.
/// </summary>
public class FluidRadiator : ItemComponent, IFluidDevice
{
    private readonly FluidPassage passage = new();
    private readonly ThermalMass fins = new();
    private bool finsInitialized;

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily fluid flows through, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    [Serialize(20000.0f, IsPropertySaveable.No, description: "Heat capacity of the fins, J/K.")]
    public float FinHeatCapacity { get; set; }

    [Serialize(0.9f, IsPropertySaveable.No, description: "How far fluid passing through gets toward the fins' temperature, 0-1.")]
    public float Effectiveness { get; set; }

    [Serialize(300.0f, IsPropertySaveable.No, description: "Heat transfer from the fins to surrounding gas, W/K.")]
    public float GasConductance { get; set; }

    [Serialize(3000.0f, IsPropertySaveable.No, description: "Heat transfer from the fins to surrounding liquid, W/K.")]
    public float LiquidConductance { get; set; }

    public float FinTemperature => fins.Temperature;

    public FluidRadiator(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        passage.OnEnter = fluid => fins.Exchange(fluid, Math.Clamp(Effectiveness, 0.0f, 1.0f));
        FluidNetwork.Register(this);
    }

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override void ReceiveSignal(Signal signal, Connection connection) => FluidNetwork.OnSignal(this, connection);

    public override void Update(float deltaTime, Camera cam)
    {
        passage.Conductance = FlowConductance * FluidNetwork.PerKilopascal;
        passage.Update(deltaTime);
        if (!HullSim.IsAuthority) { return; }

        fins.HeatCapacity = FinHeatCapacity;
        Hull? hull = item.CurrentHull;
        bool submerged = hull == null || !FluidEnvironment.InGas(hull, item.WorldPosition.Y);
        Phase phase = submerged ? Phase.Liquid : Phase.Gas;
        if (!finsInitialized)
        {
            // Start at the temperature of the surroundings.
            fins.Temperature = hull == null ? FluidNetwork.AmbientTemperature : HullFluids.Get(hull).TemperatureOf(phase);
            finsInitialized = true;
        }
        double conductance = submerged ? LiquidConductance : GasConductance;
        if (hull == null) { fins.ConductToSea(conductance, deltaTime); }
        else { fins.Conduct(HullFluids.Get(hull), phase, conductance, deltaTime); }
    }

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = conductance = 0.0;
        return passage.IsPort(port) && passage.TryGetPort(port, out pressure, out conductance);
    }

    public void OnNetworkPressure(Connection port, double pressure, double conductance) => passage.OnNetworkPressure(port, pressure, conductance);
    public void OnNetworkPhases(Connection port, PhaseMask accepted) => passage.OnNetworkPhases(port, accepted);
    public PhaseMask AcceptedPhases(Connection port) => passage.AcceptedPhases(port);
    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases) => passage.MaxOutflow(port, phases);
    public double MaxInflow(Connection port, double targetPressure) => passage.MaxInflow(port);
    public FluidPacket Extract(Connection port, double liters, PhaseMask phases) => passage.Extract(port, liters, phases);
    public void Insert(Connection port, FluidPacket fluid, double liters) => passage.Insert(port, fluid, liters);
}
