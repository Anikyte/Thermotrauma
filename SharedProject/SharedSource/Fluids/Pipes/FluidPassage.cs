using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// A one-way pass-through from an inlet port to an outlet port, used by inline devices like valves and heaters.
/// Each port sits at the pressure of the network on the other side, with a set conductance, so fluid flows through
/// while the inlet side is higher. Fluid passes through a small chamber, since the two sides settle separately.
/// It only takes in the phases something downstream accepts.
/// </summary>
public sealed class FluidPassage
{
    public const string DefaultInPort = "fluid_in";
    public const string DefaultOutPort = "fluid_out";

    /// <summary>The chamber holds this many frames of flow, so it never limits throughput.</summary>
    private const double ChamberFrames = 2.0;

    public readonly string InPort, OutPort;

    /// <summary>
    /// If set, fluid that enters is held until <see cref="Release"/> before it can leave, so the device can work on
    /// everything that came in during a frame at once.
    /// </summary>
    public readonly bool Holds;

    public FluidPassage(string inPort = DefaultInPort, string outPort = DefaultOutPort, bool holds = false)
    {
        InPort = inPort;
        OutPort = outPort;
        Holds = holds;
    }

    /// <summary>Called on fluid as it enters the chamber, before it's stored.</summary>
    public Action<FluidPacket>? OnEnter;

    /// <summary>L/s per Pa through the passage. Zero closes it.</summary>
    public double Conductance;

    /// <summary>
    /// Highest pressure the outlet delivers at, Pa. The outlet normally sits at the inlet line's pressure; capping it
    /// makes a pressure regulator, since flow stops once the line beyond reaches it.
    /// </summary>
    public double MaxOutletPressure = double.PositiveInfinity;

    /// <summary>
    /// Pressure added from inlet to outlet, Pa, like a fan. The inlet pulls at the outlet line's pressure less this,
    /// and the outlet pushes at the inlet line's pressure plus this.
    /// </summary>
    public double Head;

    /// <summary>Pressure of the network on each side, not counting this device, Pa.</summary>
    public double InLinePressure { get; private set; }
    public double OutLinePressure { get; private set; }

    /// <summary>Liters per second moving from inlet to outlet, averaged.</summary>
    public float CurrFlow { get; set; }

    private double inLineConductance, outLineConductance;
    private int inFrame = -1, outFrame = -1, phasesFrame = -1;
    private PhaseMask downstreamPhases = PhaseMask.Both;
    private double movedLastFrame;
    private double lastDeltaTime = 1.0 / 60.0;

    private readonly FluidChamber chamber = new();
    private readonly FluidChamber held = new();

    /// <summary>Fluid that's come in and is waiting for <see cref="Release"/>. Only used if <see cref="Holds"/>.</summary>
    public FluidPacket Held => held.Contents;

    /// <summary>Lets held fluid leave.</summary>
    public void Release() => held.MoveTo(chamber);

    public bool IsPort(Connection port) => port.Name == InPort || port.Name == OutPort;

    /// <summary>Call from the device's Update.</summary>
    public void Update(float deltaTime)
    {
        if (!HullSim.IsAuthority) { return; }
        CurrFlow = Microsoft.Xna.Framework.MathHelper.Lerp(CurrFlow, (float)(movedLastFrame / Math.Max(deltaTime, 1e-4f)), Math.Min(1.0f, deltaTime * 4.0f));
        if (CurrFlow < 0.01f) { CurrFlow = 0.0f; }
        movedLastFrame = 0.0;
        lastDeltaTime = Math.Max(deltaTime, 1e-4f);
        // Ports without pipes don't get updates.
        if (inFrame != FluidNetwork.Frame) { InLinePressure = 0.0; inLineConductance = 0.0; }
        if (outFrame != FluidNetwork.Frame) { OutLinePressure = 0.0; outLineConductance = 0.0; }
        if (phasesFrame != FluidNetwork.Frame) { downstreamPhases = PhaseMask.Both; }
    }

    /// <summary>Pressure the outlet pushes at, Pa: the inlet line's plus the head, capped at <see cref="MaxOutletPressure"/>.</summary>
    private double OutletPortPressure => Math.Min(InLinePressure + Head, MaxOutletPressure);

    /// <summary>
    /// Liters the chamber takes: a couple of frames of what the outlet can deliver. Sized by the outlet, not the
    /// inlet, so nothing comes in faster than it can leave; a capped outlet at its limit takes nothing more.
    /// </summary>
    private double ChamberCapacity
        => Conductance * Math.Max(0.0, OutletPortPressure - OutLinePressure) * lastDeltaTime * (ChamberFrames + (Holds ? 1.0 : 0.0));

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        bool isIn = port.Name == InPort;
        pressure = isIn ? Math.Max(0.0, OutLinePressure - Head) : OutletPortPressure;
        conductance = Conductance;
        // Nothing open on the far side means there's nowhere to go.
        double farConductance = isIn ? outLineConductance : inLineConductance;
        return Conductance > 0.0 && (farConductance > 0.0 || !chamber.IsEmpty || !held.IsEmpty);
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

    public void OnNetworkPhases(Connection port, PhaseMask accepted)
    {
        if (port.Name != OutPort) { return; }
        downstreamPhases = accepted;
        phasesFrame = FluidNetwork.Frame;
    }

    public PhaseMask AcceptedPhases(Connection port) => port.Name == InPort ? downstreamPhases : PhaseMask.None;

    public double MaxOutflow(Connection port, PhaseMask phases) => port.Name == OutPort ? chamber.Available(phases) : 0.0;

    public double MaxInflow(Connection port)
        => port.Name == InPort ? Math.Max(0.0, ChamberCapacity - chamber.Liters - held.Liters) : 0.0;

    public FluidPacket Extract(Connection port, double liters, PhaseMask phases)
    {
        var (taken, moved) = chamber.Extract(liters, phases);
        movedLastFrame += moved;
        return taken;
    }

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        OnEnter?.Invoke(fluid);
        (Holds ? held : chamber).Insert(fluid, liters);
    }
}
