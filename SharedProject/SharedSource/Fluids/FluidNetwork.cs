using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// A batch of fluid travelling through pipes. Pipes are vanilla wires: a device sends a signal out of a fluid port
/// while a packet is active, and fluid components on the other end of the pipes fill or drain it in ReceiveSignal.
/// </summary>
public sealed class FluidPacket
{
    public required FluidType Type { get; init; }

    /// <summary>True if the sender is asking for fluid rather than offering it.</summary>
    public required bool IsRequest { get; init; }

    /// <summary>Moles still offered (push) or still wanted (request).</summary>
    public double Remaining { get; set; }

    /// <summary>Temperature of the fluid. Set by the sender on push, by the supplier on request.</summary>
    public float Temperature { get; set; }
}

public static class FluidNetwork
{
    /// <summary>Connections whose name starts with this are fluid ports.</summary>
    public const string PortPrefix = "fluid";

    public static readonly Identifier PipeTag = "pipe".ToIdentifier();

    /// <summary>Temperature of the sea and of hull fluid until hulls track their own.</summary>
    public const float AmbientTemperature = 94.0f;

    /// <summary>Liters per unit of hull water volume (px², assuming 100 px = 1 m and 1 m depth).</summary>
    public const float LitersPerHullUnit = 0.1f;

    /// <summary>The packet being delivered right now, if any. Fluid components read it in ReceiveSignal.</summary>
    public static FluidPacket? Current { get; private set; }

    public static bool IsFluidPort(Connection connection)
        => connection.Name.StartsWith(PortPrefix, StringComparison.OrdinalIgnoreCase);

    public static bool IsPipe(Wire wire) => wire.Item.HasTag(PipeTag);

    public static bool IsConnected(Connection? port) => port != null && port.Recipients.Count > 0;

    public static Connection? FindPort(Item item, string name)
        => item.Connections?.FirstOrDefault(c => c.Name == name);

    /// <returns>Moles accepted by the network.</returns>
    public static double Push(Connection port, FluidType type, double moles, float temperature)
    {
        if (moles <= 0.0 || !IsConnected(port)) { return 0.0; }
        var packet = new FluidPacket { Type = type, IsRequest = false, Remaining = moles, Temperature = temperature };
        Deliver(port, packet);
        return moles - packet.Remaining;
    }

    /// <returns>Moles supplied by the network. <paramref name="temperature"/> is the supplied fluid's temperature.</returns>
    public static double Request(Connection port, FluidType type, double moles, out float temperature)
    {
        temperature = AmbientTemperature;
        if (moles <= 0.0 || !IsConnected(port)) { return 0.0; }
        var packet = new FluidPacket { Type = type, IsRequest = true, Remaining = moles, Temperature = AmbientTemperature };
        Deliver(port, packet);
        temperature = packet.Temperature;
        return moles - packet.Remaining;
    }

    private static void Deliver(Connection port, FluidPacket packet)
    {
        var previous = Current;
        Current = packet;
        try
        {
            Signal signal = default;
            signal.value = packet.Type.Identifier.Value;
            signal.source = port.Item;
            signal.strength = 1.0f;
            port.Item.SendSignal(signal, port);
        }
        finally
        {
            Current = previous;
        }
    }
}
