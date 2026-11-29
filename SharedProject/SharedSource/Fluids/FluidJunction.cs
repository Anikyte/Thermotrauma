using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// Joins every pipe on its fluid ports into one network, so it works as both a splitter and a combiner.
/// It holds no fluid and has no pressure of its own.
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

    public double MaxOutflow(Connection port, double targetPressure) => 0.0;
    public double MaxInflow(Connection port, double targetPressure) => 0.0;
    public FluidMixture Extract(Connection port, double liters) => new();
    public void Insert(Connection port, FluidMixture fluid) { }
}
