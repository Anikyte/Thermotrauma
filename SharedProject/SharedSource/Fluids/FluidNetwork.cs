using Barotrauma;
using Barotrauma.Items.Components;
using HarmonyLib;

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

    /// <summary>Liters that can flow out of the port before its pressure falls to <paramref name="targetPressure"/>.</summary>
    double MaxOutflow(Connection port, double targetPressure);

    /// <summary>Liters that can flow into the port before its pressure rises to <paramref name="targetPressure"/>.</summary>
    double MaxInflow(Connection port, double targetPressure);

    /// <summary>Removes up to <paramref name="liters"/> through an output port (measured at the port's pressure).</summary>
    FluidPacket Extract(Connection port, double liters);

    /// <summary>Takes in fluid through an input port. <paramref name="liters"/> is the volume it was drawn as.</summary>
    void Insert(Connection port, FluidPacket fluid, double liters);

    /// <summary>
    /// Called each frame after the network has settled, with the conductance-weighted pressure (Pa) of the other
    /// open ports on the network and their total conductance (L/s per Pa).
    /// </summary>
    void OnNetworkPressure(Connection port, double pressure, double conductance) { }

    /// <summary>Other ports of this device that are part of the same network as <paramref name="port"/> (e.g. a pipe junction).</summary>
    IEnumerable<Connection> LinkedPorts(Connection port) => Enumerable.Empty<Connection>();
}

/// <summary>
/// Pipes are vanilla wires. Each frame, every network of connected fluid ports is found by sending probe signals
/// through the pipes, then settled: pipes hold no fluid, so the network meets at one junction pressure and fluid
/// flows from every port above it to every port below it.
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

    /// <summary>Liters per unit of hull volume (px², assuming 100 px = 1 m and 1 m depth).</summary>
    public const float LitersPerHullUnit = 0.1f;

    /// <summary>Conductances are configured in L/s per kPa.</summary>
    public const double PerKilopascal = 0.001;

    private const double MinTransfer = 1e-6;

    /// <summary>Incremented once per network update, so devices can tell whether per-frame state is current.</summary>
    public static int Frame { get; private set; }

    private static readonly HashSet<IFluidDevice> devices = new();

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
    }

    /// <summary>Ports that answered the probe signal currently being sent.</summary>
    private static List<(IFluidDevice, Connection)>? probeResults;

    /// <summary>Fluid devices call this from ReceiveSignal.</summary>
    public static void OnSignal(IFluidDevice device, Connection connection)
    {
        if (probeResults != null && IsFluidPort(connection)) { probeResults.Add((device, connection)); }
    }

    private static readonly HashSet<Connection> visited = new();
    private static readonly Queue<(IFluidDevice, Connection)> queue = new();
    private static readonly List<Endpoint> network = new();

    public static void Update(float deltaTime)
    {
        Frame++;
        visited.Clear();
        foreach (IFluidDevice device in devices.ToList())
        {
            if (device.Item.Removed || device.Item.Connections == null) { continue; }
            foreach (Connection port in device.Item.Connections)
            {
                if (!IsFluidPort(port) || !IsConnected(port) || visited.Contains(port)) { continue; }
                Discover(device, port);
                Settle(deltaTime);
            }
        }
    }

    /// <summary>Collects every port reachable from <paramref name="start"/> through pipes.</summary>
    private static void Discover(IFluidDevice device, Connection start)
    {
        network.Clear();
        queue.Clear();
        visited.Add(start);
        queue.Enqueue((device, start));
        var found = new List<(IFluidDevice, Connection)>();
        while (queue.Count > 0)
        {
            var (d, port) = queue.Dequeue();
            network.Add(new Endpoint { Device = d, Port = port });

            found.Clear();
            probeResults = found;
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
                probeResults = null;
            }
            foreach (Connection linked in d.LinkedPorts(port))
            {
                found.Add((d, linked));
            }
            foreach (var entry in found)
            {
                if (visited.Add(entry.Item2)) { queue.Enqueue(entry); }
            }
        }
    }

    private static void Settle(float deltaTime)
    {
        var open = new List<Endpoint>();
        foreach (Endpoint e in network)
        {
            e.Transfer = 0.0;
            if (e.Device.TryGetPort(e.Port, out e.Pressure, out e.Conductance) && e.Conductance > 0.0) { open.Add(e); }
            else { e.Conductance = 0.0; }
        }
        double totalG = open.Sum(e => e.Conductance), totalGP = open.Sum(e => e.Conductance * e.Pressure);

        Transfer(open, deltaTime);

        foreach (Endpoint e in network)
        {
            double g = totalG - e.Conductance;
            double gp = totalGP - e.Conductance * e.Pressure;
            e.Device.OnNetworkPressure(e.Port, g > 1e-12 ? gp / g : 0.0, Math.Max(g, 0.0));
        }
    }

    private static void Transfer(List<Endpoint> open, float deltaTime)
    {
        // Find the junction pressure, dropping ports that can't flow the way it would push them: inputs above it,
        // outputs below it, and anything empty or full.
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
                (e.Pressure > junction && (!IsOutlet(e.Port) || e.Device.MaxOutflow(e.Port, junction) <= 0.0)) ||
                (e.Pressure < junction && (IsOutlet(e.Port) || e.Device.MaxInflow(e.Port, junction) <= 0.0)));
            if (removed == 0) { break; }
        }

        var sources = open.Where(e => e.Pressure > junction).ToList();
        var sinks = open.Where(e => e.Pressure < junction).ToList();
        if (sources.Count == 0 || sinks.Count == 0) { return; }

        // Nothing may overshoot the junction pressure in one step, which keeps stiff devices (full tanks) stable.
        double totalOut = 0.0, totalIn = 0.0;
        foreach (Endpoint e in sources)
        {
            e.Transfer = Math.Min(e.Conductance * (e.Pressure - junction) * deltaTime, e.Device.MaxOutflow(e.Port, junction));
            totalOut += e.Transfer;
        }
        foreach (Endpoint e in sinks)
        {
            e.Transfer = Math.Min(e.Conductance * (junction - e.Pressure) * deltaTime, e.Device.MaxInflow(e.Port, junction));
            totalIn += e.Transfer;
        }
        double total = Math.Min(totalOut, totalIn);
        if (total < MinTransfer) { return; }

        var flow = new FluidPacket();
        foreach (Endpoint e in sources)
        {
            double liters = e.Transfer * total / totalOut;
            if (liters > MinTransfer) { flow.Merge(e.Device.Extract(e.Port, liters)); }
        }

        double remaining = totalIn;
        foreach (Endpoint e in sinks)
        {
            if (flow.IsEmpty || remaining <= 0.0) { break; }
            double fraction = e.Transfer / remaining;
            FluidPacket share = flow.ExtractFraction(fraction);
            remaining -= e.Transfer;
            if (!share.IsEmpty) { e.Device.Insert(e.Port, share, e.Transfer * total / totalIn); }
        }
        // Rounding can leave a trace behind; never destroy fluid.
        if (!flow.IsEmpty)
        {
            Endpoint largest = sinks.MaxBy(e => e.Transfer)!;
            largest.Device.Insert(largest.Port, flow, 0.0);
        }
    }
}

[HarmonyPatch(typeof(MapEntity), nameof(MapEntity.UpdateAll))]
public static class FluidNetworkUpdatePatch
{
    public static void Postfix(float deltaTime)
    {
        if (!HullSim.IsAuthority) { return; }
        FluidNetwork.Update(deltaTime);
    }
}
