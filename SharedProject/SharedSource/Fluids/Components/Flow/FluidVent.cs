using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Opens a pipe network to its surroundings: the hull it's in, or the sea if it's outside. Its port sits at the
/// surroundings' pressure at the vent's height and is always open; put a valve in the line to control it.
/// It works both ways. Its fluid_out port is an intake: it draws the liquid above it, then the hull's gas if it's
/// above the surface. Its fluid_in port is an outlet: whatever arrives goes into the hull, or is lost to the sea.
/// Each vent handles liquid, gas or both: an intake only draws those, and an outlet only lets those through, so the
/// network only feeds it those.
/// Pipes on the same vent port don't meet: each works as if it had a vent of its own, seeing only its line's
/// pressure and the surroundings'.
/// </summary>
public partial class FluidVent : ItemComponent, IFluidDevice, IServerSerializable
{
    [Serialize(2.0f, IsPropertySaveable.No, description: "How easily fluid flows through the vent, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    [Serialize("both", IsPropertySaveable.No, description: "Which phases pass through: liquid, gas or both.")]
    public string Phases
    {
        get => phases switch { PhaseMask.Liquid => "liquid", PhaseMask.Gas => "gas", _ => "both" };
        set => phases = PhaseMasks.Parse(value);
    }

    private PhaseMask phases = PhaseMask.Both;

    /// <summary>Liters per second moving through the vent, averaged. Positive is into the pipe.</summary>
    public float CurrFlow { get; private set; }

    /// <summary>Pressure of the surroundings at the vent, Pa.</summary>
    public double Pressure => FluidEnvironment.PressureAt(item.CurrentHull, Height);

    private double movedLastFrame;

    public FluidVent(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        FluidNetwork.Register(this);
#if CLIENT
        CreateGUI();
#endif
    }

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override void ReceiveSignal(Signal signal, Connection connection) => FluidNetwork.OnSignal(this, connection);

    public override void Update(float deltaTime, Camera cam)
    {
        if (HullSim.IsAuthority)
        {
            CurrFlow = MathHelper.Lerp(CurrFlow, (float)(movedLastFrame / Math.Max(deltaTime, 1e-4f)), Math.Min(1.0f, deltaTime * 4.0f));
            if (Math.Abs(CurrFlow) < 0.01f) { CurrFlow = 0.0f; }
        }
        movedLastFrame = 0.0;
        UpdateNetworking(deltaTime);
    }

    private float Height => item.WorldPosition.Y;

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = Pressure;
        conductance = FlowConductance * FluidNetwork.PerKilopascal;
        return true;
    }

    public PhaseMask AcceptedPhases(Connection port) => phases;

    public bool SeparatesPipes(Connection port) => true;

    public double MaxOutflow(Connection port, double targetPressure, PhaseMask accepted)
        => FluidEnvironment.AvailableVolume(item.CurrentHull, Height, targetPressure, accepted & phases);

    public double MaxInflow(Connection port, double targetPressure)
        => FluidEnvironment.FreeVolume(item.CurrentHull);

    public FluidPacket Extract(Connection port, double liters, PhaseMask accepted)
    {
        movedLastFrame += liters;
        return FluidEnvironment.Take(item.CurrentHull, Height, liters, accepted & phases);
    }

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        movedLastFrame -= liters;
        FluidEnvironment.Add(item.CurrentHull, fluid);
    }

    private readonly SyncThrottle sync = new();
    private float sentFlow;

    private bool ReadoutsChanged => Math.Abs(CurrFlow - sentFlow) > Math.Max(1.0f, Math.Abs(sentFlow) * 0.02f);

    private void UpdateNetworking(float deltaTime) => sync.Update(this, deltaTime, ReadoutsChanged);

    private void WriteState(IWriteMessage msg)
    {
        sentFlow = CurrFlow;
        msg.WriteSingle(CurrFlow);
    }
}
