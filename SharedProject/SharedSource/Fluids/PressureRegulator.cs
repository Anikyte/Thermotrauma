using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// A pressure-reducing valve from fluid_in to fluid_out. It lets fluid through until the line beyond reaches the set
/// pressure, slowing as it gets close, and never lets it flow backwards. If the inlet is below the set pressure it
/// just passes fluid through. set_pressure sets the pressure in kPa; pressure_out sends the outlet line's, in kPa.
/// </summary>
public partial class PressureRegulator : ItemComponent, IFluidDevice, IServerSerializable, IClientSerializable
{
    private readonly FluidPassage passage = new();

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily fluid flows through, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    [Serialize(10000.0f, IsPropertySaveable.No, description: "Highest pressure it can be set to, in kPa.")]
    public float MaxSetPressure { get; set; }

    private float setPressure;

    [Serialize(101.3f, IsPropertySaveable.Yes, description: "Pressure it holds the outlet line at, in kPa."), Editable]
    public float SetPressure
    {
        get => setPressure;
        set
        {
            float clamped = MathHelper.Clamp(value, 0.0f, MaxSetPressure > 0.0f ? MaxSetPressure : float.MaxValue);
            if (clamped == setPressure) { return; }
            setPressure = clamped;
            settingsDirty = true;
            RefreshGUI();
        }
    }

    /// <summary>L/s from fluid_in to fluid_out.</summary>
    public float CurrFlow => passage.CurrFlow;
    public double InletPressure => passage.InLinePressure;
    public double OutletPressure => passage.OutLinePressure;

    public PressureRegulator(Item item, ContentXElement element) : base(item, element)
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
        // Re-clamp now that MaxSetPressure is known.
        SetPressure = setPressure;
        RefreshGUI();
    }

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        FluidNetwork.OnSignal(this, connection);
        if (connection.Name == "set_pressure" && HullSim.IsAuthority &&
            float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float newPressure))
        {
            SetPressure = newPressure;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        passage.Conductance = FlowConductance * FluidNetwork.PerKilopascal;
        passage.MaxOutletPressure = setPressure * 1000.0;
        passage.Update(deltaTime);
        item.SendSignal((DisplayOutletPressure / 1000.0).ToString("0.#", CultureInfo.InvariantCulture), "pressure_out");
        UpdateNetworking(deltaTime);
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
    public void Insert(Connection port, FluidPacket fluid, double liters) => passage.Insert(port, fluid, liters);

    private const float SyncInterval = 0.25f;
    private bool settingsDirty;
    private float syncTimer;
    private (double Inlet, double Outlet, float Flow) sentReadouts;

    private void UpdateNetworking(float deltaTime)
    {
        syncTimer -= deltaTime;
#if SERVER
        if (Math.Abs(InletPressure - sentReadouts.Inlet) > 1000.0 ||
            Math.Abs(OutletPressure - sentReadouts.Outlet) > 1000.0 ||
            Math.Abs(CurrFlow - sentReadouts.Flow) > Math.Max(1.0f, Math.Abs(sentReadouts.Flow) * 0.02f))
        {
            settingsDirty = true;
        }
#endif
        if (!settingsDirty || syncTimer > 0.0f) { return; }
        settingsDirty = false;
        syncTimer = SyncInterval;
#if SERVER
        item.CreateServerEvent(this);
#endif
    }

    partial void RefreshGUI();

    private void WriteReadouts(IWriteMessage msg)
    {
        sentReadouts = (InletPressure, OutletPressure, CurrFlow);
        msg.WriteSingle((float)InletPressure);
        msg.WriteSingle((float)OutletPressure);
        msg.WriteSingle(CurrFlow);
    }

    private void ReadReadouts(IReadMessage msg)
    {
        clientInlet = msg.ReadSingle();
        clientOutlet = msg.ReadSingle();
        passage.CurrFlow = msg.ReadSingle();
    }

    /// <summary>Readouts received from the server; the passage only tracks pressures where the network runs.</summary>
    private double clientInlet, clientOutlet;

    public double DisplayInletPressure => HullSim.IsAuthority ? InletPressure : clientInlet;
    public double DisplayOutletPressure => HullSim.IsAuthority ? OutletPressure : clientOutlet;
}
