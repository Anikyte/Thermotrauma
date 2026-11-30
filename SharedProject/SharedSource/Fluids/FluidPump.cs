using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Draws fluid in through fluid_in and pushes it out of fluid_out at the inlet pressure plus a set head pressure.
/// Speed caps the flow. It never touches the hull: inlets and outlets do that.
/// Fluid passes through a small internal chamber, since the inlet and outlet are on separate pipe networks.
/// It's a displacement pump: it moves a volume per second, so on gas it acts as a compressor.
/// </summary>
public partial class FluidPump : Powered, IFluidDevice, IServerSerializable, IClientSerializable
{
    public const string InPort = "fluid_in";
    public const string OutPort = "fluid_out";

    /// <summary>The pump itself is not the bottleneck: its speed and the devices it's connected to are.</summary>
    private const double PortConductance = 1000.0 * FluidNetwork.PerKilopascal;

    /// <summary>The internal chamber holds this many seconds of flow at full speed.</summary>
    private const double ChamberSeconds = 0.1;

    /// <summary>Share of full power drawn at zero head; the rest scales with head.</summary>
    private const float IdlePowerFraction = 0.2f;

    private float speed;
    private float headPressure;

    [Serialize(0.0f, IsPropertySaveable.Yes, description: "Pumping speed, 0-100%."), Editable(0.0f, 100.0f)]
    public float Speed
    {
        get => speed;
        set
        {
            float clamped = MathHelper.Clamp(value, 0.0f, 100.0f);
            if (clamped == speed) { return; }
            speed = clamped;
            OnSettingsChanged();
        }
    }

    [Serialize(500.0f, IsPropertySaveable.Yes, description: "Pressure added to the inlet pressure, in kPa."), Editable]
    public float HeadPressure
    {
        get => headPressure;
        set
        {
            float clamped = MathHelper.Clamp(value, 0.0f, MaxHeadPressure > 0.0f ? MaxHeadPressure : float.MaxValue);
            if (clamped == headPressure) { return; }
            headPressure = clamped;
            OnSettingsChanged();
        }
    }

    [Serialize(6000.0f, IsPropertySaveable.No, description: "Highest head pressure the pump can be set to, in kPa.")]
    public float MaxHeadPressure { get; set; }

    [Serialize(500.0f, IsPropertySaveable.No, description: "Flow at full speed, in L/s.")]
    public float MaxFlow { get; set; }

    /// <summary>Liters per second actually moved, averaged. Drives sounds and animations.</summary>
    public float CurrFlow { get; private set; }

    /// <summary>
    /// Pressure at the inlet, Pa: what the inlet's network pushes with, minus the drop needed to drive the
    /// current flow through it.
    /// </summary>
    public double InletPressure { get; private set; }

    /// <summary>Pressure of the outlet's network, not counting this pump, Pa.</summary>
    public double OutletLinePressure { get; private set; }

    /// <summary>Pressure the pump delivers at, Pa.</summary>
    public double DischargePressure => InletPressure + HeadPressure * 1000.0;

    /// <summary>Pressure at the outlet, Pa. If the line beyond is higher than the pump can deliver, the outlet's check valve holds it.</summary>
    public double OutletPressure => IsRunning ? Math.Max(DischargePressure, OutletLinePressure) : OutletLinePressure;

    public bool IsRunning { get; private set; }

    private readonly FluidChamber chamber = new();
    private double ChamberCapacity => MaxFlow * ChamberSeconds;
    /// <summary>What the outlet's network accepts; the inlet only draws that.</summary>
    private PhaseMask downstreamPhases = PhaseMask.Both;
    private int phasesFrame = -1;

    /// <summary>Liters the inlet may still take this frame.</summary>
    private double inletAllowance;
    private int allowanceFrame = -1;
    private double movedLastFrame;
    private double inflowThisFrame;
    private float lastDeltaTime = 1.0f / 60.0f;
    private int inletPressureFrame = -1, outletPressureFrame = -1;

    public FluidPump(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        FluidNetwork.Register(this);
#if CLIENT
        CreateGUI();
#endif
    }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        // Re-clamp now that MaxHeadPressure is known.
        HeadPressure = headPressure;
        RefreshGUI();
    }

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        UpdateNetworking(deltaTime);

        bool powered = PowerConsumption <= 0.0f || HasPower;
        IsRunning = powered && speed > 0.0f && item.Condition > 0.0f;

        if (HullSim.IsAuthority)
        {
            // Smooth the measured flow over a fraction of a second.
            CurrFlow = MathHelper.Lerp(CurrFlow, (float)(movedLastFrame / Math.Max(deltaTime, 1e-4f)), Math.Min(1.0f, deltaTime * 4.0f));
            if (CurrFlow < 0.01f) { CurrFlow = 0.0f; }
            // Ports without pipes don't get pressure updates.
            if (inletPressureFrame != FluidNetwork.Frame) { InletPressure = 0.0; }
            if (outletPressureFrame != FluidNetwork.Frame) { OutletLinePressure = 0.0; }
            if (phasesFrame != FluidNetwork.Frame) { downstreamPhases = PhaseMask.Both; }
        }
        movedLastFrame = 0.0;
        inflowThisFrame = 0.0;
        lastDeltaTime = Math.Max(deltaTime, 1e-4f);

        if (!IsRunning)
        {
            inletAllowance = 0.0;
            return;
        }

        float voltageFactor = PowerConsumption <= 0.0f ? 1.0f : Math.Min(Voltage, 1.0f);
        float conditionFactor = MathHelper.Lerp(0.5f, 1.0f, item.Condition / item.MaxCondition);
        inletAllowance = MaxFlow * speed / 100.0f * voltageFactor * conditionFactor * deltaTime;
        // The network settles at the end of this frame's update, after Frame is incremented.
        allowanceFrame = FluidNetwork.Frame + 1;

        ApplyStatusEffects(ActionType.OnActive, deltaTime);
    }

    public override float GetCurrentPowerConsumption(Connection? connection = null)
    {
        if (connection != powerIn) { return 0.0f; }
        float headFraction = MaxHeadPressure > 0.0f ? headPressure / MaxHeadPressure : 1.0f;
        currPowerConsumption = PowerConsumption * speed / 100.0f * (IdlePowerFraction + (1.0f - IdlePowerFraction) * headFraction);
        item.GetComponent<Repairable>()?.AdjustPowerConsumption(ref currPowerConsumption);
        return currPowerConsumption;
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        FluidNetwork.OnSignal(this, connection);
        switch (connection.Name)
        {
            case "set_speed" when HullSim.IsAuthority:
                if (float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float newSpeed)) { Speed = newSpeed; }
                break;
            case "set_head" when HullSim.IsAuthority:
                if (float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float newHead)) { HeadPressure = newHead; }
                break;
        }
    }

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        conductance = PortConductance;
        if (port.Name == InPort)
        {
            // Suction: the inlet pulls as hard as anything can push liquid into it.
            pressure = 0.0;
            return IsRunning;
        }
        if (port.Name == OutPort)
        {
            pressure = DischargePressure;
            return IsRunning && !chamber.IsEmpty;
        }
        pressure = 0.0;
        return false;
    }

    public void OnNetworkPressure(Connection port, double pressure, double conductance)
    {
        if (port.Name == InPort)
        {
            // Flowing through the rest of the network at conductance g takes a pressure drop of flow / g.
            double drop = conductance > 0.0 ? inflowThisFrame / lastDeltaTime / conductance : 0.0;
            InletPressure = Math.Max(0.0, pressure - drop);
            inletPressureFrame = FluidNetwork.Frame;
        }
        else if (port.Name == OutPort)
        {
            OutletLinePressure = pressure;
            outletPressureFrame = FluidNetwork.Frame;
        }
    }

    public void OnNetworkPhases(Connection port, PhaseMask accepted)
    {
        if (port.Name != OutPort) { return; }
        downstreamPhases = accepted;
        phasesFrame = FluidNetwork.Frame;
    }

    public PhaseMask AcceptedPhases(Connection port) => port.Name == InPort ? downstreamPhases : PhaseMask.None;

    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases)
        => port.Name == OutPort && IsRunning ? chamber.Available(phases) : 0.0;

    public double MaxInflow(Connection port, double targetPressure)
    {
        if (port.Name != InPort || !IsRunning || allowanceFrame != FluidNetwork.Frame) { return 0.0; }
        return Math.Max(0.0, Math.Min(inletAllowance, ChamberCapacity - chamber.Liters));
    }

    public FluidPacket Extract(Connection port, double liters, PhaseMask phases)
    {
        var (taken, moved) = chamber.Extract(liters, phases);
        movedLastFrame += moved;
        return taken;
    }

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        Compress(fluid);
        inletAllowance -= liters;
        inflowThisFrame += liters;
        chamber.Insert(fluid, liters);
    }

    /// <summary>Lowest inlet pressure used for the compression ratio, Pa, so pumping from near vacuum stays finite.</summary>
    private const double MinCompressionInletPressure = 1000.0;

    /// <summary>Highest compression ratio heated for in one pass.</summary>
    private const double MaxCompressionRatio = 1000.0;

    /// <summary>
    /// The work of raising the fluid from inlet to outlet pressure ends up as heat in it: gas is compressed
    /// adiabatically (T·r^((γ-1)/γ)), liquid takes ΔP·V.
    /// </summary>
    private void Compress(FluidPacket fluid)
    {
        double inlet = Math.Max(InletPressure, MinCompressionInletPressure);
        double outlet = Math.Max(DischargePressure, inlet);

        if (!fluid.Gas.IsEmpty)
        {
            double cp = fluid.Gas.HeatCapacity, cv = fluid.Gas.IsochoricHeatCapacity;
            if (cp > 0.0 && cv > 0.0)
            {
                double gamma = cp / cv;
                double ratio = Math.Min(outlet / inlet, MaxCompressionRatio);
                fluid.Gas.Temperature *= (float)Math.Pow(ratio, (gamma - 1.0) / gamma);
            }
        }
        if (!fluid.Liquid.IsEmpty)
        {
            double capacity = fluid.Liquid.HeatCapacity;
            if (capacity > 0.0)
            {
                fluid.Liquid.Temperature += (float)((outlet - inlet) * fluid.Liquid.TotalLiquidVolume / 1000.0 / capacity);
            }
        }
    }

    private const float SyncInterval = 0.25f;
    private bool settingsDirty;
    private float syncTimer;

    private void OnSettingsChanged()
    {
        settingsDirty = true;
        RefreshGUI();
    }

    /// <summary>Readouts as last sent to clients, to tell when they've changed enough to resend.</summary>
    private (double Inlet, double Outlet, float Flow) sentReadouts;

    private bool ReadoutsChanged =>
        Math.Abs(InletPressure - sentReadouts.Inlet) > 1000.0 ||
        Math.Abs(OutletLinePressure - sentReadouts.Outlet) > 1000.0 ||
        Math.Abs(CurrFlow - sentReadouts.Flow) > Math.Max(1.0f, MaxFlow * 0.01f);

    private void UpdateNetworking(float deltaTime)
    {
        syncTimer -= deltaTime;
#if SERVER
        if (ReadoutsChanged) { settingsDirty = true; }
#endif
        if (!settingsDirty || syncTimer > 0.0f) { return; }
        settingsDirty = false;
        syncTimer = SyncInterval;
#if SERVER
        item.CreateServerEvent(this);
#endif
    }

    partial void RefreshGUI();

    private void WriteSettings(IWriteMessage msg)
    {
        msg.WriteSingle(speed);
        msg.WriteSingle(headPressure);
    }

    private void WriteReadouts(IWriteMessage msg)
    {
        sentReadouts = (InletPressure, OutletLinePressure, CurrFlow);
        msg.WriteSingle((float)InletPressure);
        msg.WriteSingle((float)OutletLinePressure);
        msg.WriteSingle(CurrFlow);
    }

    private void ReadReadouts(IReadMessage msg)
    {
        InletPressure = msg.ReadSingle();
        OutletLinePressure = msg.ReadSingle();
        CurrFlow = msg.ReadSingle();
    }

    private void ReadSettings(IReadMessage msg)
    {
        Speed = msg.ReadSingle();
        HeadPressure = msg.ReadSingle();
    }
}
