using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// A batch of fluid travelling through pipes. Pipes are vanilla wires: a device sends a signal out of a fluid port
/// while a packet is active, and fluid components on the other end of the pipes fill or drain it in ReceiveSignal.
/// </summary>
public sealed class FluidPacket
{
    /// <summary>True if the sender is asking for fluid rather than offering it.</summary>
    public required bool IsRequest { get; init; }

    /// <summary>Push: the fluid still on offer. Request: the fluid received so far.</summary>
    public FluidMixture Fluid { get; init; } = new();

    /// <summary>Request only: liquid volume still wanted, in liters.</summary>
    public double RequestedLiters { get; set; }

    /// <summary>Request only: the fluid type wanted, or null for any.</summary>
    public FluidType? Filter { get; init; }
}

public static class FluidNetwork
{
    /// <summary>Connections whose name starts with this are fluid ports.</summary>
    public const string PortPrefix = "fluid";

    public static readonly Identifier PipeTag = "pipe".ToIdentifier();

    /// <summary>Temperature of the sea.</summary>
    public const float AmbientTemperature = 94.0f;

    /// <summary>What the sea (and anything flooding in from outside) is made of.</summary>
    public static FluidType SeaFluid => FluidTypes.Methane;

    /// <summary>Liters per unit of hull volume (px², assuming 100 px = 1 m and 1 m depth).</summary>
    public const float LitersPerHullUnit = 0.1f;

    /// <summary>The packet being delivered right now, if any. Fluid components read it in ReceiveSignal.</summary>
    public static FluidPacket? Current { get; private set; }

    public static bool IsFluidPort(Connection connection)
        => connection.Name.StartsWith(PortPrefix, StringComparison.OrdinalIgnoreCase);

    public static bool IsPipe(Wire wire) => wire.Item.HasTag(PipeTag);

    public static bool IsConnected(Connection? port) => port != null && port.Recipients.Count > 0;

    public static Connection? FindPort(Item item, string name)
        => item.Connections?.FirstOrDefault(c => c.Name == name);

    /// <summary>Offers <paramref name="offer"/> to the network. Whatever isn't accepted is left in it.</summary>
    /// <returns>Liters accepted.</returns>
    public static double Push(Connection port, FluidMixture offer)
    {
        double before = offer.TotalLiquidVolume;
        if (before <= 0.0 || !IsConnected(port)) { return 0.0; }
        Deliver(port, new FluidPacket { IsRequest = false, Fluid = offer });
        return before - offer.TotalLiquidVolume;
    }

    /// <summary>Asks the network for up to <paramref name="liters"/> of fluid.</summary>
    /// <returns>The fluid supplied (possibly empty).</returns>
    public static FluidMixture Request(Connection port, double liters, FluidType? filter = null)
    {
        var packet = new FluidPacket { IsRequest = true, RequestedLiters = liters, Filter = filter };
        if (liters > 0.0 && IsConnected(port)) { Deliver(port, packet); }
        return packet.Fluid;
    }

    private static void Deliver(Connection port, FluidPacket packet)
    {
        var previous = Current;
        Current = packet;
        try
        {
            Signal signal = default;
            signal.value = "fluid";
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
