using System.Globalization;
using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Splits water into oxygen and hydrogen (2 H₂O → 2 H₂ + O₂). Water comes in through fluid_water_in into a small
/// reservoir; any other liquid that comes in is spilled into the room. Each gas collects in its own buffer and leaves
/// through its own port: fluid_oxygen_out and fluid_hydrogen_out. Splitting stops while a buffer is at the output
/// pressure, and power draw follows how much water is actually being split. The products leave at the water's
/// temperature.
/// </summary>
public partial class Electrolyser : Powered, IFluidDevice, IServerSerializable
{
    public const string WaterPort = "fluid_water_in";
    public const string OxygenPort = "fluid_oxygen_out";
    public const string HydrogenPort = "fluid_hydrogen_out";

    /// <summary>A fixed-volume gas buffer behind an outlet.</summary>
    private sealed class Buffer : FluidVessel
    {
        public Electrolyser? Owner;
        public override double VolumeLiters => Owner?.BufferVolume ?? 0.0;
        protected override void OnChanged()
        {
            if (Owner != null) { Owner.contentsDirty = true; }
        }
    }

    [Serialize(286000.0f, IsPropertySaveable.No, description: "Electrical energy needed to split one mole of water, J.")]
    public float ReactionEnergy { get; set; }

    [Serialize(3000.0f, IsPropertySaveable.No, description: "Pressure the gases are delivered at, kPa. Splitting stops while a buffer is at it.")]
    public float OutputPressure { get; set; }

    [Serialize(20.0f, IsPropertySaveable.No, description: "Volume of each gas buffer, L.")]
    public float BufferVolume { get; set; }

    [Serialize(50.0f, IsPropertySaveable.No, description: "Volume of the water reservoir, L.")]
    public float WaterCapacity { get; set; }

    [Serialize(10.0f, IsPropertySaveable.No, description: "How easily water flows in, in L/s per kPa of pressure difference.")]
    public float WaterConductance { get; set; }

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily gas flows out of each outlet, in L/s per kPa of pressure difference.")]
    public float OutletConductance { get; set; }

    /// <summary>Water waiting to be split.</summary>
    public FluidMixture Water { get; } = new() { Temperature = FluidNetwork.AmbientTemperature };

    private readonly Buffer oxygen = new() { Temperature = FluidNetwork.AmbientTemperature };
    private readonly Buffer hydrogen = new() { Temperature = FluidNetwork.AmbientTemperature };

    public FluidVessel OxygenBuffer => oxygen;
    public FluidVessel HydrogenBuffer => hydrogen;

    public double WaterFillRatio => WaterCapacity <= 0.0f ? 0.0 : Math.Clamp(Water.TotalLiquidVolume / WaterCapacity, 0.0, 1.0);

    /// <summary>Moles of water split per second, averaged.</summary>
    public float SplitRate { get; private set; }

    /// <summary>How much of its full rate it's splitting at, 0-1, averaged. Sets the power draw.</summary>
    public float Activity { get; private set; }

    /// <summary>0-100, for sounds and animations.</summary>
    public float CurrFlow => Activity * 100.0f;

    public bool IsRunning { get; private set; }

    private double splitThisFrame, possibleThisFrame;
    private float lastDeltaTime = 1.0f / 60.0f;

    public Electrolyser(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        oxygen.Owner = this;
        hydrogen.Owner = this;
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
        IsActive = true;
        bool powered = PowerConsumption <= 0.0f || HasPower;
        IsRunning = powered && item.Condition > 0.0f;

        if (HullSim.IsAuthority)
        {
            float blend = Math.Min(1.0f, deltaTime * 2.0f);
            SplitRate = MathHelper.Lerp(SplitRate, (float)(splitThisFrame / lastDeltaTime), blend);
            Activity = MathHelper.Lerp(Activity, possibleThisFrame > 0.0 ? (float)(splitThisFrame / possibleThisFrame) : 0.0f, blend);
            if (SplitRate < 1e-4f) { SplitRate = 0.0f; }
            if (Activity < 1e-3f) { Activity = 0.0f; }
            splitThisFrame = possibleThisFrame = 0.0;
            lastDeltaTime = Math.Max(deltaTime, 1e-4f);

            if (IsRunning) { Split(deltaTime); }
        }

        if (Activity > 0.0f) { ApplyStatusEffects(ActionType.OnActive, deltaTime); }
        UpdateNetworking(deltaTime);
    }

    private void Split(float deltaTime)
    {
        if (ReactionEnergy <= 0.0f) { return; }
        float voltageFactor = PowerConsumption <= 0.0f ? 1.0f : Math.Min(Voltage, 1.0f);
        float conditionFactor = MathHelper.Lerp(0.5f, 1.0f, item.Condition / item.MaxCondition);
        double possible = PowerConsumption * 1000.0 * voltageFactor * conditionFactor * deltaTime / ReactionEnergy;
        possibleThisFrame = possible;

        float temperature = Water.Temperature;
        double water = Math.Min(possible, Water.GetMoles(FluidTypes.Water));
        water = Math.Min(water, Math.Min(2.0 * Headroom(oxygen, temperature), Headroom(hydrogen, temperature)));
        if (water <= 1e-9) { return; }

        Water.Remove(FluidTypes.Water, water);
        var o2 = new FluidMixture { Temperature = temperature };
        o2.Add(FluidTypes.Oxygen, water / 2.0);
        oxygen.AddToPool(oxygen.Gases, o2);
        var h2 = new FluidMixture { Temperature = temperature };
        h2.Add(FluidTypes.Hydrogen, water);
        hydrogen.AddToPool(hydrogen.Gases, h2);

        splitThisFrame = water;
        contentsDirty = true;
    }

    /// <summary>Moles a buffer can still take before it's at the output pressure.</summary>
    private double Headroom(Buffer buffer, float incomingTemperature)
    {
        float temperature = buffer.Gases.IsEmpty ? incomingTemperature : buffer.GasTemperature;
        double full = OutputPressure * 1000.0 * (buffer.GasVolumeLiters / 1000.0) / (FluidVessel.GasConstant * Math.Max(temperature, 1.0f));
        return Math.Max(0.0, full - buffer.Gases.TotalMoles);
    }

    public override float GetCurrentPowerConsumption(Connection? connection = null)
    {
        if (connection != powerIn) { return 0.0f; }
        // Draw what's being split, plus a little to stay ready.
        currPowerConsumption = PowerConsumption * Math.Max(Activity, 0.02f);
        item.GetComponent<Repairable>()?.AdjustPowerConsumption(ref currPowerConsumption);
        return currPowerConsumption;
    }

    private Buffer? BufferFor(Connection port) => port.Name switch
    {
        OxygenPort => oxygen,
        HydrogenPort => hydrogen,
        _ => null
    };

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        if (port.Name == WaterPort)
        {
            pressure = FluidEnvironment.PressureAt(item.CurrentHull, item.WorldPosition.Y);
            conductance = WaterConductance * FluidNetwork.PerKilopascal;
            return true;
        }
        if (BufferFor(port) is Buffer buffer)
        {
            pressure = buffer.Pressure;
            conductance = OutletConductance * FluidNetwork.PerKilopascal;
            return !buffer.Gases.IsEmpty;
        }
        pressure = conductance = 0.0;
        return false;
    }

    public PhaseMask AcceptedPhases(Connection port) => port.Name == WaterPort ? PhaseMask.Liquid : PhaseMask.None;

    public double MaxInflow(Connection port, double targetPressure)
        => port.Name == WaterPort ? Math.Max(0.0, WaterCapacity - Water.TotalLiquidVolume) : 0.0;

    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases)
    {
        if ((phases & PhaseMask.Gas) == 0 || BufferFor(port) is not Buffer buffer || buffer.Gases.IsEmpty) { return 0.0; }
        double pressure = buffer.Pressure, volume = buffer.GasVolumeLiters;
        if (pressure <= 0.0) { return 0.0; }
        // Gas pressure falls in proportion to what's taken.
        return Math.Clamp((pressure - targetPressure) * volume / pressure, 0.0, volume);
    }

    public FluidPacket Extract(Connection port, double liters, PhaseMask phases)
    {
        if ((phases & PhaseMask.Gas) == 0 || BufferFor(port) is not Buffer buffer) { return new FluidPacket(); }
        return buffer.TakeVolume(liters, 0.0, PhaseMask.Gas);
    }

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        if (port.Name != WaterPort) { return; }
        double water = fluid.Liquid.Remove(FluidTypes.Water, double.PositiveInfinity);
        Water.Add(FluidTypes.Water, water, fluid.Liquid.Temperature);
        // Anything else isn't wanted: it goes into the room rather than vanishing.
        if (!fluid.IsEmpty) { FluidEnvironment.Add(item.CurrentHull, fluid); }
        contentsDirty = true;
    }

    private const string WaterElementName = "Water";
    private const string OxygenElementName = "OxygenBuffer";
    private const string HydrogenElementName = "HydrogenBuffer";

    public override XElement Save(XElement parentElement)
    {
        XElement componentElement = base.Save(parentElement);
        var waterElement = new XElement(WaterElementName,
            new XAttribute("temperature", Water.Temperature.ToString("R", CultureInfo.InvariantCulture)),
            new XAttribute("moles", Water.GetMoles(FluidTypes.Water).ToString("R", CultureInfo.InvariantCulture)));
        componentElement.Add(waterElement);
        componentElement.Add(SaveBuffer(OxygenElementName, oxygen));
        componentElement.Add(SaveBuffer(HydrogenElementName, hydrogen));
        return componentElement;
    }

    private static XElement SaveBuffer(string name, Buffer buffer)
    {
        var element = new XElement(name);
        buffer.WriteTemperatures(element);
        buffer.WritePools(element);
        return element;
    }

    public override void Load(ContentXElement componentElement, bool usePrefabValues, IdRemap idRemap, bool isItemSwap)
    {
        base.Load(componentElement, usePrefabValues, idRemap, isItemSwap);
        if (componentElement?.Element is not XElement element) { return; }
        if (element.Element(WaterElementName) is XElement waterElement)
        {
            Water.Clear();
            Water.Temperature = waterElement.GetAttributeFloat("temperature", FluidNetwork.AmbientTemperature);
            Water.Add(FluidTypes.Water, waterElement.GetAttributeDouble("moles", 0.0));
        }
        LoadBuffer(element.Element(OxygenElementName), oxygen);
        LoadBuffer(element.Element(HydrogenElementName), hydrogen);
    }

    private static void LoadBuffer(XElement? element, Buffer buffer)
    {
        if (element == null) { return; }
        buffer.Liquids.Clear();
        buffer.Gases.Clear();
        buffer.ReadTemperatures(element);
        buffer.ReadPools(element);
    }

    private const float SyncInterval = 0.25f;
    private bool contentsDirty;
    private float syncTimer;
    private (float Rate, float Activity) sentReadouts;

    private void UpdateNetworking(float deltaTime)
    {
        syncTimer -= deltaTime;
#if SERVER
        if (syncTimer > 0.0f) { return; }
        if (!contentsDirty &&
            Math.Abs(SplitRate - sentReadouts.Rate) <= Math.Max(0.01f, sentReadouts.Rate * 0.05f) &&
            Math.Abs(Activity - sentReadouts.Activity) <= 0.02f)
        {
            return;
        }
        syncTimer = SyncInterval;
        contentsDirty = false;
        item.CreateServerEvent(this);
#endif
    }

    private void WriteState(IWriteMessage msg)
    {
        sentReadouts = (SplitRate, Activity);
        msg.WriteSingle(SplitRate);
        msg.WriteSingle(Activity);
        msg.WriteSingle(Water.Temperature);
        msg.WriteDouble(Water.GetMoles(FluidTypes.Water));
        oxygen.Write(msg);
        hydrogen.Write(msg);
    }

    private void ReadState(IReadMessage msg)
    {
        SplitRate = msg.ReadSingle();
        Activity = msg.ReadSingle();
        Water.Clear();
        Water.Temperature = msg.ReadSingle();
        Water.Add(FluidTypes.Water, msg.ReadDouble());
        oxygen.Read(msg);
        hydrogen.Read(msg);
    }
}
