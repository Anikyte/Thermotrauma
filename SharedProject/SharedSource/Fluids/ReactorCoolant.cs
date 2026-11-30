using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// Coolant passage through a reactor, fluid_in to fluid_out. Fluid passing through is heated straight to the core
/// temperature, which follows the reactor's temperature gauge, however fast it flows.
/// A stand-in until the reactor overhaul: it doesn't cool the reactor.
/// </summary>
public class ReactorCoolant : ItemComponent, IFluidDevice
{
    private readonly FluidPassage passage = new();
    private Reactor? reactor;

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily fluid flows through, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    [Serialize(12.0f, IsPropertySaveable.No, description: "Core temperature above the sea's per percent on the reactor's temperature gauge, K.")]
    public float KelvinPerPercent { get; set; }

    /// <summary>K.</summary>
    public float CoreTemperature => FluidNetwork.AmbientTemperature + (reactor?.Temperature ?? 0.0f) * KelvinPerPercent;

    public ReactorCoolant(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        passage.OnEnter = Heat;
        FluidNetwork.Register(this);
    }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        reactor = item.GetComponent<Reactor>();
    }

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override void ReceiveSignal(Signal signal, Connection connection) => FluidNetwork.OnSignal(this, connection);

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        reactor ??= item.GetComponent<Reactor>();
        passage.Conductance = FlowConductance * FluidNetwork.PerKilopascal;
        passage.Update(deltaTime);
    }

    /// <summary>Only heats: fluid hotter than the core passes through unchanged.</summary>
    private void Heat(FluidPacket fluid)
    {
        float core = CoreTemperature;
        if (fluid.Temperature < core) { fluid.Temperature = core; }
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
