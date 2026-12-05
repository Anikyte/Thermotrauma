using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// An inline fan from fluid_in to fluid_out: a wide-open passage that, while running, adds a head pressure to gas
/// flowing through. It moves a lot of gas against little pressure, unlike a pump. Liquid isn't pushed; it passes
/// through freely, as it does when the fan is off. The head scales with the share of gas in what's been coming
/// through, which drifts back up to all gas while nothing flows.
/// </summary>
public partial class FluidFan : Powered, IFluidDevice, IServerSerializable, IClientSerializable
{
    /// <summary>How fast the measured gas share follows what comes through, per second.</summary>
    private const float GasShareRate = 4.0f;

    /// <summary>How fast the gas share drifts back to all gas while nothing comes through, per second.</summary>
    private const float GasShareRecovery = 1.0f;

    private readonly FluidPassage passage = new();

    [Serialize(200.0f, IsPropertySaveable.No, description: "How easily fluid flows through, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    [Serialize(50.0f, IsPropertySaveable.No, description: "Pressure added to gas at full speed, in kPa.")]
    public float MaxHeadPressure { get; set; }

    private float speed;

    [Serialize(0.0f, IsPropertySaveable.Yes, description: "Fan speed, 0-100%."), Editable(0.0f, 100.0f)]
    public float FanSpeed
    {
        get => speed;
        set
        {
            float clamped = MathHelper.Clamp(value, 0.0f, 100.0f);
            if (clamped == speed) { return; }
            speed = clamped;
            sync.MarkDirty();
            RefreshGUI();
        }
    }

    public bool IsRunning { get; private set; }

    /// <summary>Share of the volume coming through that's gas, 0-1.</summary>
    public float GasShare { get; private set; } = 1.0f;

    /// <summary>Pressure the fan is adding right now, Pa.</summary>
    public double Head => passage.Head;

    /// <summary>L/s from fluid_in to fluid_out. Drives sounds and animations.</summary>
    public float CurrFlow => passage.CurrFlow;
    public double InletPressure => passage.InLinePressure;
    public double OutletPressure => passage.OutLinePressure;

    private double gasLiters, totalLiters;

    public FluidFan(Item item, ContentXElement element) : base(item, element)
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

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        FluidNetwork.OnSignal(this, connection);
        if (connection.Name == "set_speed" && HullSim.IsAuthority &&
            float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float newSpeed))
        {
            FanSpeed = newSpeed;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        bool powered = PowerConsumption <= 0.0f || HasPower;
        IsRunning = powered && speed > 0.0f && item.Condition > 0.0f;

        if (HullSim.IsAuthority)
        {
            if (totalLiters > 0.0)
            {
                GasShare = MathHelper.Lerp(GasShare, (float)(gasLiters / totalLiters), Math.Min(1.0f, deltaTime * GasShareRate));
            }
            else
            {
                GasShare = Math.Min(1.0f, GasShare + deltaTime * GasShareRecovery);
            }
            gasLiters = totalLiters = 0.0;
        }

        float voltageFactor = PowerConsumption <= 0.0f ? 1.0f : Math.Min(Voltage, 1.0f);
        float conditionFactor = MathHelper.Lerp(0.5f, 1.0f, item.Condition / item.MaxCondition);
        passage.Head = IsRunning ? MaxHeadPressure * 1000.0 * speed / 100.0f * voltageFactor * conditionFactor * GasShare : 0.0;
        passage.Conductance = FlowConductance * FluidNetwork.PerKilopascal;
        passage.Update(deltaTime);

        if (IsRunning) { ApplyStatusEffects(ActionType.OnActive, deltaTime); }
        UpdateNetworking(deltaTime);
    }

    public override float GetCurrentPowerConsumption(Connection? connection = null)
    {
        if (connection != powerIn) { return 0.0f; }
        currPowerConsumption = PowerConsumption * speed / 100.0f;
        item.GetComponent<Repairable>()?.AdjustPowerConsumption(ref currPowerConsumption);
        return currPowerConsumption;
    }

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = conductance = 0.0;
        return passage.IsPort(port) && passage.TryGetPort(port, out pressure, out conductance);
    }

    public void OnNetworkPressure(Connection port, double pressure, double conductance) => passage.OnNetworkPressure(port, pressure, conductance);
    public void OnNetworkPhases(Connection port, PhaseMask accepted) => passage.OnNetworkPhases(port, accepted);
    public PhaseMask AcceptedPhases(Connection port) => passage.AcceptedPhases(port);
    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases) => passage.MaxOutflow(port, phases);
    public double MaxInflow(Connection port, double targetPressure) => passage.MaxInflow(port);
    public FluidPacket Extract(Connection port, double liters, PhaseMask phases) => passage.Extract(port, liters, phases);

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        double liquid = fluid.Gas.IsEmpty ? liters : Math.Min(liters, fluid.Liquid.TotalLiquidVolume);
        gasLiters += liters - liquid;
        totalLiters += liters;
        passage.Insert(port, fluid, liters);
    }

    private readonly SyncThrottle sync = new();
    private (double Inlet, double Outlet, float Flow, float GasShare) sentReadouts;

    private bool ReadoutsChanged =>
        Math.Abs(InletPressure - sentReadouts.Inlet) > 1000.0 ||
        Math.Abs(OutletPressure - sentReadouts.Outlet) > 1000.0 ||
        Math.Abs(CurrFlow - sentReadouts.Flow) > Math.Max(1.0f, Math.Abs(sentReadouts.Flow) * 0.02f) ||
        Math.Abs(GasShare - sentReadouts.GasShare) > 0.02f;

    private void UpdateNetworking(float deltaTime) => sync.Update(this, deltaTime, ReadoutsChanged);

    partial void RefreshGUI();

    private void WriteReadouts(IWriteMessage msg)
    {
        sentReadouts = (InletPressure, OutletPressure, CurrFlow, GasShare);
        msg.WriteSingle((float)InletPressure);
        msg.WriteSingle((float)OutletPressure);
        msg.WriteSingle(CurrFlow);
        msg.WriteSingle(GasShare);
    }

    private void ReadReadouts(IReadMessage msg)
    {
        clientInlet = msg.ReadSingle();
        clientOutlet = msg.ReadSingle();
        passage.CurrFlow = msg.ReadSingle();
        GasShare = msg.ReadSingle();
    }

    /// <summary>Readouts received from the server; the passage only tracks pressures where the network runs.</summary>
    private double clientInlet, clientOutlet;

    public double DisplayInletPressure => HullSim.IsAuthority ? InletPressure : clientInlet;
    public double DisplayOutletPressure => HullSim.IsAuthority ? OutletPressure : clientOutlet;
}
