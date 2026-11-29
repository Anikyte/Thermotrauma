using System.Globalization;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Barotrauma;

namespace Thermotrauma.Fluids;

/// <summary>
/// Fluid state of a hull: a liquid pool and a gas pool at one shared temperature, with phase changes between them.
/// Vanilla still simulates the water level and breathable oxygen. The liquid pool is kept equal to vanilla water,
/// and vanilla oxygen is kept equal to the O₂ in the gas pool.
/// </summary>
public sealed partial class HullFluids : FluidVessel
{
    public const float StandardPressure = 101325.0f;
    public const float DefaultTemperature = 293.15f;

    /// <summary>Moles of O₂ per unit of vanilla oxygen: 100% oxygen ≙ 21 kPa partial pressure at 293.15 K.</summary>
    public const double MolesO2PerOxygenUnit =
        0.21 * StandardPressure * (FluidNetwork.LitersPerHullUnit / 1000.0) / (GasConstant * DefaultTemperature);

    private const double LiquidEpsilon = 0.01;

    private static readonly ConditionalWeakTable<Hull, HullFluids> states = new();

    public static HullFluids Get(Hull hull) => states.GetValue(hull, static h => new HullFluids(h));

    public static bool TryGet(Hull hull, out HullFluids fluids) => states.TryGetValue(hull, out fluids!);

    public Hull Hull { get; }

    public override double VolumeLiters => Hull.Volume * FluidNetwork.LitersPerHullUnit;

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

    /// <summary>Vanilla oxygen as of the last sync, to detect changes vanilla made since.</summary>
    private float lastOxygen;

    private HullFluids(Hull hull)
    {
        Hull = hull;
        InitializeDefault();
    }

    /// <summary>Air at 1 atm (O₂ from vanilla oxygen, the rest N₂) and sea fluid at sea temperature for any existing water.</summary>
    private void InitializeDefault()
    {
        Liquids.Clear();
        Gases.Clear();
        Temperature = DefaultTemperature;

        // Water first, so the air fills only the space above it.
        FluidType sea = FluidNetwork.SeaFluid;
        Liquids.Add(sea, Hull.WaterVolume * FluidNetwork.LitersPerHullUnit * sea.MolesPerLiter);

        double oxygen = Hull.Oxygen * MolesO2PerOxygenUnit;
        double total = StandardPressure * (GasVolumeLiters / 1000.0) / (GasConstant * Temperature);
        Gases.Add(FluidTypes.Oxygen, oxygen);
        Gases.Add(FluidTypes.Nitrogen, Math.Max(0.0, total - oxygen));

        // The water is at sea temperature, the air at room temperature; they share whatever they mix to.
        double liquidHeat = Liquids.HeatCapacity, gasHeat = Gases.HeatCapacity;
        if (liquidHeat + gasHeat > 0.0)
        {
            Temperature = (float)((liquidHeat * FluidNetwork.AmbientTemperature + gasHeat * DefaultTemperature) / (liquidHeat + gasHeat));
        }

        lastOxygen = Hull.Oxygen;
    }

    protected override void OnChanged() => MarkDirty();

    /// <summary>Boils and condenses, then writes the new liquid level and oxygen back to vanilla.</summary>
    public void UpdatePhases(float deltaTime, bool writeBack)
    {
        if (UpdatePhases(deltaTime) <= 0.0 || !writeBack) { return; }
        Hull.WaterVolume = (float)(LiquidVolume / FluidNetwork.LitersPerHullUnit);
        WriteOxygen();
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
        WritePools(element);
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
        fluids.ReadPools(element);
        fluids.lastOxygen = hull.Oxygen;
    }

    /// <summary>Replaces the state with one received from the server.</summary>
    public void ApplySync(float temperature, IEnumerable<(Identifier, float)> liquids, IEnumerable<(Identifier, float)> gases)
        => ReplaceWith(temperature, liquids.Select(l => (l.Item1, (double)l.Item2)), gases.Select(g => (g.Item1, (double)g.Item2)));
}
