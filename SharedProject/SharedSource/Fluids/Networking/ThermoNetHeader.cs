namespace Thermotrauma.Fluids;

/// <summary>Plugin-level network messages, outside of item events.</summary>
public enum ThermoNetHeader
{
    HullFluids,
    /// <summary>Server to client: port readings of the item the client is inspecting.</summary>
    FluidPorts,
    /// <summary>Client to server: which item the client is inspecting.</summary>
    FluidWatch
}
