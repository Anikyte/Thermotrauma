using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Heats fluid flowing from fluid_in to fluid_out up to a target temperature. Power draw follows the heat actually
/// needed, up to PowerConsumption (kW), which is also its heating power. Fluid passes through even when unpowered.
/// </summary>
public partial class FluidHeater : Powered, IFluidDevice, IServerSerializable, IClientSerializable
{
    private readonly FluidPassage passage = new();

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily fluid flows through, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    [Serialize(600.0f, IsPropertySaveable.No, description: "Highest target temperature, K.")]
    public float MaxTemperature { get; set; }

    private float targetTemperature;

    [Serialize(300.0f, IsPropertySaveable.Yes, description: "Temperature the fluid is heated to, K."), Editable]
    public float TargetTemperature
    {
        get => targetTemperature;
        set
        {
            float clamped = MathHelper.Clamp(value, 0.0f, MaxTemperature > 0.0f ? MaxTemperature : float.MaxValue);
            if (clamped == targetTemperature) { return; }
            targetTemperature = clamped;
            settingsDirty = true;
            RefreshGUI();
        }
    }

    public float CurrFlow => passage.CurrFlow;

    /// <summary>Temperature of the fluid leaving the heater, K.</summary>
    public float OutletTemperature { get; private set; }

    /// <summary>Heat put into the fluid, kW, averaged.</summary>
    public float HeatingPower { get; private set; }

    public bool IsRunning { get; private set; }

    /// <summary>Joules that may still be used this frame.</summary>
    private double energyBudget;
    private double energyUsed, energyNeeded;
    private float lastDeltaTime = 1.0f / 60.0f;
    /// <summary>Heat the passing fluid would need for full heating, kW, averaged. Sets the power draw.</summary>
    private float demand;

    public FluidHeater(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        passage.OnEnter = Heat;
        FluidNetwork.Register(this);
#if CLIENT
        CreateGUI();
#endif
    }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        TargetTemperature = targetTemperature;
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
        if (connection.Name == "set_temperature" && HullSim.IsAuthority &&
            float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float newTarget))
        {
            TargetTemperature = newTarget;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        passage.Conductance = FlowConductance * FluidNetwork.PerKilopascal;
        passage.Update(deltaTime);

        if (HullSim.IsAuthority)
        {
            float blend = Math.Min(1.0f, deltaTime * 4.0f);
            HeatingPower = MathHelper.Lerp(HeatingPower, (float)(energyUsed / lastDeltaTime / 1000.0), blend);
            demand = MathHelper.Lerp(demand, (float)(energyNeeded / lastDeltaTime / 1000.0), blend);
            if (HeatingPower < 0.01f) { HeatingPower = 0.0f; }
            if (demand < 0.01f) { demand = 0.0f; }
        }
        energyUsed = energyNeeded = 0.0;
        lastDeltaTime = Math.Max(deltaTime, 1e-4f);

        bool powered = PowerConsumption <= 0.0f || HasPower;
        IsRunning = powered && item.Condition > 0.0f;
        float voltageFactor = PowerConsumption <= 0.0f ? 1.0f : Math.Min(Voltage, 1.0f);
        energyBudget = IsRunning ? PowerConsumption * 1000.0 * voltageFactor * deltaTime : 0.0;

        UpdateNetworking(deltaTime);
    }

    private void Heat(FluidPacket fluid)
    {
        double capacity = fluid.HeatCapacity;
        float temperature = fluid.Temperature;
        if (capacity > 0.0 && temperature < targetTemperature)
        {
            double needed = capacity * (targetTemperature - temperature);
            double used = Math.Min(needed, energyBudget);
            energyNeeded += needed;
            energyUsed += used;
            energyBudget -= used;
            temperature += (float)(used / capacity);
        }
        fluid.Temperature = temperature;
        OutletTemperature = temperature;
    }

    public override float GetCurrentPowerConsumption(Connection? connection = null)
    {
        if (connection != powerIn) { return 0.0f; }
        // Draw what the passing fluid needs, plus a little to stay ready.
        currPowerConsumption = Math.Min(PowerConsumption, Math.Max(demand, PowerConsumption * 0.02f));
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
    public void Insert(Connection port, FluidPacket fluid, double liters) => passage.Insert(port, fluid, liters);

    private const float SyncInterval = 0.25f;
    private bool settingsDirty;
    private float syncTimer;
    private (float Flow, float Temperature, float Power) sentReadouts;

    private void UpdateNetworking(float deltaTime)
    {
        syncTimer -= deltaTime;
#if SERVER
        if (Math.Abs(CurrFlow - sentReadouts.Flow) > Math.Max(1.0f, Math.Abs(sentReadouts.Flow) * 0.02f) ||
            Math.Abs(OutletTemperature - sentReadouts.Temperature) > 0.5f ||
            Math.Abs(HeatingPower - sentReadouts.Power) > Math.Max(1.0f, PowerConsumption * 0.01f))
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
        sentReadouts = (CurrFlow, OutletTemperature, HeatingPower);
        msg.WriteSingle(CurrFlow);
        msg.WriteSingle(OutletTemperature);
        msg.WriteSingle(HeatingPower);
    }

    private void ReadReadouts(IReadMessage msg)
    {
        passage.CurrFlow = msg.ReadSingle();
        OutletTemperature = msg.ReadSingle();
        HeatingPower = msg.ReadSingle();
    }
}
