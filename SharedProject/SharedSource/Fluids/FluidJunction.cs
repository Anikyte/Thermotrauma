using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// Joins every pipe on its fluid ports into one network: a splitter (one fluid_in, several fluid_outs) or a
/// combiner (several fluid_ins, one fluid_out). It holds no fluid and has no pressure of its own; since pipes always
/// run from outputs to inputs, fluid can only pass through it from its inputs to its outputs.
/// </summary>
public class FluidJunction : ItemComponent, IFluidDevice
{
    public FluidJunction(Item item, ContentXElement element) : base(item, element)
    {
        FluidNetwork.Register(this);
    }

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override void ReceiveSignal(Signal signal, Connection connection) => FluidNetwork.OnSignal(this, connection);

    public IEnumerable<Connection> LinkedPorts(Connection port)
        => item.Connections?.Where(c => c != port && FluidNetwork.IsFluidPort(c)) ?? Enumerable.Empty<Connection>();

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = 0.0;
        conductance = 0.0;
        return false;
    }

    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases) => 0.0;
    public double MaxInflow(Connection port, double targetPressure) => 0.0;
    public FluidPacket Extract(Connection port, double liters, PhaseMask phases) => new();
    public void Insert(Connection port, FluidPacket fluid, double liters) { }
}
