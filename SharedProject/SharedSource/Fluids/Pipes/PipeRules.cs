using Barotrauma;
using Barotrauma.Items.Components;
#if CLIENT
using Microsoft.Xna.Framework;
#endif

namespace Thermotrauma.Fluids;

/// <summary>Keeps pipes on fluid ports and wires off them, and makes every pipe run from an output to an input.</summary>
public static class PipeRules
{
    public static bool CanConnect(Wire wire, Connection connection)
        => FluidNetwork.IsPipe(wire) == FluidNetwork.IsFluidPort(connection);

    /// <summary>The port at the pipe's other end, if it's connected.</summary>
    private static Connection? OtherEnd(Wire wire, Connection connection)
        => wire.Connections.FirstOrDefault(c => c != null && c != connection);

    /// <summary>A pipe whose other end is on an output must end on an input, and the other way around.</summary>
    public static bool HasValidDirection(Wire wire, Connection connection)
        => !FluidNetwork.IsPipe(wire) || OtherEnd(wire, connection) is not Connection other || other.IsOutput != connection.IsOutput;

#if CLIENT
    public static void NotifyRejected(Wire wire, Connection connection)
    {
        string message = !CanConnect(wire, connection)
            ? (FluidNetwork.IsPipe(wire) ? "Pipes can only connect to fluid ports." : "Wires can't connect to fluid ports.")
            : "Pipes must run from a fluid output to a fluid input.";
        GUI.AddMessage(message, Color.Orange);
    }
#endif
}
