using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// An electric heater with no pipes: heats the room it's in (its gas, or its liquid if submerged) up to a target
/// temperature. Power draw follows the heat actually needed, up to PowerConsumption (kW), which is also its heating
/// power. set_temperature sets the target, set_state turns it on or off, temperature_out sends the room's
/// temperature. Its light glows while it heats.
/// </summary>
public partial class RoomHeater : Powered, IServerSerializable, IClientSerializable
{
    [Serialize(400.0f, IsPropertySaveable.No, description: "Highest target temperature, K.")]
    public float MaxTemperature { get; set; }

    private float targetTemperature;

    [Serialize(293.0f, IsPropertySaveable.Yes, description: "Temperature the room is heated to, K."), Editable]
    public float TargetTemperature
    {
        get => targetTemperature;
        set
        {
            float clamped = MathHelper.Clamp(value, 0.0f, MaxTemperature > 0.0f ? MaxTemperature : float.MaxValue);
            if (clamped == targetTemperature) { return; }
            targetTemperature = clamped;
            sync.MarkDirty();
            RefreshGUI();
        }
    }

    private bool isOn = true;

    [Serialize(true, IsPropertySaveable.Yes, description: "Whether the heater is switched on."), Editable]
    public bool IsOn
    {
        get => isOn;
        set
        {
            if (value == isOn) { return; }
            isOn = value;
            sync.MarkDirty();
            RefreshGUI();
        }
    }

    /// <summary>Heat put into the room, kW, averaged.</summary>
    public float HeatingPower { get; private set; }

    /// <summary>Temperature of the pool it heats, K.</summary>
    public float RoomTemperature { get; private set; } = FluidNetwork.AmbientTemperature;

    public bool IsRunning { get; private set; }

    /// <summary>Heat the room needs to reach the target, kW, averaged. Sets the power draw.</summary>
    private float demand;

    private LightComponent? light;

    public RoomHeater(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
#if CLIENT
        CreateGUI();
#endif
    }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        light = item.GetComponent<LightComponent>();
        TargetTemperature = targetTemperature;
        RefreshGUI();
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (!HullSim.IsAuthority) { return; }
        switch (connection.Name)
        {
            case "set_temperature":
                if (float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float newTarget)) { TargetTemperature = newTarget; }
                break;
            case "set_state":
                IsOn = signal.value != "0";
                break;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        bool powered = PowerConsumption <= 0.0f || HasPower;
        IsRunning = isOn && powered && item.Condition > 0.0f;

        var pool = FluidEnvironment.SurroundingPool(item.CurrentHull, item.WorldPosition.Y);
        if (pool is var (room, phase)) { RoomTemperature = room.TemperatureOf(phase); }

        if (HullSim.IsAuthority)
        {
            double used = 0.0, needed = 0.0;
            if (pool is var (heated, heatedPhase) && isOn && RoomTemperature < targetTemperature)
            {
                needed = heated.HeatCapacityOf(heatedPhase) * (targetTemperature - RoomTemperature);
                if (IsRunning)
                {
                    float voltageFactor = PowerConsumption <= 0.0f ? 1.0f : Math.Min(Voltage, 1.0f);
                    float conditionFactor = MathHelper.Lerp(0.5f, 1.0f, item.Condition / item.MaxCondition);
                    used = Math.Min(needed, PowerConsumption * 1000.0 * voltageFactor * conditionFactor * deltaTime);
                    heated.AddHeat(heatedPhase, used);
                }
            }
            float dt = Math.Max(deltaTime, 1e-4f), blend = Math.Min(1.0f, deltaTime * 4.0f);
            HeatingPower = MathHelper.Lerp(HeatingPower, (float)(used / dt / 1000.0), blend);
            demand = MathHelper.Lerp(demand, (float)(needed / dt / 1000.0), blend);
            if (HeatingPower < 0.01f) { HeatingPower = 0.0f; }
            if (demand < 0.01f) { demand = 0.0f; }
        }

        if (light != null)
        {
            // A gap between switching on and off, so it doesn't flicker while holding temperature.
            float threshold = Math.Max(0.01f, PowerConsumption * (light.IsOn ? 0.01f : 0.03f));
            bool glowing = HeatingPower > threshold;
            if (light.IsOn != glowing) { light.IsOn = glowing; }
        }

        item.SendSignal(RoomTemperature.ToString("0.##", CultureInfo.InvariantCulture), "temperature_out");
        UpdateNetworking(deltaTime);
    }

    public override float GetCurrentPowerConsumption(Connection? connection = null)
    {
        if (connection != powerIn || !isOn) { return 0.0f; }
        // Draw what the room needs, plus a little to stay ready.
        currPowerConsumption = Math.Min(PowerConsumption, Math.Max(demand, PowerConsumption * 0.02f));
        item.GetComponent<Repairable>()?.AdjustPowerConsumption(ref currPowerConsumption);
        return currPowerConsumption;
    }

    private readonly SyncThrottle sync = new();
    private float sentPower;

    private bool ReadoutsChanged => Math.Abs(HeatingPower - sentPower) > Math.Max(0.5f, PowerConsumption * 0.02f);

    private void UpdateNetworking(float deltaTime) => sync.Update(this, deltaTime, ReadoutsChanged);

    partial void RefreshGUI();

    private void WriteState(IWriteMessage msg)
    {
        sentPower = HeatingPower;
        msg.WriteBoolean(isOn);
        msg.WriteSingle(targetTemperature);
        msg.WriteSingle(HeatingPower);
    }

    private void ReadState(IReadMessage msg)
    {
        IsOn = msg.ReadBoolean();
        TargetTemperature = msg.ReadSingle();
        HeatingPower = msg.ReadSingle();
    }
}
