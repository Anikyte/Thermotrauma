using System.Globalization;
using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// A passive cold trap with two loops. Coolant flows through the coils from fluid_coolant_in to fluid_coolant_out,
/// and air flows past them from fluid_air_in to fluid_air_out; pumps drive both. Any gas in the air whose partial
/// pressure is above its vapor pressure at the coil temperature condenses onto the coils and drips into an internal
/// tank, until the gas is down to that vapor pressure. The air leaves chilled. The coolant takes all the heat,
/// sensible and latent, and can't warm past the air, so a weak coolant flow limits how much condenses. The tank
/// drains through fluid_drain; fill_out sends how full it is, 0-100.
/// </summary>
public partial class CondenserScrubber : ItemComponent, IFluidDevice, IServerSerializable
{
    public const string DrainPort = "fluid_drain";

    private readonly FluidPassage coolantPassage = new("fluid_coolant_in", "fluid_coolant_out", holds: true);
    private readonly FluidPassage airPassage = new("fluid_air_in", "fluid_air_out", holds: true);

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily coolant flows through the coils, in L/s per kPa of pressure difference.")]
    public float CoolantConductance { get; set; }

    [Serialize(50.0f, IsPropertySaveable.No, description: "How easily air flows past the coils, in L/s per kPa of pressure difference.")]
    public float AirConductance { get; set; }

    [Serialize(5.0f, IsPropertySaveable.No, description: "How easily condensate flows out of the drain, in L/s per kPa of pressure difference.")]
    public float DrainConductance { get; set; }

    [Serialize(0.95f, IsPropertySaveable.No, description: "How close the air passing through comes to the coil temperature, 0-1.")]
    public float Effectiveness { get; set; }

    [Serialize(50.0f, IsPropertySaveable.No, description: "Volume of the condensate tank, L.")]
    public float Capacity { get; set; }

    /// <summary>What has condensed and not yet drained.</summary>
    public FluidMixture Condensate { get; } = new() { Temperature = FluidNetwork.AmbientTemperature };

    public double FillRatio => Capacity <= 0.0f ? 0.0 : Math.Clamp(Condensate.TotalLiquidVolume / Capacity, 0.0, 1.0);

    /// <summary>Temperature of the coolant entering the coils, K.</summary>
    public float CoilTemperature { get; private set; } = FluidNetwork.AmbientTemperature;

    /// <summary>Temperature of the air leaving, K.</summary>
    public float AirOutletTemperature { get; private set; } = FluidNetwork.AmbientTemperature;

    public float CoolantFlow => coolantPassage.CurrFlow;
    public float AirFlow => airPassage.CurrFlow;

    /// <summary>Liters of condensate collected per minute, averaged.</summary>
    public float CondensingRate { get; private set; }

    private double condensedLastFrame;

    public CondenserScrubber(Item item, ContentXElement element) : base(item, element)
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
        IsActive = true;
        coolantPassage.Conductance = CoolantConductance * FluidNetwork.PerKilopascal;
        airPassage.Conductance = AirConductance * FluidNetwork.PerKilopascal;
        coolantPassage.Update(deltaTime);
        airPassage.Update(deltaTime);

        if (HullSim.IsAuthority)
        {
            CondensingRate = MathHelper.Lerp(CondensingRate, (float)(condensedLastFrame / Math.Max(deltaTime, 1e-4f) * 60.0), Math.Min(1.0f, deltaTime * 2.0f));
            if (CondensingRate < 0.001f) { CondensingRate = 0.0f; }
            condensedLastFrame = 0.0;

            // What came in on each loop since the last frame.
            FluidPacket coolant = coolantPassage.Held, air = airPassage.Held;
            double coolantCapacity = coolant.HeatCapacity;
            if (coolantCapacity > 0.0) { CoilTemperature = coolant.Temperature; }
            if (coolantCapacity > 0.0 && air.HeatCapacity > 0.0) { Exchange(air, coolant, coolantCapacity); }
            if (!air.IsEmpty) { AirOutletTemperature = air.Temperature; }
            coolantPassage.Release();
            airPassage.Release();
        }

        item.SendSignal((FillRatio * 100.0).ToString("0.##", CultureInfo.InvariantCulture), "fill_out");
        UpdateNetworking(deltaTime);
    }

    private readonly List<(FluidType Type, double Moles)> condensing = new();

    private void Exchange(FluidPacket air, FluidPacket coolant, double coolantCapacity)
    {
        float coilTemperature = coolant.Temperature;
        double difference = air.Temperature - coilTemperature;
        double airCapacity = air.HeatCapacity;
        if (difference <= 0.0)
        {
            // Coils warmer than the air just warm it.
            double warming = Effectiveness * -difference * airCapacity * coolantCapacity / (airCapacity + coolantCapacity);
            coolant.AddHeat(-warming);
            air.AddHeat(warming);
            return;
        }

        // Each gas condenses down to its vapor pressure at the coils. The air is at its line's pressure.
        double pressure = airPassage.InLinePressure;
        double totalMoles = air.Gas.TotalMoles;
        condensing.Clear();
        double volume = 0.0;
        if (pressure > 0.0 && totalMoles > 0.0)
        {
            foreach (var (type, moles) in air.Gas.Moles)
            {
                double partial = pressure * moles / totalMoles;
                double vaporPressure = type.VaporPressure(coilTemperature);
                if (partial <= vaporPressure) { continue; }
                double amount = Effectiveness * moles * (1.0 - vaporPressure / partial);
                condensing.Add((type, amount));
                volume += amount / type.MolesPerLiter;
            }
        }

        // A full tank stops taking condensate.
        double free = Math.Max(0.0, Capacity - Condensate.TotalLiquidVolume);
        double fit = volume > free ? free / volume : 1.0;

        double condensedCapacity = 0.0, latent = 0.0;
        foreach (var (type, moles) in condensing)
        {
            condensedCapacity += moles * fit * type.MolarHeatCapacity;
            latent += moles * fit * type.LatentHeatAt(coilTemperature);
        }
        // Condensate is cooled all the way to the coils; the rest of the air part of the way.
        double rest = Math.Max(0.0, airCapacity - condensedCapacity);
        double sensible = Effectiveness * difference * rest * coolantCapacity / (rest + coolantCapacity);
        double heat = latent + condensedCapacity * difference + sensible;
        if (heat <= 0.0) { return; }
        // The coolant can't come out warmer than the air.
        double limit = Math.Min(1.0, coolantCapacity * difference / heat);

        double liters = 0.0;
        foreach (var (type, moles) in condensing)
        {
            double removed = air.Gas.Remove(type, moles * fit * limit);
            if (removed <= 0.0) { continue; }
            Condensate.Add(type, removed, coilTemperature);
            liters += removed / type.MolesPerLiter;
        }
        air.AddHeat(-sensible * limit);
        coolant.AddHeat(heat * limit);
        if (liters > 0.0)
        {
            condensedLastFrame += liters;
            contentsDirty = true;
        }
    }

    /// <summary>Pressure at the drain: the room's at the scrubber, plus the condensate's weight.</summary>
    private double DrainPressure
    {
        get
        {
            double pressure = FluidEnvironment.PressureAt(item.CurrentHull, item.WorldPosition.Y);
            double volume = Condensate.TotalLiquidVolume;
            if (volume > 0.0)
            {
                pressure += Condensate.TotalMass / volume * FluidEnvironment.Gravity * item.Rect.Height * Physics.DisplayToRealWorldRatio * FillRatio;
            }
            return pressure;
        }
    }

    private FluidPassage? PassageFor(Connection port)
        => coolantPassage.IsPort(port) ? coolantPassage : airPassage.IsPort(port) ? airPassage : null;

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        if (port.Name == DrainPort)
        {
            pressure = DrainPressure;
            conductance = DrainConductance * FluidNetwork.PerKilopascal;
            return true;
        }
        pressure = conductance = 0.0;
        return PassageFor(port) is FluidPassage passage && passage.TryGetPort(port, out pressure, out conductance);
    }

    public void OnNetworkPressure(Connection port, double pressure, double conductance) => PassageFor(port)?.OnNetworkPressure(port, pressure, conductance);
    public void OnNetworkPhases(Connection port, PhaseMask accepted) => PassageFor(port)?.OnNetworkPhases(port, accepted);
    public PhaseMask AcceptedPhases(Connection port) => PassageFor(port)?.AcceptedPhases(port) ?? PhaseMask.None;

    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases)
    {
        if (port.Name == DrainPort) { return (phases & PhaseMask.Liquid) != 0 ? Condensate.TotalLiquidVolume : 0.0; }
        return PassageFor(port)?.MaxOutflow(port, phases) ?? 0.0;
    }

    public double MaxInflow(Connection port, double targetPressure) => PassageFor(port)?.MaxInflow(port) ?? 0.0;

    public FluidPacket Extract(Connection port, double liters, PhaseMask phases)
    {
        if (port.Name != DrainPort) { return PassageFor(port)?.Extract(port, liters, phases) ?? new FluidPacket(); }
        if ((phases & PhaseMask.Liquid) == 0) { return new FluidPacket(); }
        contentsDirty = true;
        return FluidPacket.OfLiquid(Condensate.ExtractVolume(liters));
    }

    public void Insert(Connection port, FluidPacket fluid, double liters) => PassageFor(port)?.Insert(port, fluid, liters);

    private const string CondensateElementName = "Condensate";

    public override XElement Save(XElement parentElement)
    {
        XElement componentElement = base.Save(parentElement);
        var condensateElement = new XElement(CondensateElementName,
            new XAttribute("temperature", Condensate.Temperature.ToString("R", CultureInfo.InvariantCulture)));
        foreach (var (type, moles) in Condensate.Moles)
        {
            condensateElement.Add(new XElement(FluidVessel.LiquidElementName,
                new XAttribute("identifier", type.Identifier.Value),
                new XAttribute("moles", moles.ToString("R", CultureInfo.InvariantCulture))));
        }
        componentElement.Add(condensateElement);
        return componentElement;
    }

    public override void Load(ContentXElement componentElement, bool usePrefabValues, IdRemap idRemap, bool isItemSwap)
    {
        base.Load(componentElement, usePrefabValues, idRemap, isItemSwap);
        XElement? condensateElement = componentElement?.Element.Element(CondensateElementName);
        if (condensateElement == null) { return; }
        Condensate.Clear();
        Condensate.Temperature = condensateElement.GetAttributeFloat("temperature", FluidNetwork.AmbientTemperature);
        foreach (XElement fluidElement in condensateElement.Elements(FluidVessel.LiquidElementName))
        {
            Identifier identifier = fluidElement.GetAttributeIdentifier("identifier", Identifier.Empty);
            if (FluidTypes.TryGet(identifier, out FluidType type)) { Condensate.Add(type, fluidElement.GetAttributeDouble("moles", 0.0)); }
        }
    }

    private const float SyncInterval = 0.25f;
    private bool contentsDirty;
    private float syncTimer;
    private (float Coil, float Air, float CoolantFlow, float AirFlow, float Rate) sentReadouts;

    private void UpdateNetworking(float deltaTime)
    {
        syncTimer -= deltaTime;
#if SERVER
        if (syncTimer > 0.0f) { return; }
        if (!contentsDirty &&
            Math.Abs(CoilTemperature - sentReadouts.Coil) <= 0.5f &&
            Math.Abs(AirOutletTemperature - sentReadouts.Air) <= 0.5f &&
            Math.Abs(CoolantFlow - sentReadouts.CoolantFlow) <= Math.Max(1.0f, sentReadouts.CoolantFlow * 0.02f) &&
            Math.Abs(AirFlow - sentReadouts.AirFlow) <= Math.Max(1.0f, sentReadouts.AirFlow * 0.02f) &&
            Math.Abs(CondensingRate - sentReadouts.Rate) <= Math.Max(0.01f, sentReadouts.Rate * 0.05f))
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
        sentReadouts = (CoilTemperature, AirOutletTemperature, CoolantFlow, AirFlow, CondensingRate);
        msg.WriteSingle(CoilTemperature);
        msg.WriteSingle(AirOutletTemperature);
        msg.WriteSingle(CoolantFlow);
        msg.WriteSingle(AirFlow);
        msg.WriteSingle(CondensingRate);
        msg.WriteSingle(Condensate.Temperature);
        FluidVessel.WritePool(msg, Condensate);
    }

    private void ReadState(IReadMessage msg)
    {
        CoilTemperature = msg.ReadSingle();
        AirOutletTemperature = msg.ReadSingle();
        coolantPassage.CurrFlow = msg.ReadSingle();
        airPassage.CurrFlow = msg.ReadSingle();
        CondensingRate = msg.ReadSingle();
        Condensate.Clear();
        Condensate.Temperature = msg.ReadSingle();
        FluidVessel.ReadPool(msg, Condensate);
    }
}
