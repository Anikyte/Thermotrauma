using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>An inline valve between two pipe networks. How far open it is scales how easily fluid flows through.</summary>
public partial class FluidValve : ItemComponent, IFluidDevice, IServerSerializable, IClientSerializable
{
    private readonly FluidPassage passage = new();

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily fluid flows through the fully open valve, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    [Serialize(false, IsPropertySaveable.No, description: "Only lets fluid flow from fluid_in to fluid_out (a check valve).")]
    public bool OneWay
    {
        get => passage.OneWay;
        set => passage.OneWay = value;
    }

    private float opening = 100.0f;

    [Serialize(100.0f, IsPropertySaveable.Yes, description: "How far open the valve is, 0-100%."), Editable(0.0f, 100.0f)]
    public float Opening
    {
        get => opening;
        set
        {
            float clamped = MathHelper.Clamp(value, 0.0f, 100.0f);
            if (clamped == opening) { return; }
            opening = clamped;
            settingsDirty = true;
            RefreshGUI();
        }
    }

    /// <summary>L/s from fluid_in to fluid_out. Negative is backwards.</summary>
    public float CurrFlow => passage.CurrFlow;
    public double InletPressure => passage.InLinePressure;
    public double OutletPressure => passage.OutLinePressure;

    public FluidValve(Item item, ContentXElement element) : base(item, element)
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
        switch (connection.Name)
        {
            case "set_flow":
                if (float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float newOpening)) { Opening = newOpening; }
                break;
            case "toggle":
                if (signal.value != "0") { Opening = opening > 0.0f ? 0.0f : 100.0f; }
                break;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        passage.Conductance = FlowConductance * FluidNetwork.PerKilopascal * opening / 100.0;
        passage.Update(deltaTime);
        UpdateNetworking(deltaTime);
    }

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = conductance = 0.0;
        return FluidPassage.IsPort(port) && passage.TryGetPort(port, out pressure, out conductance);
    }

    public void OnNetworkPressure(Connection port, double pressure, double conductance) => passage.OnNetworkPressure(port, pressure, conductance);
    public double MaxOutflow(Connection port, double targetPressure) => passage.MaxOutflow(port);
    public double MaxInflow(Connection port, double targetPressure) => passage.MaxInflow(port);
    public FluidMixture Extract(Connection port, double liters) => passage.Extract(port, liters);
    public void Insert(Connection port, FluidMixture fluid) => passage.Insert(port, fluid);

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
