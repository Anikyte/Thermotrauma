using System.Globalization;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Barotrauma;

namespace Thermotrauma.Fluids;

/// <summary>
/// Fluid state of a hull: a liquid pool and a gas pool at one shared temperature.
/// Vanilla still simulates the water level and breathable oxygen. The liquid pool is kept equal to vanilla water,
/// and vanilla oxygen is kept equal to the O₂ in the gas pool.
/// </summary>
public sealed partial class HullFluids
{
    public const float GasConstant = 8.314f;
    public const float StandardPressure = 101325.0f;
    public const float DefaultTemperature = 293.15f;

    /// <summary>Moles of O₂ per unit of vanilla oxygen: 100% oxygen ≙ 21 kPa partial pressure at 293.15 K.</summary>
    public const double MolesO2PerOxygenUnit =
        0.21 * StandardPressure * (FluidNetwork.LitersPerHullUnit / 1000.0) / (GasConstant * DefaultTemperature);

    /// <summary>Gas space never drops below this fraction of the hull, so pressure stays finite when flooded.</summary>
    private const double MinGasFraction = 0.01;

    private const double LiquidEpsilon = 0.01;

    private static readonly ConditionalWeakTable<Hull, HullFluids> states = new();

    public static HullFluids Get(Hull hull) => states.GetValue(hull, static h => new HullFluids(h));

    public static bool TryGet(Hull hull, out HullFluids fluids) => states.TryGetValue(hull, out fluids!);

    public Hull Hull { get; }
    public FluidMixture Liquids { get; } = new();
    public FluidMixture Gases { get; } = new();

    /// <summary>Kelvin. Shared by both pools.</summary>
    public float Temperature
    {
        get => Liquids.Temperature;
        set
        {
            Liquids.Temperature = value;
            Gases.Temperature = value;
        }
    }

    public double VolumeLiters => Hull.Volume * FluidNetwork.LitersPerHullUnit;

    public double GasVolumeLiters => Math.Max(VolumeLiters - Liquids.TotalLiquidVolume, VolumeLiters * MinGasFraction);

    /// <summary>Gas pressure in pascals (ideal gas).</summary>
    public double Pressure => PartialPressure(Gases.TotalMoles);

    /// <summary>Pressure at a world height: gas pressure, plus the weight of the liquid above if submerged.</summary>
    public double PressureAt(float worldY)
    {
        double pressure = Pressure;
        double depth = (Hull.WorldSurface - worldY) * Physics.DisplayToRealWorldRatio;
        double volume = Liquids.TotalLiquidVolume;
        if (depth > 0.0 && volume > 0.0)
        {
            // g/L is kg/m³.
            pressure += Liquids.TotalMass / volume * FluidEnvironment.Gravity * depth;
        }
        return pressure;
    }

    public double PartialPressure(double moles)
        => GasVolumeLiters <= 0.0 ? 0.0 : moles * GasConstant * Temperature / (GasVolumeLiters / 1000.0);

    /// <summary>Vanilla oxygen as of the last sync, to detect changes vanilla made since.</summary>
    private float lastOxygen;

    private HullFluids(Hull hull)
    {
        Hull = hull;
        InitializeDefault();
    }

    /// <summary>Air at 1 atm (O₂ from vanilla oxygen, the rest N₂) and sea fluid for any existing water.</summary>
    private void InitializeDefault()
    {
        Liquids.Clear();
        Gases.Clear();
        Temperature = DefaultTemperature;

        FluidType sea = FluidNetwork.SeaFluid;
        Liquids.Add(sea, Hull.WaterVolume * FluidNetwork.LitersPerHullUnit * sea.MolesPerLiter);

        double oxygen = Hull.Oxygen * MolesO2PerOxygenUnit;
        double total = StandardPressure * (GasVolumeLiters / 1000.0) / (GasConstant * Temperature);
        Gases.Add(FluidTypes.Oxygen, oxygen);
        Gases.Add(FluidTypes.Nitrogen, Math.Max(0.0, total - oxygen));

        lastOxygen = Hull.Oxygen;
    }

    /// <summary>Adds fluid to a pool, mixing the shared temperature by the heat capacity of both pools.</summary>
    public void AddToPool(FluidMixture pool, FluidMixture incoming)
    {
        if (incoming.IsEmpty) { return; }
        double existing = Liquids.HeatCapacity + Gases.HeatCapacity;
        double added = incoming.HeatCapacity;
        float temperature = existing + added > 0.0
            ? (float)((existing * Temperature + added * incoming.Temperature) / (existing + added))
            : incoming.Temperature;
        incoming.Temperature = temperature;
        Temperature = temperature;
        pool.Merge(incoming);
        MarkDirty();
    }

    /// <summary>Removes liquid proportionally.</summary>
    public FluidMixture TakeLiquid(double liters)
    {
        FluidMixture taken = Liquids.ExtractVolume(liters);
        if (!taken.IsEmpty) { MarkDirty(); }
        return taken;
    }

    /// <summary>Removes the given fraction of the gas pool.</summary>
    public FluidMixture TakeGas(double fraction)
    {
        FluidMixture taken = Gases.ExtractFraction(fraction);
        if (!taken.IsEmpty) { MarkDirty(); }
        return taken;
    }

    /// <summary>
    /// Brings the pools in line with whatever vanilla did since the last sync.
    /// Water that appeared from an unknown source is sea fluid; water that vanished is removed proportionally.
    /// </summary>
    public void Reconcile()
    {
        double target = Hull.WaterVolume * FluidNetwork.LitersPerHullUnit;
        double diff = target - Liquids.TotalLiquidVolume;
        if (diff > LiquidEpsilon)
        {
            FluidType sea = FluidNetwork.SeaFluid;
            var inflow = new FluidMixture { Temperature = FluidNetwork.AmbientTemperature };
            inflow.Add(sea, diff * sea.MolesPerLiter);
            AddToPool(Liquids, inflow);
        }
        else if (diff < -LiquidEpsilon)
        {
            Liquids.ExtractVolume(-diff);
            MarkDirty();
        }

        ReconcileOxygen();
    }

    /// <summary>
    /// Gas escapes through open gaps to the outside (breaches, open hatches) while it's above the sea pressure there.
    /// Vanilla floods a room regardless of the air in it, so without this the trapped air would compress without limit.
    /// </summary>
    public void VentToSea(float deltaTime)
    {
        foreach (Gap gap in Hull.ConnectedGaps)
        {
            if (gap.IsRoomToRoom || gap.Open <= 0.0f) { continue; }
            double pressure = Pressure;
            double seaPressure = FluidEnvironment.SeaPressureAt(gap.WorldRect.Y);
            if (pressure <= seaPressure || pressure <= 0.0) { continue; }
            // Pressure is proportional to moles, so removing this fraction lands exactly on the sea pressure.
            double excess = 1.0 - seaPressure / pressure;
            TakeGas(excess * Math.Min(1.0, gap.Open * GapGasPatch.GasFlowRate * deltaTime));
            WriteOxygen();
        }
    }

    /// <summary>Applies vanilla's oxygen changes since the last sync (breathing, vents, fires) to the O₂ in the gas pool.</summary>
    public void ReconcileOxygen()
    {
        float oxygenDelta = Hull.Oxygen - lastOxygen;
        if (oxygenDelta > 0.0f)
        {
            Gases.Add(FluidTypes.Oxygen, oxygenDelta * MolesO2PerOxygenUnit);
            MarkDirty();
        }
        else if (oxygenDelta < 0.0f)
        {
            Gases.Remove(FluidTypes.Oxygen, -oxygenDelta * MolesO2PerOxygenUnit);
            MarkDirty();
        }
        WriteOxygen();
    }

    /// <summary>Sets vanilla oxygen from the gas pool (vanilla clamps it at 100%).</summary>
    public void WriteOxygen()
    {
        Hull.Oxygen = (float)(Gases.GetMoles(FluidTypes.Oxygen) / MolesO2PerOxygenUnit);
        lastOxygen = Hull.Oxygen;
    }

    partial void MarkDirty();

    private const string ElementName = "ThermoFluids";

    public void Save(XElement hullElement)
    {
        var element = new XElement(ElementName,
            new XAttribute("temperature", Temperature.ToString("R", CultureInfo.InvariantCulture)));
        WritePool(element, "Liquid", Liquids);
        WritePool(element, "Gas", Gases);
        hullElement.Add(element);
    }

    public static void Load(Hull hull, XElement hullElement)
    {
        XElement? element = hullElement.Element(ElementName);
        if (element == null) { return; }
        HullFluids fluids = Get(hull);
        fluids.Liquids.Clear();
        fluids.Gases.Clear();
        fluids.Temperature = element.GetAttributeFloat("temperature", DefaultTemperature);
        ReadPool(element, "Liquid", fluids.Liquids);
        ReadPool(element, "Gas", fluids.Gases);
        fluids.lastOxygen = hull.Oxygen;
    }

    private static void WritePool(XElement parent, string name, FluidMixture pool)
    {
        foreach (var (type, moles) in pool.Moles)
        {
            parent.Add(new XElement(name,
                new XAttribute("identifier", type.Identifier.Value),
                new XAttribute("moles", moles.ToString("R", CultureInfo.InvariantCulture))));
        }
    }

    private static void ReadPool(XElement parent, string name, FluidMixture pool)
    {
        foreach (XElement fluidElement in parent.Elements(name))
        {
            Identifier identifier = fluidElement.GetAttributeIdentifier("identifier", Identifier.Empty);
            if (FluidTypes.TryGet(identifier, out FluidType type))
            {
                pool.Add(type, fluidElement.GetAttributeDouble("moles", 0.0));
            }
        }
    }

    /// <summary>Replaces the state with one received from the server.</summary>
    public void ApplySync(float temperature, IEnumerable<(Identifier, float)> liquids, IEnumerable<(Identifier, float)> gases)
    {
        Liquids.Clear();
        Gases.Clear();
        Temperature = temperature;
        foreach (var (id, moles) in liquids) { if (FluidTypes.TryGet(id, out var t)) { Liquids.Add(t, moles); } }
        foreach (var (id, moles) in gases) { if (FluidTypes.TryGet(id, out var t)) { Gases.Add(t, moles); } }
    }
}
