using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// Something with fluid ports that can take part in a pipe network.
/// Each port has a pressure and a conductance; fluid flows from high to low pressure, but only out of output ports
/// (fluid_out) and into input ports (fluid_in). Only output ports are asked for outflow, and only inputs for inflow.
/// </summary>
public interface IFluidDevice
{
    Item Item { get; }

    /// <summary>Pressure (Pa) and conductance (L/s per Pa) of the port, or false if the port is closed right now.</summary>
    bool TryGetPort(Connection port, out double pressure, out double conductance);

    /// <summary>
    /// Liters of the given phases that can flow out of the port before its pressure falls to
    /// <paramref name="targetPressure"/>.
    /// </summary>
    double MaxOutflow(Connection port, double targetPressure, PhaseMask phases);

    /// <summary>Liters that can flow into the port before its pressure rises to <paramref name="targetPressure"/>.</summary>
    double MaxInflow(Connection port, double targetPressure);

    /// <summary>
    /// Removes up to <paramref name="liters"/> of the given phases through an output port (measured at the port's
    /// pressure).
    /// </summary>
    FluidPacket Extract(Connection port, double liters, PhaseMask phases);

    /// <summary>Phases an input port takes in. The network only draws what some input on it accepts.</summary>
    PhaseMask AcceptedPhases(Connection port) => PhaseMask.Both;

    /// <summary>Called each frame on output ports with the phases the inputs on their network accept.</summary>
    void OnNetworkPhases(Connection port, PhaseMask accepted) { }

    /// <summary>Takes in fluid through an input port. <paramref name="liters"/> is the volume it was drawn as.</summary>
    void Insert(Connection port, FluidPacket fluid, double liters);

    /// <summary>
    /// Called each frame after the network has settled, with the conductance-weighted pressure (Pa) of the other
    /// open ports on the network and their total conductance (L/s per Pa).
    /// </summary>
    void OnNetworkPressure(Connection port, double pressure, double conductance) { }

    /// <summary>Other ports of this device that are part of the same network as <paramref name="port"/> (e.g. a pipe junction).</summary>
    IEnumerable<Connection> LinkedPorts(Connection port) => Enumerable.Empty<Connection>();

    /// <summary>
    /// Whether each pipe on the port acts as if it had the port to itself: the pipes don't meet there, so fluid never
    /// passes from one to another through it, and each only sees this port's pressure and its own line's.
    /// </summary>
    bool SeparatesPipes(Connection port) => false;
}
