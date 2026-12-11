using Barotrauma;
using Barotrauma.Items.Components;
using HarmonyLib;

namespace Thermotrauma.Fluids;

/// <summary>
/// Pipes are vanilla wires. Each frame, every network of connected fluid ports is found by sending probe signals
/// through the pipes, then settled: pipes hold no fluid, so the network meets at one junction pressure and fluid
/// flows into every port below it. Every output above the inputs feeds in, so lines joining at one port mix.
/// </summary>
public static class FluidNetwork
{
    /// <summary>Connections whose name starts with this are fluid ports.</summary>
    public const string PortPrefix = "fluid";

    public static readonly Identifier PipeTag = "pipe".ToIdentifier();

    /// <summary>Temperature of the sea.</summary>
    public const float AmbientTemperature = 94.0f;

    /// <summary>What the sea (and anything flooding in from outside) is made of.</summary>
    public static FluidType SeaFluid => FluidTypes.Methane;

    /// <summary>
    /// Liters per unit of hull volume (px², assuming 100 px = 1 m and 0.25 m depth). Rooms are kept small so scrubbers
    /// turn their air over quickly. Breathing is measured in vanilla oxygen units, which scale with this, so air runs
    /// out at the same rate relative to the room.
    /// </summary>
    public const float LitersPerHullUnit = 0.025f;

    /// <summary>Conductances are configured in L/s per kPa.</summary>
    public const double PerKilopascal = 0.001;

    private const double MinTransfer = 1e-6;

    /// <summary>Incremented once per network update, so devices can tell whether per-frame state is current.</summary>
    public static int Frame { get; private set; }

    private static readonly HashSet<IFluidDevice> devices = new();

    public static IReadOnlyCollection<IFluidDevice> Devices => devices;

    public static void Register(IFluidDevice device) => devices.Add(device);
    public static void Unregister(IFluidDevice device) => devices.Remove(device);

    public static bool IsFluidPort(Connection connection)
        => connection.Name.StartsWith(PortPrefix, StringComparison.OrdinalIgnoreCase);

    public static bool IsPipe(Wire wire) => wire.Item.HasTag(PipeTag);

    public static bool IsConnected(Connection? port) => port != null && port.Recipients.Count > 0;

    /// <summary>Fluid leaves a device through its output ports and enters through its inputs.</summary>
    public static bool IsOutlet(Connection port) => port.IsOutput;

    public static Connection? FindPort(Item item, string name)
        => item.Connections?.FirstOrDefault(c => c.Name == name);

    private sealed class Endpoint
    {
        public required IFluidDevice Device;
        public required Connection Port;
        public double Pressure;
        public double Conductance;
        public double Transfer;

        /// <summary>Liters that actually went through the port this frame, and what they were.</summary>
        public double Moved;
        public FluidPacket? Fluid;
    }

    /// <summary>Ports that answered the probe signal currently being sent.</summary>
    private static List<(IFluidDevice, Connection)>? probeResults;

    /// <summary>Fluid devices call this from ReceiveSignal.</summary>
    public static void OnSignal(IFluidDevice device, Connection connection)
    {
        if (probeResults != null && IsFluidPort(connection)) { probeResults.Add((device, connection)); }
    }

    private static readonly HashSet<Connection> visited = new();
    private static readonly HashSet<Connection> inNetwork = new();
    private static readonly HashSet<Wire> separateWiresDone = new();
    private static readonly Queue<(IFluidDevice, Connection)> queue = new();
    private static readonly List<Endpoint> network = new();

    public static void Update(float deltaTime)
    {
        Frame++;
        visited.Clear();
        separateWiresDone.Clear();
        foreach (IFluidDevice device in devices.ToList())
        {
            if (device.Item.Removed || device.Item.Connections == null) { continue; }
            foreach (Connection port in device.Item.Connections)
            {
                if (!IsFluidPort(port) || !IsConnected(port)) { continue; }
                if (device.SeparatesPipes(port))
                {
                    // Each pipe is a network of its own. Ones already settled from their other end are skipped.
                    foreach (Wire wire in port.Wires.ToList())
                    {
                        Connection? other = wire.OtherConnection(port);
                        if (other == null || visited.Contains(other) || !separateWiresDone.Add(wire)) { continue; }
                        Discover(device, port, wire);
                        Settle(deltaTime);
                    }
                    continue;
                }
                if (visited.Contains(port)) { continue; }
                Discover(device, port, null);
                Settle(deltaTime);
            }
        }
    }

    /// <summary>
    /// Collects every port reachable from <paramref name="start"/> through pipes, or only through
    /// <paramref name="onlyWire"/> at the start. Ports whose pipes are kept apart end the search: they join every
    /// network they're on without linking them.
    /// </summary>
    private static void Discover(IFluidDevice device, Connection start, Wire? onlyWire)
    {
        network.Clear();
        queue.Clear();
        inNetwork.Clear();
        inNetwork.Add(start);
        if (!device.SeparatesPipes(start)) { visited.Add(start); }
        queue.Enqueue((device, start));
        var found = new List<(IFluidDevice, Connection)>();
        while (queue.Count > 0)
        {
            var (d, port) = queue.Dequeue();
            network.Add(new Endpoint { Device = d, Port = port });

            bool separate = d.SeparatesPipes(port);
            if (separate && (port != start || onlyWire == null)) { continue; }

            found.Clear();
            probeResults = found;
            try
            {
                Signal signal = default;
                signal.value = "fluid";
                signal.source = port.Item;
                signal.strength = 1.0f;
                if (separate)
                {
                    if (onlyWire!.OtherConnection(port) is Connection other) { Connection.SendSignalIntoConnection(signal, other); }
                }
                else
                {
                    port.Item.SendSignal(signal, port);
                }
            }
            finally
            {
                probeResults = null;
            }
            if (!separate)
            {
                foreach (Connection linked in d.LinkedPorts(port))
                {
                    found.Add((d, linked));
                }
            }
            foreach (var (foundDevice, foundPort) in found)
            {
                if (!inNetwork.Add(foundPort)) { continue; }
                if (!foundDevice.SeparatesPipes(foundPort) && !visited.Add(foundPort)) { continue; }
                queue.Enqueue((foundDevice, foundPort));
            }
        }
    }

    private static void Settle(float deltaTime)
    {
        var open = new List<Endpoint>();
        foreach (Endpoint e in network)
        {
            e.Transfer = 0.0;
            e.Moved = 0.0;
            e.Fluid = null;
            if (e.Device.TryGetPort(e.Port, out e.Pressure, out e.Conductance) && e.Conductance > 0.0) { open.Add(e); }
            else { e.Conductance = 0.0; }
        }
        double totalG = open.Sum(e => e.Conductance), totalGP = open.Sum(e => e.Conductance * e.Pressure);

        PhaseMask accepted = PhaseMask.None;
        foreach (Endpoint e in open)
        {
            if (!IsOutlet(e.Port)) { accepted |= e.Device.AcceptedPhases(e.Port); }
        }
        foreach (Endpoint e in network)
        {
            if (IsOutlet(e.Port)) { e.Device.OnNetworkPhases(e.Port, accepted); }
        }

        pipeFluid = null;
        pipeMoved = 0.0;
        Transfer(open, accepted, deltaTime);

        foreach (Endpoint e in network)
        {
            double g = totalG - e.Conductance;
            double gp = totalGP - e.Conductance * e.Pressure;
            double linePressure = g > 1e-12 ? gp / g : 0.0;
            e.Device.OnNetworkPressure(e.Port, linePressure, Math.Max(g, 0.0));
            PortReadings.Record(e.Port, e.Conductance > 0.0 ? e.Pressure : double.NaN, linePressure, e.Moved, e.Fluid, pipeMoved, pipeFluid, deltaTime);
        }
    }

    /// <summary>Everything that flowed through the network being settled this frame, for <see cref="PortReadings"/>.</summary>
    private static FluidPacket? pipeFluid;
    private static double pipeMoved;

    private static void Transfer(List<Endpoint> open, PhaseMask accepted, float deltaTime)
    {
        if (accepted == PhaseMask.None) { return; }
        // Find the junction pressure, dropping ports that can't flow the way it would push them: inputs above it,
        // outputs below it, and anything empty or full.
        var outlets = open.Where(e => IsOutlet(e.Port)).ToList();
        double junction = 0.0;
        for (int iteration = 0; iteration <= network.Count; iteration++)
        {
            if (open.Count < 2) { return; }
            double sumG = 0.0, sumGP = 0.0;
            foreach (Endpoint e in open)
            {
                sumG += e.Conductance;
                sumGP += e.Conductance * e.Pressure;
            }
            junction = sumGP / sumG;
            int removed = open.RemoveAll(e =>
                (e.Pressure > junction && (!IsOutlet(e.Port) || e.Device.MaxOutflow(e.Port, junction, accepted) <= 0.0)) ||
                (e.Pressure < junction && (IsOutlet(e.Port) || e.Device.MaxInflow(e.Port, junction) <= 0.0)));
            if (removed == 0) { break; }
        }

        var sinks = open.Where(e => e.Pressure < junction).ToList();
        if (sinks.Count == 0 || !open.Any(e => e.Pressure > junction)) { return; }

        // Nothing may overshoot the junction pressure in one step, which keeps stiff devices (full tanks) stable. The
        // inputs set how much flows in total.
        double totalIn = 0.0, sinkG = 0.0, sinkGP = 0.0;
        foreach (Endpoint e in sinks)
        {
            e.Transfer = Math.Min(e.Conductance * (junction - e.Pressure) * deltaTime, e.Device.MaxInflow(e.Port, junction));
            totalIn += e.Transfer;
            sinkG += e.Conductance;
            sinkGP += e.Conductance * e.Pressure;
        }

        // Lines feeding the same network mix: every output above the inputs' pressure contributes, not only those
        // above the junction, each by how hard it pushes against the inputs. The inputs still set the total, so a
        // weaker line takes part of the flow rather than adding to it. Outputs above the junction never drop below
        // it in one step, the weaker ones never below the inputs.
        double sinkPressure = sinkGP / sinkG;
        var sources = outlets.Where(e => e.Pressure > sinkPressure).ToList();
        double totalOut = 0.0;
        foreach (Endpoint e in sources)
        {
            double floor = e.Pressure > junction ? junction : sinkPressure;
            e.Transfer = Math.Min(e.Conductance * (e.Pressure - sinkPressure) * deltaTime, e.Device.MaxOutflow(e.Port, floor, accepted));
            totalOut += e.Transfer;
        }
        double total = Math.Min(totalOut, totalIn);
        if (total < MinTransfer) { return; }

        var flow = new FluidPacket();
        foreach (Endpoint e in sources)
        {
            double liters = e.Transfer * total / totalOut;
            if (liters <= MinTransfer) { continue; }
            FluidPacket part = e.Device.Extract(e.Port, liters, accepted);
            e.Moved = liters;
            e.Fluid = part.Copy();
            flow.Merge(part);
        }
        if (flow.IsEmpty) { return; }
        pipeFluid = flow.Copy();
        pipeMoved = total;

        // Each phase is shared among the inputs that take it, by how much each can take.
        double liquidLiters = Math.Min(total, flow.Liquid.TotalLiquidVolume);
        double gasLiters = total - liquidLiters;
        var shares = sinks.ToDictionary(e => e, _ => (Packet: new FluidPacket(), Liters: 0.0));
        Distribute(flow.Liquid, liquidLiters, PhaseMask.Liquid, (e, part, liters) =>
        {
            var share = shares[e];
            share.Packet.Liquid.Merge(part);
            shares[e] = (share.Packet, share.Liters + liters);
        });
        Distribute(flow.Gas, gasLiters, PhaseMask.Gas, (e, part, liters) =>
        {
            var share = shares[e];
            share.Packet.Gas.Merge(part);
            shares[e] = (share.Packet, share.Liters + liters);
        });
        foreach (var (e, share) in shares)
        {
            if (share.Packet.IsEmpty) { continue; }
            e.Moved = share.Liters;
            e.Fluid = share.Packet.Copy();
            e.Device.Insert(e.Port, share.Packet, share.Liters);
        }

        void Distribute(FluidMixture phase, double liters, PhaseMask mask, Action<Endpoint, FluidMixture, double> give)
        {
            if (phase.IsEmpty) { return; }
            var takers = sinks.Where(e => (e.Device.AcceptedPhases(e.Port) & mask) != 0).ToList();
            // Can't happen (only accepted phases are drawn), but never destroy fluid.
            if (takers.Count == 0) { takers = sinks; }
            double remaining = takers.Sum(e => e.Transfer);
            for (int i = 0; i < takers.Count; i++)
            {
                Endpoint e = takers[i];
                // The last one takes whatever rounding left.
                double fraction = i == takers.Count - 1 || remaining <= 0.0 ? 1.0 : e.Transfer / remaining;
                remaining -= e.Transfer;
                give(e, phase.ExtractFraction(fraction), liters * fraction);
                liters -= liters * fraction;
            }
        }
    }
}
