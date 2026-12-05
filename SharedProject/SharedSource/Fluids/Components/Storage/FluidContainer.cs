using System.Globalization;
using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

/// <summary>
/// A tank: a fixed volume of liquid and gas that boil and condense between each other.
/// Fluid enters through fluid_in at the top and leaves through fluid_out at the bottom (liquid first, then gas).
/// Closed, it's sealed. Open, its top is vented to the surroundings: their pressure acts on the fluid, gas is
/// exchanged with them, and liquid pushed in beyond capacity spills out.
/// </summary>
public partial class FluidContainer : ItemComponent, IServerSerializable, IClientSerializable, IFluidDevice
{
    public enum ContainerAction : byte { Add, Drain, Empty, Open, Close }

    /// <param name="Liters">Liquid volume to add or drain.</param>
    /// <param name="Temperature">Temperature of added fluid, K.</param>
    public readonly record struct ContainerActionEventData(ContainerAction Action, Identifier Fluid, float Liters, float Temperature) : IEventData;

    public const string InPort = "fluid_in";
    public const string OutPort = "fluid_out";

    /// <summary>Highest temperature the debug controls can add fluid at, K.</summary>
    public const float MaxDebugTemperature = 5000.0f;

    /// <summary>Fraction of the gas imbalance with the surroundings evened out per second while open.</summary>
    private const double VentRate = 2.0;

    private const string ContentsElementName = "Contents";
    private const string LegacyFluidElementName = "Fluid";

    private sealed class Tank : FluidVessel
    {
        public FluidContainer? Owner;
        public override double VolumeLiters => Owner?.Capacity ?? 0.0;
        public override double InterfaceArea => Owner == null ? 0.0 : Owner.item.Rect.Width * Physics.DisplayToRealWorldRatio;
        protected override void OnChanged() => Owner?.OnContentsChanged();
    }

    // Initialized before the base constructor deserializes properties that forward to it.
    private readonly Tank contents = new();

    public FluidVessel Contents => contents;

    [Serialize(100.0f, IsPropertySaveable.No, description: "Internal volume in liters.")]
    public float Capacity { get; set; }

    [Serialize(94.0f, IsPropertySaveable.Yes, description: "Temperature of the contents in kelvins.")]
    public float Temperature
    {
        get => contents.Temperature;
        set => contents.Temperature = value;
    }

    [Serialize(10.0f, IsPropertySaveable.No, description: "How easily fluid flows through each fluid port, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    [Serialize(false, IsPropertySaveable.No, description: "Show the add/drain/empty test controls.")]
    public bool DebugControls { get; set; }

    [Serialize(false, IsPropertySaveable.No, description: "Can players switch the container between open and closed?")]
    public bool CanToggleOpen { get; set; }

    private bool open;

    [Serialize(false, IsPropertySaveable.Yes, description: "Is the top vented to the surroundings?"), Editable]
    public bool Open
    {
        get => open;
        set
        {
            if (value == open) { return; }
            open = value;
            if (open && HullSim.IsAuthority && item != null) { Overflow(); }
            OnContentsChanged();
        }
    }

    /// <summary>Liquid volume relative to capacity.</summary>
    public float FillRatio => Capacity <= 0.0f ? 0.0f : (float)(contents.LiquidVolume / Capacity);

    public FluidContainer(Item item, ContentXElement element) : base(item, element)
    {
        contents.Owner = this;
        ReadFluids(element.Element, contents);
        IsActive = true;
        FluidNetwork.Register(this);
#if CLIENT
        CreateGUI();
#endif
    }

    /// <summary>
    /// Adds fluid as liquid, up to the free liquid volume, at the given temperature (the liquid's if not given).
    /// If it's above its boiling point it boils off on its own.
    /// </summary>
    /// <returns>Moles actually added.</returns>
    public double TryAdd(FluidType type, double moles, float? temperature = null)
    {
        if (!HullSim.IsAuthority) { return 0.0; }
        double free = Math.Max(0.0, Capacity - contents.LiquidVolume);
        double added = Math.Min(moles, free * type.MolesPerLiter);
        if (added <= 0.0) { return 0.0; }
        var fluid = new FluidMixture { Temperature = temperature ?? (contents.Liquids.IsEmpty ? contents.GasTemperature : contents.LiquidTemperature) };
        fluid.Add(type, added);
        contents.AddToPool(contents.Liquids, fluid);
        return added;
    }

    /// <summary>Removes a fluid from both phases, liquid first.</summary>
    /// <returns>Moles actually removed.</returns>
    public double Remove(FluidType type, double moles)
    {
        if (!HullSim.IsAuthority) { return 0.0; }
        double removed = contents.Liquids.Remove(type, moles);
        removed += contents.Gases.Remove(type, moles - removed);
        if (removed > 0.0) { OnContentsChanged(); }
        return removed;
    }

    public void Empty()
    {
        if (!HullSim.IsAuthority) { return; }
        contents.Liquids.Clear();
        contents.Gases.Clear();
        OnContentsChanged();
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        FluidNetwork.OnSignal(this, connection);
        if (connection.Name == "set_open" && CanToggleOpen && HullSim.IsAuthority)
        {
            Open = signal.value != "0";
        }
    }

    /// <param name="liters">Liquid volume to add or drain.</param>
    /// <param name="temperature">Temperature of added fluid, K.</param>
    public void ApplyAction(ContainerAction action, FluidType? type, float liters = 0.0f, float temperature = FluidNetwork.AmbientTemperature)
    {
        liters = float.IsFinite(liters) ? Math.Max(0.0f, liters) : 0.0f;
        temperature = float.IsFinite(temperature) ? Math.Clamp(temperature, 1.0f, MaxDebugTemperature) : FluidNetwork.AmbientTemperature;
        switch (action)
        {
            case ContainerAction.Add when type != null && DebugControls:
                TryAdd(type, liters * type.MolesPerLiter, temperature);
                break;
            case ContainerAction.Drain when type != null && DebugControls:
                Remove(type, liters * type.MolesPerLiter);
                break;
            case ContainerAction.Empty when DebugControls:
                Empty();
                break;
            case ContainerAction.Open when CanToggleOpen:
                Open = true;
                break;
            case ContainerAction.Close when CanToggleOpen:
                Open = false;
                break;
        }
    }

    /// <summary>Changes are batched: fluid can move every frame, so sync and GUI refresh are throttled.</summary>
    private readonly SyncThrottle sync = new();

    private void OnContentsChanged() => sync.MarkDirty();

    public override void Update(float deltaTime, Camera cam)
    {
        if (HullSim.IsAuthority)
        {
            if (open) { ExchangeWithSurroundings(deltaTime); }
            ExchangeHeat(deltaTime);
            contents.UpdatePhases(deltaTime);
        }

        if (!sync.Tick(deltaTime)) { return; }
#if SERVER
        item.CreateServerEvent(this);
#endif
        RefreshGUI();
    }

    /// <summary>While open, gas flows in or out of the top until it's at the surroundings' pressure.</summary>
    private void ExchangeWithSurroundings(float deltaTime)
    {
        double rate = Math.Min(1.0, deltaTime * VentRate);
        double target = contents.MolesAtPressure(AmbientPressure);
        double current = contents.Gases.TotalMoles;
        if (current > target && current > 0.0)
        {
            FluidEnvironment.AddGas(item.CurrentHull, contents.TakeGas((current - target) / current * rate));
        }
        else if (current < target && item.CurrentHull is Hull hull)
        {
            double available = HullFluids.Get(hull).Gases.TotalMoles;
            if (available <= 0.0) { return; }
            double fraction = Math.Min(1.0, (target - current) * rate / available);
            contents.AddToPool(contents.Gases, FluidEnvironment.TakeGas(hull, fraction));
        }
    }

    /// <summary>Heat leaks through the shell to the hull around the tank, or to the sea; faster when submerged.</summary>
    private void ExchangeHeat(float deltaTime) => HeatTransfer.ConductThroughShell(item, contents, deltaTime);

    partial void RefreshGUI();

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override XElement Save(XElement parentElement)
    {
        XElement componentElement = base.Save(parentElement);
        var contentsElement = new XElement(ContentsElementName);
        contents.WriteTemperatures(contentsElement);
        contents.WritePools(contentsElement);
        componentElement.Add(contentsElement);
        return componentElement;
    }

    public override void Load(ContentXElement componentElement, bool usePrefabValues, IdRemap idRemap, bool isItemSwap)
    {
        base.Load(componentElement, usePrefabValues, idRemap, isItemSwap);
        XElement? contentsElement = componentElement?.Element.Element(ContentsElementName);
        if (contentsElement == null) { return; }
        contents.Liquids.Clear();
        contents.Gases.Clear();
        contents.ReadTemperatures(contentsElement);
        ReadFluids(contentsElement, contents);
        RefreshGUI();
    }

    /// <summary>
    /// Reads &lt;Liquid/Gas identifier="..." moles="..."/&gt; children. &lt;Fluid&gt;, from before phases existed,
    /// counts as liquid; it boils on its own if it shouldn't be.
    /// </summary>
    private void ReadFluids(XElement element, FluidVessel target)
    {
        foreach (XElement fluidElement in element.Elements())
        {
            string name = fluidElement.Name.LocalName;
            bool gas = name.Equals(FluidVessel.GasElementName, StringComparison.OrdinalIgnoreCase);
            if (!gas &&
                !name.Equals(FluidVessel.LiquidElementName, StringComparison.OrdinalIgnoreCase) &&
                !name.Equals(LegacyFluidElementName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            Identifier identifier = fluidElement.GetAttributeIdentifier("identifier", Identifier.Empty);
            if (!FluidTypes.TryGet(identifier, out FluidType type))
            {
                Plugin.DebugConsole.ThrowError($"FluidContainer in \"{item.Prefab.Identifier}\": unknown fluid type \"{identifier}\".");
                continue;
            }
            (gas ? target.Gases : target.Liquids).Add(type, fluidElement.GetAttributeDouble("moles", 0.0));
        }
    }

    private void WriteState(IWriteMessage msg)
    {
        msg.WriteBoolean(open);
        contents.Write(msg);
    }

    private void ReadState(IReadMessage msg)
    {
        open = msg.ReadBoolean();
        contents.Read(msg);
    }

    // Pressure in the tank. The top sees the gas pressure (the surroundings' if open); the bottom adds the weight of
    // the liquid. A closed tank completely full of liquid resists further filling steeply.

    /// <summary>How fast pressure climbs once a closed tank is overfilled with liquid: Pa per 100% of excess volume.</summary>
    public const double BulkModulus = 1.0e8;

    /// <summary>Pressure of the surroundings at the top of the tank, Pa.</summary>
    private double AmbientPressure => FluidEnvironment.PressureAt(item.CurrentHull, item.WorldRect.Y);

    /// <summary>Pressure on top of the liquid, Pa.</summary>
    public double HeadspacePressure => open ? AmbientPressure : contents.Pressure;

    /// <summary>Pressure at the top (fluid_in), Pa.</summary>
    public double TopPressure => HeadspacePressure + OverfillPressure;

    /// <summary>Pressure at the bottom (fluid_out), Pa.</summary>
    public double Pressure => TopPressure + FullPressure * Math.Min(contents.LiquidVolume, Capacity) / Math.Max(Capacity, 1e-6f);

    private double OverfillPressure
        => open || Capacity <= 0.0f ? 0.0 : BulkModulus * Math.Max(0.0, contents.LiquidVolume - Capacity) / Capacity;

    /// <summary>Liquid density in kg/m³ (g/L), or the sea fluid's when empty.</summary>
    private double Density
    {
        get
        {
            double volume = contents.LiquidVolume;
            return volume > 0.0 ? contents.Liquids.TotalMass / volume : FluidNetwork.SeaFluid.Density * 1000.0;
        }
    }

    /// <summary>Weight of the liquid at the bottom when exactly full.</summary>
    private double FullPressure => Density * FluidEnvironment.Gravity * item.Rect.Height * Physics.DisplayToRealWorldRatio;

    /// <summary>How much the gas pressure changes per liter added or removed, Pa/L. Zero when open.</summary>
    private double GasStiffness(double pressure)
        => open ? 0.0 : Math.Max(pressure, 0.0) / Math.Max(contents.GasVolumeLiters, 1e-6);

    private double OverfillStiffness
        => !open && contents.LiquidVolume >= Capacity && Capacity > 0.0f ? BulkModulus / Capacity : 0.0;

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        conductance = FlowConductance * FluidNetwork.PerKilopascal;
        switch (port.Name)
        {
            case InPort:
                pressure = TopPressure;
                return true;
            case OutPort:
                pressure = Pressure;
                return true;
            default:
                pressure = 0.0;
                return false;
        }
    }

    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases)
    {
        if (port.Name != OutPort) { return 0.0; }
        double available = ((phases & PhaseMask.Liquid) != 0 ? contents.LiquidVolume : 0.0) +
            ((phases & PhaseMask.Gas) != 0 && !contents.Gases.IsEmpty ? contents.GasVolumeLiters : 0.0);
        double stiffness = GasStiffness(contents.Pressure) + OverfillStiffness +
            (contents.LiquidVolume > 0.0 && Capacity > 0.0f ? FullPressure / Capacity : 0.0);
        if (stiffness <= 0.0) { return available; }
        return Math.Clamp((Pressure - targetPressure) / stiffness, 0.0, available);
    }

    public double MaxInflow(Connection port, double targetPressure)
    {
        if (port.Name != InPort) { return 0.0; }
        // Open, anything beyond capacity just spills out.
        if (open) { return double.PositiveInfinity; }
        double stiffness = GasStiffness(Math.Max(targetPressure, contents.Pressure)) + OverfillStiffness;
        if (stiffness <= 0.0) { return double.PositiveInfinity; }
        return Math.Max(0.0, (targetPressure - TopPressure) / stiffness);
    }

    public FluidPacket Extract(Connection port, double liters, PhaseMask phases) => contents.TakeVolume(liters, phases: phases);

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        contents.Add(fluid);
        Overflow();
    }

    /// <summary>An open tank spills whatever liquid is beyond capacity into its surroundings.</summary>
    private void Overflow()
    {
        double excess = contents.LiquidVolume - Capacity;
        if (!open || excess <= 0.0) { return; }
        FluidEnvironment.AddLiquid(item.CurrentHull, contents.TakeLiquid(excess));
    }
}
