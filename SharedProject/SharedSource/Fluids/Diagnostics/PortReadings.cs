using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>Temperature and makeup of some fluid, in moles per fluid.</summary>
[NetworkSerialize]
public readonly record struct FluidSample(float Temperature, ImmutableArray<FluidAmount> Liquids, ImmutableArray<FluidAmount> Gases) : INetSerializableStruct
{
    public static readonly FluidSample None = new(0.0f, ImmutableArray<FluidAmount>.Empty, ImmutableArray<FluidAmount>.Empty);

    public bool IsEmpty => Liquids.IsDefaultOrEmpty && Gases.IsDefaultOrEmpty;

    public static FluidSample Of(FluidPacket packet) => new(
        packet.Temperature,
        packet.Liquid.Moles.Select(kvp => new FluidAmount(kvp.Key.Identifier, (float)kvp.Value)).ToImmutableArray(),
        packet.Gas.Moles.Select(kvp => new FluidAmount(kvp.Key.Identifier, (float)kvp.Value)).ToImmutableArray());
}

/// <summary>What one fluid port of an item has seen.</summary>
/// <param name="Connected">Part of a pipe network as of the last network update.</param>
/// <param name="PortPressure">The device's own pressure at the port, Pa; NaN while the port is closed.</param>
/// <param name="LinePressure">Pressure of the rest of the network, Pa.</param>
/// <param name="Flow">Liters per second through this port, averaged.</param>
/// <param name="PipeFlow">Liters per second moving through the whole network, averaged.</param>
/// <param name="Port">The last fluid that went through this port.</param>
/// <param name="Pipe">The last fluid that moved through the network.</param>
[NetworkSerialize]
public readonly record struct FluidPortData(
    Identifier Name,
    bool IsOutput,
    bool Connected,
    float PortPressure,
    float LinePressure,
    float Flow,
    float PipeFlow,
    FluidSample Port,
    FluidSample Pipe) : INetSerializableStruct;

[NetworkSerialize]
public readonly record struct FluidPortsMessage(ushort ItemId, ImmutableArray<FluidPortData> Ports) : INetSerializableStruct;

/// <summary>Sent by a client: which item's ports it wants readings for (0 for none).</summary>
[NetworkSerialize]
public readonly record struct FluidWatchMessage(ushort ItemId) : INetSerializableStruct;

/// <summary>
/// Readings of every fluid port, recorded by <see cref="FluidNetwork"/> as it settles each network. Only the server
/// (or singleplayer) records them; clients ask for the item they're looking at.
/// </summary>
public static class PortReadings
{
    private sealed class Reading
    {
        public int Frame = -1;
        public float PortPressure = float.NaN, LinePressure, Flow, PipeFlow;
        public FluidSample Port = FluidSample.None, Pipe = FluidSample.None;

        /// <summary>A port can be on several networks in one frame (each pipe on a vent): their flows add up.</summary>
        public float FlowBefore, PipeFlowBefore;
        public double FrameMoved, FramePipeMoved;
    }

    private static readonly ConditionalWeakTable<Connection, Reading> readings = new();

    internal static void Record(Connection port, double portPressure, double linePressure, double moved, FluidPacket? fluid,
        double pipeMoved, FluidPacket? pipeFluid, float deltaTime)
    {
        Reading r = readings.GetValue(port, static _ => new Reading());
        float dt = Math.Max(deltaTime, 1e-4f), smoothing = Math.Min(1.0f, dt * 4.0f);
        if (r.Frame != FluidNetwork.Frame)
        {
            r.Frame = FluidNetwork.Frame;
            r.FlowBefore = r.Flow;
            r.PipeFlowBefore = r.PipeFlow;
            r.FrameMoved = r.FramePipeMoved = 0.0;
        }
        r.FrameMoved += moved;
        r.FramePipeMoved += pipeMoved;
        r.PortPressure = (float)portPressure;
        r.LinePressure = (float)linePressure;
        r.Flow = MathHelper.Lerp(r.FlowBefore, (float)(r.FrameMoved / dt), smoothing);
        r.PipeFlow = MathHelper.Lerp(r.PipeFlowBefore, (float)(r.FramePipeMoved / dt), smoothing);
        if (fluid is { IsEmpty: false }) { r.Port = FluidSample.Of(fluid); }
        if (pipeFluid is { IsEmpty: false }) { r.Pipe = FluidSample.Of(pipeFluid); }
    }

    /// <summary>Readings of every fluid port on the item.</summary>
    public static ImmutableArray<FluidPortData> Collect(Item item)
    {
        if (item.Connections == null) { return ImmutableArray<FluidPortData>.Empty; }
        var result = ImmutableArray.CreateBuilder<FluidPortData>();
        foreach (Connection port in item.Connections)
        {
            if (!FluidNetwork.IsFluidPort(port)) { continue; }
            if (readings.TryGetValue(port, out Reading? r) && r.Frame == FluidNetwork.Frame && FluidNetwork.IsConnected(port))
            {
                result.Add(new FluidPortData(port.Name.ToIdentifier(), port.IsOutput, true,
                    r.PortPressure, r.LinePressure, r.Flow, r.PipeFlow, r.Port, r.Pipe));
            }
            else
            {
                result.Add(new FluidPortData(port.Name.ToIdentifier(), port.IsOutput, false,
                    float.NaN, 0.0f, 0.0f, 0.0f, r?.Port ?? FluidSample.None, FluidSample.None));
            }
        }
        return result.ToImmutable();
    }

    /// <summary>Whether the item has anything the fluid inspector can show: a fluid component or a fluid port.</summary>
    public static bool IsFluidItem(Item item)
        => item.Components.Any(c => c.GetType().Namespace == typeof(PortReadings).Namespace) ||
           (item.Connections?.Any(FluidNetwork.IsFluidPort) ?? false);
}
