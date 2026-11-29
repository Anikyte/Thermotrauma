using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// A one-way pass-through from fluid_in to fluid_out, used by inline devices like valves and heaters.
/// Each port sits at the pressure of the network on the other side, with a set conductance, so fluid flows through
/// while the inlet side is higher. Fluid passes through a small chamber, since the two sides settle separately.
/// </summary>
public sealed class FluidPassage
{
    public const string InPort = "fluid_in";
    public const string OutPort = "fluid_out";

    /// <summary>The chamber holds this many frames of flow, so it never limits throughput.</summary>
    private const double ChamberFrames = 2.0;

    /// <summary>Called on fluid as it enters the chamber, before it's stored.</summary>
    public Action<FluidPacket>? OnEnter;

    /// <summary>L/s per Pa through the passage. Zero closes it.</summary>
    public double Conductance;

    /// <summary>Pressure of the network on each side, not counting this device, Pa.</summary>
    public double InLinePressure { get; private set; }
    public double OutLinePressure { get; private set; }

    /// <summary>Liters per second moving from fluid_in to fluid_out, averaged.</summary>
    public float CurrFlow { get; set; }

    private double inLineConductance, outLineConductance;
    private int inFrame = -1, outFrame = -1;
    private double movedLastFrame;
    private double lastDeltaTime = 1.0 / 60.0;

    private readonly FluidPacket chamber = new();
    private double chamberLiters;

    public static bool IsPort(Connection port) => port.Name is InPort or OutPort;

    /// <summary>Call from the device's Update.</summary>
    public void Update(float deltaTime)
    {
        if (!HullSim.IsAuthority) { return; }
        CurrFlow = Microsoft.Xna.Framework.MathHelper.Lerp(CurrFlow, (float)(movedLastFrame / Math.Max(deltaTime, 1e-4f)), Math.Min(1.0f, deltaTime * 4.0f));
        if (CurrFlow < 0.01f) { CurrFlow = 0.0f; }
        movedLastFrame = 0.0;
        lastDeltaTime = Math.Max(deltaTime, 1e-4f);
        // Ports without pipes don't get pressure updates.
        if (inFrame != FluidNetwork.Frame) { InLinePressure = 0.0; inLineConductance = 0.0; }
        if (outFrame != FluidNetwork.Frame) { OutLinePressure = 0.0; outLineConductance = 0.0; }
    }

    private double ChamberCapacity => Conductance * Math.Abs(InLinePressure - OutLinePressure) * lastDeltaTime * ChamberFrames;

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        bool isIn = port.Name == InPort;
        pressure = isIn ? OutLinePressure : InLinePressure;
        conductance = Conductance;
        // Nothing open on the far side means there's nowhere to go.
        double farConductance = isIn ? outLineConductance : inLineConductance;
        return Conductance > 0.0 && (farConductance > 0.0 || chamberLiters > 0.0);
    }

    public void OnNetworkPressure(Connection port, double pressure, double conductance)
    {
        if (port.Name == InPort)
        {
            InLinePressure = pressure;
            inLineConductance = conductance;
            inFrame = FluidNetwork.Frame;
        }
        else if (port.Name == OutPort)
        {
            OutLinePressure = pressure;
            outLineConductance = conductance;
            outFrame = FluidNetwork.Frame;
        }
    }

    public double MaxOutflow(Connection port) => port.Name == OutPort ? chamberLiters : 0.0;

    public double MaxInflow(Connection port)
        => port.Name == InPort ? Math.Max(0.0, ChamberCapacity - chamberLiters) : 0.0;

    public FluidPacket Extract(Connection port, double liters)
    {
        if (chamberLiters <= 0.0) { return new FluidPacket(); }
        double fraction = Math.Min(1.0, liters / chamberLiters);
        FluidPacket taken = chamber.ExtractFraction(fraction);
        double moved = chamberLiters * fraction;
        chamberLiters = chamber.IsEmpty ? 0.0 : chamberLiters - moved;
        movedLastFrame += moved;
        return taken;
    }

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        OnEnter?.Invoke(fluid);
        chamberLiters += liters;
        chamber.Merge(fluid);
    }
}
