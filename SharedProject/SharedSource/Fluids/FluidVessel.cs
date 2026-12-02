using System.Globalization;
using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public enum Phase { Liquid, Gas }

/// <summary>
/// A fixed volume holding a liquid pool and a gas pool, each at its own temperature. The gas is ideal and fills
/// whatever the liquid doesn't. Each fluid boils or condenses toward vapor-liquid equilibrium: its partial pressure
/// in the gas settles at its mole fraction in the liquid times its vapor pressure at the liquid's temperature
/// (Raoult's law), with the vapor pressure from the Clausius-Clapeyron equation. Boiling draws latent heat from the
/// liquid; condensing releases it into both pools. Heat also crosses the liquid surface between the two pools.
/// The gas is held at constant volume, so energy is tracked with its constant-volume heat capacity: gas flowing in
/// brings its flow work and heats the gas, gas flowing out leaves the rest to expand and cool, and liquid coming in
/// or going out compresses or expands the gas above it.
/// </summary>
public abstract class FluidVessel
{
    public const float GasConstant = 8.314f;

    /// <summary>Gas space never drops below this fraction of the volume, so pressure stays finite when full.</summary>
    public const double MinGasFraction = 0.01;

    /// <summary>W per m² per K across the liquid surface, between the liquid and the gas above it.</summary>
    public const double InterfaceConductance = 20.0;

    /// <summary>Fraction of the way to phase equilibrium covered per second.</summary>
    private const double PhaseRate = 4.0;

    /// <summary>Most a temperature may change from boiling or condensing in one step, K. Keeps big swings stable.</summary>
    private const double MaxPhaseTemperatureStep = 2.0;

    /// <summary>A temperature change bigger than this, K, raises OnChanged for slow heating.</summary>
    private const float NotifyThreshold = 0.2f;

    public FluidMixture Liquids { get; } = new();
    public FluidMixture Gases { get; } = new();

    public float LiquidTemperature
    {
        get => Liquids.Temperature;
        set => Liquids.Temperature = value;
    }

    public float GasTemperature
    {
        get => Gases.Temperature;
        set => Gases.Temperature = value;
    }

    /// <summary>Kelvin: both pools averaged by heat capacity. Setting it sets both.</summary>
    public float Temperature
    {
        get
        {
            double l = LiquidHeatCapacity, g = GasHeatCapacity;
            if (l + g <= 0.0) { return Liquids.IsEmpty ? GasTemperature : LiquidTemperature; }
            return (float)((l * LiquidTemperature + g * GasTemperature) / (l + g));
        }
        set
        {
            LiquidTemperature = value;
            GasTemperature = value;
        }
    }

    public float TemperatureOf(Phase phase) => phase == Phase.Liquid ? LiquidTemperature : GasTemperature;

    public abstract double VolumeLiters { get; }

    /// <summary>Area of the liquid surface in m², across which the pools exchange heat.</summary>
    public virtual double InterfaceArea => Math.Pow(VolumeLiters / 1000.0, 2.0 / 3.0);

    public double LiquidVolume => Liquids.TotalLiquidVolume;

    public double GasVolumeLiters => Math.Max(VolumeLiters - LiquidVolume, VolumeLiters * MinGasFraction);

    /// <summary>Liquid volume relative to the vessel's, 0-1.</summary>
    public double LiquidFraction => VolumeLiters <= 0.0 ? 0.0 : Math.Clamp(LiquidVolume / VolumeLiters, 0.0, 1.0);

    public double LiquidHeatCapacity => Liquids.HeatCapacity;

    /// <summary>J/K of the gas at constant volume.</summary>
    public double GasHeatCapacity => Gases.IsochoricHeatCapacity;

    public double HeatCapacity => LiquidHeatCapacity + GasHeatCapacity;

    public double HeatCapacityOf(Phase phase) => phase == Phase.Liquid ? LiquidHeatCapacity : GasHeatCapacity;

    public bool IsEmpty => Liquids.IsEmpty && Gases.IsEmpty;

    /// <summary>Gas pressure in pascals (ideal gas).</summary>
    public double Pressure => PartialPressure(Gases.TotalMoles);

    public double PartialPressure(double moles)
        => GasVolumeLiters <= 0.0 ? 0.0 : moles * GasConstant * GasTemperature / (GasVolumeLiters / 1000.0);

    /// <summary>Moles of gas that fit in the gas space at the given pressure.</summary>
    public double MolesAtPressure(double pressure)
        => pressure * (GasVolumeLiters / 1000.0) / (GasConstant * Math.Max(GasTemperature, 1.0f));

    protected virtual void OnChanged() { }

    /// <summary>
    /// Adds fluid to a pool and finds that pool's new temperature from the energy balance. Incoming gas brings its
    /// enthalpy (energy plus the work of pushing it in); incoming liquid does work compressing the gas.
    /// </summary>
    public void AddToPool(FluidMixture pool, FluidMixture incoming)
    {
        if (incoming.IsEmpty) { return; }
        if (pool == Gases)
        {
            double existing = GasHeatCapacity;
            double energy = existing * GasTemperature + incoming.HeatCapacity * incoming.Temperature;
            double capacity = existing + incoming.IsochoricHeatCapacity;
            float temperature = capacity > 0.0 ? (float)Math.Max(1.0, energy / capacity) : incoming.Temperature;
            Gases.Merge(incoming);
            GasTemperature = temperature;
        }
        else
        {
            double gasVolumeBefore = GasVolumeLiters, pressureBefore = Pressure;
            Liquids.Merge(incoming);
            AddEnergy(Phase.Gas, CompressionWork(pressureBefore, gasVolumeBefore));
        }
        OnChanged();
    }

    /// <summary>Work done on the gas (J) as its space shrank from <paramref name="gasVolumeBefore"/> liters to now.</summary>
    private double CompressionWork(double pressureBefore, double gasVolumeBefore)
        => pressureBefore * (gasVolumeBefore - GasVolumeLiters) / 1000.0;

    /// <summary>Spreads an energy change (J) over one pool's heat capacity.</summary>
    private void AddEnergy(Phase phase, double joules)
    {
        double capacity = HeatCapacityOf(phase);
        if (capacity <= 0.0 || joules == 0.0) { return; }
        float temperature = (float)Math.Max(1.0, TemperatureOf(phase) + joules / capacity);
        if (phase == Phase.Liquid) { LiquidTemperature = temperature; }
        else { GasTemperature = temperature; }
    }

    /// <summary>Temperatures when OnChanged was last raised for slow heating, so tiny changes don't trigger syncs.</summary>
    private float notifiedLiquidTemperature, notifiedGasTemperature;

    /// <summary>Adds heat from outside to one pool (J; negative removes it), e.g. conduction through walls.</summary>
    public void AddHeat(Phase phase, double joules)
    {
        AddEnergy(phase, joules);
        if (Math.Abs(LiquidTemperature - notifiedLiquidTemperature) > NotifyThreshold ||
            Math.Abs(GasTemperature - notifiedGasTemperature) > NotifyThreshold)
        {
            notifiedLiquidTemperature = LiquidTemperature;
            notifiedGasTemperature = GasTemperature;
            OnChanged();
        }
    }

    /// <summary>Removes moles of one gas, leaving the rest of the gas at its temperature.</summary>
    /// <returns>The amount actually removed.</returns>
    public double RemoveGas(FluidType type, double moles)
    {
        double removed = Gases.Remove(type, moles);
        if (removed > 0.0) { OnChanged(); }
        return removed;
    }

    public void Add(FluidPacket packet)
    {
        AddToPool(Liquids, packet.Liquid);
        AddToPool(Gases, packet.Gas);
    }

    /// <summary>Removes liquid proportionally. The gas above expands into the space and cools.</summary>
    public FluidMixture TakeLiquid(double liters)
    {
        double gasVolumeBefore = GasVolumeLiters, pressureBefore = Pressure;
        FluidMixture taken = Liquids.ExtractVolume(liters);
        if (taken.IsEmpty) { return taken; }
        AddEnergy(Phase.Gas, CompressionWork(pressureBefore, gasVolumeBefore));
        OnChanged();
        return taken;
    }

    /// <summary>
    /// Removes the given fraction of the gas pool. What's pushed out carries its enthalpy with it, so the gas left
    /// behind expands and cools.
    /// </summary>
    public FluidMixture TakeGas(double fraction)
    {
        double before = GasHeatCapacity;
        double energy = before * GasTemperature;
        FluidMixture taken = Gases.ExtractFraction(fraction);
        if (taken.IsEmpty) { return taken; }
        energy -= taken.HeatCapacity * taken.Temperature;
        double after = before - taken.IsochoricHeatCapacity;
        if (after > 0.0) { GasTemperature = (float)Math.Max(1.0, energy / after); }
        OnChanged();
        return taken;
    }

    /// <summary>
    /// Draws <paramref name="liters"/> of the given phases through an opening: liquid first (up to
    /// <paramref name="liquidAvailable"/>), then gas, taken by its share of the gas space.
    /// </summary>
    public FluidPacket TakeVolume(double liters, double liquidAvailable = double.PositiveInfinity, PhaseMask phases = PhaseMask.Both)
    {
        var packet = new FluidPacket();
        double liquid = (phases & PhaseMask.Liquid) != 0 ? Math.Min(liters, Math.Min(liquidAvailable, LiquidVolume)) : 0.0;
        if (liquid > 0.0) { packet.Liquid.Merge(TakeLiquid(liquid)); }
        double gas = (phases & PhaseMask.Gas) != 0 ? liters - liquid : 0.0;
        if (gas > 0.0 && GasVolumeLiters > 0.0) { packet.Gas.Merge(TakeGas(gas / GasVolumeLiters)); }
        return packet;
    }

    /// <summary>
    /// Exchanges heat across the liquid surface, then moves every fluid part of the way toward phase equilibrium.
    /// </summary>
    /// <returns>Moles that changed phase.</returns>
    public double UpdatePhases(float deltaTime)
    {
        if (IsEmpty) { return 0.0; }
        HeatTransfer.Conduct(this, Phase.Liquid, this, Phase.Gas, InterfaceConductance * InterfaceArea, deltaTime);

        double rate = Math.Min(1.0, deltaTime * PhaseRate);
        double gasVolume = GasVolumeLiters / 1000.0;
        double moved = 0.0;

        var types = Liquids.Moles.Keys.Union(Gases.Moles.Keys).ToList();
        foreach (FluidType type in types)
        {
            double liquid = Liquids.GetMoles(type), gas = Gases.GetMoles(type);
            double total = liquid + gas;
            if (total <= 0.0) { continue; }

            // Phase changes happen at the liquid surface, at the liquid's temperature; with no liquid, in the gas.
            float surface = Liquids.IsEmpty ? GasTemperature : LiquidTemperature;
            double target = EquilibriumGas(type, total, Liquids.TotalMoles - liquid, gasVolume, surface);
            double change = (target - gas) * rate;

            // At constant volume the vapor doesn't push anything aside, so the energy is the latent heat less the
            // expansion work (RT per mole). Limit the temperature swing per step.
            double latent = Math.Max(0.0, type.LatentHeatAt(surface) - GasConstant * surface);
            double liquidCapacity = LiquidHeatCapacity, gasCapacity = GasHeatCapacity;
            if (latent > 0.0)
            {
                // Boiling cools the liquid; condensing warms both pools.
                double capacity = change > 0.0 ? liquidCapacity : liquidCapacity + gasCapacity;
                double maxChange = MaxPhaseTemperatureStep * capacity / latent;
                change = Math.Clamp(change, -maxChange, maxChange);
            }
            change = Math.Clamp(change, -gas, liquid);
            if (Math.Abs(change) < 1e-9) { continue; }

            if (change > 0.0)
            {
                // The liquid pays the latent heat; the vapor leaves at its temperature.
                AddEnergy(Phase.Liquid, -change * latent);
                float vaporTemperature = LiquidTemperature;
                Liquids.Remove(type, change);
                double vaporCapacity = change * type.MolarIsochoricHeatCapacity;
                GasTemperature = (float)((gasCapacity * GasTemperature + vaporCapacity * vaporTemperature) / (gasCapacity + vaporCapacity));
                Gases.Add(type, change);
            }
            else
            {
                double condensed = -change;
                Gases.Remove(type, condensed);
                Liquids.Add(type, condensed, GasTemperature);
                double heat = condensed * latent;
                double l = LiquidHeatCapacity, g = GasHeatCapacity;
                if (l + g > 0.0)
                {
                    AddEnergy(Phase.Liquid, heat * l / (l + g));
                    AddEnergy(Phase.Gas, heat * g / (l + g));
                }
            }
            moved += Math.Abs(change);
        }
        if (moved > 0.0) { OnChanged(); }
        return moved;
    }

    /// <summary>
    /// Moles of a fluid in the gas phase at equilibrium, with <paramref name="total"/> moles of it in the vessel and
    /// <paramref name="otherLiquid"/> moles of other liquids it dissolves into, with the liquid surface at
    /// <paramref name="surfaceTemperature"/>. Solves n_gas·RT_gas/V = (n_liquid / (otherLiquid + n_liquid))·p_vap.
    /// </summary>
    private double EquilibriumGas(FluidType type, double total, double otherLiquid, double gasVolume, float surfaceTemperature)
    {
        double vaporPressure = type.VaporPressure(surfaceTemperature);
        if (double.IsPositiveInfinity(vaporPressure)) { return total; }
        if (vaporPressure <= 0.0) { return 0.0; }
        double a = GasConstant * Math.Max(GasTemperature, 1.0f) / gasVolume;
        double b = a * (otherLiquid + total) + vaporPressure;
        double discriminant = Math.Max(0.0, b * b - 4.0 * a * vaporPressure * total);
        // Smaller root of a·n² - b·n + p·total = 0, in a form that stays accurate when a is small.
        return Math.Clamp(2.0 * vaporPressure * total / (b + Math.Sqrt(discriminant)), 0.0, total);
    }

    public void ReplaceWith(float liquidTemperature, float gasTemperature, IEnumerable<(Identifier, double)> liquids, IEnumerable<(Identifier, double)> gases)
    {
        Liquids.Clear();
        Gases.Clear();
        LiquidTemperature = liquidTemperature;
        GasTemperature = gasTemperature;
        foreach (var (id, moles) in liquids) { if (FluidTypes.TryGet(id, out var t)) { Liquids.Add(t, moles); } }
        foreach (var (id, moles) in gases) { if (FluidTypes.TryGet(id, out var t)) { Gases.Add(t, moles); } }
    }

    private const string LiquidTemperatureAttribute = "liquidtemperature";
    private const string GasTemperatureAttribute = "gastemperature";

    /// <summary>Writes both temperatures as attributes.</summary>
    public void WriteTemperatures(XElement element)
    {
        element.SetAttributeValue(LiquidTemperatureAttribute, LiquidTemperature.ToString("R", CultureInfo.InvariantCulture));
        element.SetAttributeValue(GasTemperatureAttribute, GasTemperature.ToString("R", CultureInfo.InvariantCulture));
    }

    /// <summary>Reads temperatures written by <see cref="WriteTemperatures"/>; a missing one keeps its current value.</summary>
    public void ReadTemperatures(XElement element)
    {
        LiquidTemperature = element.GetAttributeFloat(LiquidTemperatureAttribute, LiquidTemperature);
        GasTemperature = element.GetAttributeFloat(GasTemperatureAttribute, GasTemperature);
    }

    public const string LiquidElementName = "Liquid";
    public const string GasElementName = "Gas";

    /// <summary>Writes the pools as &lt;Liquid/Gas identifier="..." moles="..."/&gt; children.</summary>
    public void WritePools(XElement parent)
    {
        WritePool(parent, LiquidElementName, Liquids);
        WritePool(parent, GasElementName, Gases);
    }

    /// <summary>Reads pools written by <see cref="WritePools"/>. Unknown fluids are skipped.</summary>
    public void ReadPools(XElement parent)
    {
        ReadPool(parent, LiquidElementName, Liquids);
        ReadPool(parent, GasElementName, Gases);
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

    public void Write(IWriteMessage msg)
    {
        msg.WriteSingle(LiquidTemperature);
        msg.WriteSingle(GasTemperature);
        WritePool(msg, Liquids);
        WritePool(msg, Gases);
    }

    public void Read(IReadMessage msg)
    {
        Liquids.Clear();
        Gases.Clear();
        LiquidTemperature = msg.ReadSingle();
        GasTemperature = msg.ReadSingle();
        ReadPool(msg, Liquids);
        ReadPool(msg, Gases);
    }

    public static void WritePool(IWriteMessage msg, FluidMixture pool)
    {
        msg.WriteVariableUInt32((uint)pool.Moles.Count);
        foreach (var (type, moles) in pool.Moles)
        {
            msg.WriteIdentifier(type.Identifier);
            msg.WriteDouble(moles);
        }
    }

    public static void ReadPool(IReadMessage msg, FluidMixture pool)
    {
        uint count = msg.ReadVariableUInt32();
        for (int i = 0; i < count; i++)
        {
            Identifier identifier = msg.ReadIdentifier();
            double moles = msg.ReadDouble();
            if (FluidTypes.TryGet(identifier, out FluidType type)) { pool.Set(type, moles); }
        }
    }
}
