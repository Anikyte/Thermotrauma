using System.Globalization;
using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Turns carbon dioxide and hydrogen into methane and water (CO₂ + 4 H₂ → CH₄ + 2 H₂O). Each reactant comes in
/// through its own inlet, fluid_co2_in and fluid_hydrogen_in, into a small buffer, as gas or liquid; anything else
/// that comes in is spilled into the room. The buffers are drawn on 1:4, so whichever runs short stops the reaction while the other
/// fills to its line pressure and stops taking more. Methane collects in a buffer and leaves through
/// fluid_methane_out under pressure; water condenses into a tank that drains through fluid_water_out. Reacting
/// stops while the methane buffer is at the output pressure or the water tank is full. Power keeps the catalyst
/// hot, and draw follows how much is reacting. The reaction's heat goes into the room; the products leave at the
/// temperature the reactants came in at.
/// </summary>
public partial class SabatierReactor : Powered, IFluidDevice, IServerSerializable
{
    public const string CarbonDioxidePort = "fluid_co2_in";
    public const string HydrogenPort = "fluid_hydrogen_in";
    public const string MethanePort = "fluid_methane_out";
    public const string WaterPort = "fluid_water_out";

    /// <summary>Moles of hydrogen per mole of carbon dioxide.</summary>
    public const double HydrogenRatio = 4.0;

    private const string CarbonDioxideElementName = "CarbonDioxideBuffer";
    private const string HydrogenElementName = "HydrogenBuffer";
    private const string MethaneElementName = "MethaneBuffer";
    private const string WaterElementName = "Water";

    [Serialize(0.5f, IsPropertySaveable.No, description: "Moles of carbon dioxide reacted per second at full power.")]
    public float MaxReactionRate { get; set; }

    [Serialize(165000.0f, IsPropertySaveable.No, description: "Heat given off per mole of carbon dioxide reacted, J. Goes into the room.")]
    public float ReactionHeat { get; set; }

    [Serialize(3000.0f, IsPropertySaveable.No, description: "Pressure methane is delivered at, kPa. Reacting stops while the methane buffer is at it.")]
    public float OutputPressure { get; set; }

    [Serialize(50.0f, IsPropertySaveable.No, description: "Volume of each gas buffer, L.")]
    public float BufferVolume
    {
        get => (float)methane.Capacity;
        set
        {
            float volume = Math.Max(value, 1.0f);
            carbonDioxide.Capacity = hydrogen.Capacity = methane.Capacity = volume;
        }
    }

    [Serialize(50.0f, IsPropertySaveable.No, description: "Volume of the water tank, L.")]
    public float WaterCapacity { get; set; }

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily gas flows into each inlet, in L/s per kPa of pressure difference.")]
    public float InletConductance { get; set; }

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily methane flows out, in L/s per kPa of pressure difference.")]
    public float OutletConductance { get; set; }

    [Serialize(5.0f, IsPropertySaveable.No, description: "How easily water drains out, in L/s per kPa of pressure difference.")]
    public float DrainConductance { get; set; }

    private readonly Reservoir carbonDioxide = new(50.0), hydrogen = new(50.0), methane = new(50.0);

    public FluidVessel CarbonDioxideBuffer => carbonDioxide;
    public FluidVessel HydrogenBuffer => hydrogen;
    public FluidVessel MethaneBuffer => methane;

    /// <summary>Water waiting to drain.</summary>
    public FluidMixture Water { get; } = new() { Temperature = FluidNetwork.AmbientTemperature };

    public double WaterFillRatio => WaterCapacity <= 0.0f ? 0.0 : Math.Clamp(Water.TotalLiquidVolume / WaterCapacity, 0.0, 1.0);

    /// <summary>Moles of carbon dioxide reacted per second, averaged.</summary>
    public float ReactionRate { get; private set; }

    /// <summary>How much of its full rate it's reacting at, 0-1, averaged. Sets the power draw.</summary>
    public float Activity { get; private set; }

    /// <summary>0-100, for sounds and animations.</summary>
    public float CurrFlow => Activity * 100.0f;

    public bool IsRunning { get; private set; }

    private double reactedThisFrame, possibleThisFrame;
    private float lastDeltaTime = 1.0f / 60.0f;

    public SabatierReactor(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        foreach (Reservoir buffer in Buffers) { buffer.Changed = () => sync.MarkDirty(); }
        FluidNetwork.Register(this);
#if CLIENT
        CreateGUI();
#endif
    }

    private IEnumerable<Reservoir> Buffers => new[] { carbonDioxide, hydrogen, methane };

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
            ReactionRate = MathHelper.Lerp(ReactionRate, (float)(reactedThisFrame / lastDeltaTime), blend);
            Activity = MathHelper.Lerp(Activity, possibleThisFrame > 0.0 ? (float)(reactedThisFrame / possibleThisFrame) : 0.0f, blend);
            if (ReactionRate < 1e-4f) { ReactionRate = 0.0f; }
            if (Activity < 1e-3f) { Activity = 0.0f; }
            reactedThisFrame = possibleThisFrame = 0.0;
            lastDeltaTime = Math.Max(deltaTime, 1e-4f);

            if (IsRunning) { React(deltaTime); }
        }

        if (Activity > 0.0f) { ApplyStatusEffects(ActionType.OnActive, deltaTime); }
        UpdateNetworking(deltaTime);
    }

    private void React(float deltaTime)
    {
        float voltageFactor = PowerConsumption <= 0.0f ? 1.0f : Math.Min(Voltage, 1.0f);
        float conditionFactor = MathHelper.Lerp(0.5f, 1.0f, item.Condition / item.MaxCondition);
        double possible = MaxReactionRate * voltageFactor * conditionFactor * deltaTime;
        possibleThisFrame = possible;

        double co2Available = Available(carbonDioxide, FluidTypes.CarbonDioxide);
        double h2Available = Available(hydrogen, FluidTypes.Hydrogen);
        double co2 = Math.Min(possible, Math.Min(co2Available, h2Available / HydrogenRatio));
        if (co2 <= 1e-9) { return; }

        // The products leave at the temperature the reactants came in at.
        double co2Capacity = co2 * FluidTypes.CarbonDioxide.MolarHeatCapacity;
        double h2Capacity = co2 * HydrogenRatio * FluidTypes.Hydrogen.MolarHeatCapacity;
        float temperature = (float)((co2Capacity * ReactantTemperature(carbonDioxide, FluidTypes.CarbonDioxide) +
            h2Capacity * ReactantTemperature(hydrogen, FluidTypes.Hydrogen)) / (co2Capacity + h2Capacity));

        // Room for the products.
        co2 = Math.Min(co2, methane.GasHeadroom(OutputPressure * 1000.0, temperature));
        co2 = Math.Min(co2, Math.Max(0.0, WaterCapacity - Water.TotalLiquidVolume) * FluidTypes.Water.MolesPerLiter / 2.0);
        if (co2 <= 1e-9) { return; }

        Consume(carbonDioxide, FluidTypes.CarbonDioxide, co2);
        Consume(hydrogen, FluidTypes.Hydrogen, co2 * HydrogenRatio);
        var ch4 = new FluidMixture { Temperature = temperature };
        ch4.Add(FluidTypes.Methane, co2);
        methane.AddToPool(methane.Gases, ch4);
        Water.Add(FluidTypes.Water, co2 * 2.0, temperature);

        FluidEnvironment.HeatSurroundings(item, co2 * ReactionHeat);
        reactedThisFrame = co2;
        sync.MarkDirty();
    }

    /// <summary>Moles of a reactant in a buffer, gas and liquid together.</summary>
    public static double Available(Reservoir buffer, FluidType type)
        => buffer.Gases.GetMoles(type) + buffer.Liquids.GetMoles(type);

    /// <summary>The reactant's temperature, from whichever phases hold it.</summary>
    private static float ReactantTemperature(Reservoir buffer, FluidType type)
    {
        double gas = buffer.Gases.GetMoles(type), liquid = buffer.Liquids.GetMoles(type);
        return gas + liquid <= 0.0 ? buffer.GasTemperature
            : (float)((gas * buffer.GasTemperature + liquid * buffer.LiquidTemperature) / (gas + liquid));
    }

    /// <summary>Uses up a reactant, gas first, then liquid.</summary>
    private static void Consume(Reservoir buffer, FluidType type, double moles)
    {
        moles -= buffer.RemoveGas(type, moles);
        if (moles > 0.0) { buffer.Liquids.Remove(type, moles); }
    }

    public override float GetCurrentPowerConsumption(Connection? connection = null)
    {
        if (connection != powerIn) { return 0.0f; }
        // Draw what's reacting, plus a little to keep the catalyst warm.
        currPowerConsumption = PowerConsumption * Math.Max(Activity, 0.05f);
        item.GetComponent<Repairable>()?.AdjustPowerConsumption(ref currPowerConsumption);
        return currPowerConsumption;
    }

    private Reservoir? InletFor(Connection port) => port.Name switch
    {
        CarbonDioxidePort => carbonDioxide,
        HydrogenPort => hydrogen,
        _ => null
    };

    /// <summary>Pressure at the drain: the room's at the reactor, plus the water's weight.</summary>
    private double DrainPressure
        => FluidEnvironment.PressureAt(item.CurrentHull, item.WorldPosition.Y) +
            (Water.IsEmpty ? 0.0 : FluidTypes.Water.Density * 1000.0 * FluidEnvironment.Gravity * item.Rect.Height * Physics.DisplayToRealWorldRatio * WaterFillRatio);

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        if (InletFor(port) is Reservoir inlet)
        {
            pressure = inlet.TopPressure;
            conductance = InletConductance * FluidNetwork.PerKilopascal;
            return true;
        }
        switch (port.Name)
        {
            case MethanePort:
                pressure = methane.TopPressure;
                conductance = OutletConductance * FluidNetwork.PerKilopascal;
                return !methane.Gases.IsEmpty;
            case WaterPort:
                pressure = DrainPressure;
                conductance = DrainConductance * FluidNetwork.PerKilopascal;
                return !Water.IsEmpty;
            default:
                pressure = conductance = 0.0;
                return false;
        }
    }

    public PhaseMask AcceptedPhases(Connection port) => InletFor(port) != null ? PhaseMask.Both : PhaseMask.None;

    public double MaxInflow(Connection port, double targetPressure) => InletFor(port)?.MaxInflow(targetPressure) ?? 0.0;

    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases) => port.Name switch
    {
        MethanePort => (phases & PhaseMask.Gas) != 0 ? methane.MaxOutflow(targetPressure, PhaseMask.Gas) : 0.0,
        WaterPort => (phases & PhaseMask.Liquid) != 0 ? Water.TotalLiquidVolume : 0.0,
        _ => 0.0
    };

    public FluidPacket Extract(Connection port, double liters, PhaseMask phases)
    {
        switch (port.Name)
        {
            case MethanePort when (phases & PhaseMask.Gas) != 0:
                return methane.TakeVolume(liters, 0.0, PhaseMask.Gas);
            case WaterPort when (phases & PhaseMask.Liquid) != 0:
                sync.MarkDirty();
                return FluidPacket.OfLiquid(Water.ExtractVolume(liters));
            default:
                return new FluidPacket();
        }
    }

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        if (InletFor(port) is not Reservoir inlet) { return; }
        FluidType wanted = inlet == carbonDioxide ? FluidTypes.CarbonDioxide : FluidTypes.Hydrogen;
        Take(fluid.Gas, inlet.Gases);
        Take(fluid.Liquid, inlet.Liquids);
        // Anything else can't react: it goes into the room rather than clogging the buffer.
        if (!fluid.IsEmpty) { FluidEnvironment.Add(item.CurrentHull, fluid); }

        void Take(FluidMixture from, FluidMixture pool)
        {
            double moles = from.Remove(wanted, double.PositiveInfinity);
            if (moles <= 0.0) { return; }
            var taken = new FluidMixture { Temperature = from.Temperature };
            taken.Add(wanted, moles);
            inlet.AddToPool(pool, taken);
        }
    }

    public override XElement Save(XElement parentElement)
    {
        XElement componentElement = base.Save(parentElement);
        componentElement.Add(SaveBuffer(CarbonDioxideElementName, carbonDioxide));
        componentElement.Add(SaveBuffer(HydrogenElementName, hydrogen));
        componentElement.Add(SaveBuffer(MethaneElementName, methane));
        componentElement.Add(new XElement(WaterElementName,
            new XAttribute("temperature", Water.Temperature.ToString("R", CultureInfo.InvariantCulture)),
            new XAttribute("moles", Water.GetMoles(FluidTypes.Water).ToString("R", CultureInfo.InvariantCulture))));
        return componentElement;
    }

    private static XElement SaveBuffer(string name, Reservoir buffer)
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
        LoadBuffer(element.Element(CarbonDioxideElementName), carbonDioxide);
        LoadBuffer(element.Element(HydrogenElementName), hydrogen);
        LoadBuffer(element.Element(MethaneElementName), methane);
        if (element.Element(WaterElementName) is XElement waterElement)
        {
            Water.Clear();
            Water.Temperature = waterElement.GetAttributeFloat("temperature", FluidNetwork.AmbientTemperature);
            Water.Add(FluidTypes.Water, waterElement.GetAttributeDouble("moles", 0.0));
        }
    }

    private static void LoadBuffer(XElement? element, Reservoir buffer)
    {
        if (element == null) { return; }
        buffer.Clear();
        buffer.ReadTemperatures(element);
        buffer.ReadPools(element);
    }

    private readonly SyncThrottle sync = new();
    private (float Rate, float Activity) sentReadouts;

    private bool ReadoutsChanged =>
        Math.Abs(ReactionRate - sentReadouts.Rate) > Math.Max(0.001f, sentReadouts.Rate * 0.05f) ||
        Math.Abs(Activity - sentReadouts.Activity) > 0.02f;

    private void UpdateNetworking(float deltaTime) => sync.Update(this, deltaTime, ReadoutsChanged);

    private void WriteState(IWriteMessage msg)
    {
        sentReadouts = (ReactionRate, Activity);
        msg.WriteSingle(ReactionRate);
        msg.WriteSingle(Activity);
        msg.WriteSingle(Water.Temperature);
        msg.WriteDouble(Water.GetMoles(FluidTypes.Water));
        foreach (Reservoir buffer in Buffers) { buffer.Write(msg); }
    }

    private void ReadState(IReadMessage msg)
    {
        ReactionRate = msg.ReadSingle();
        Activity = msg.ReadSingle();
        Water.Clear();
        Water.Temperature = msg.ReadSingle();
        Water.Add(FluidTypes.Water, msg.ReadDouble());
        foreach (Reservoir buffer in Buffers) { buffer.Read(msg); }
    }
}
