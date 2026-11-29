using System.Globalization;
using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

/// <summary>
/// A fixed volume holding a liquid pool and a gas pool at one shared temperature. The gas is ideal and fills
/// whatever the liquid doesn't. Each fluid boils or condenses toward vapor-liquid equilibrium: its partial pressure
/// in the gas settles at its mole fraction in the liquid times its vapor pressure (Raoult's law), with the vapor
/// pressure from the Clausius-Clapeyron equation. Boiling absorbs latent heat and condensing releases it.
/// The gas is held at constant volume, so energy is tracked with its constant-volume heat capacity: gas flowing in
/// brings its flow work and heats the vessel, gas flowing out leaves the rest to expand and cool, and liquid
/// coming in or going out compresses or expands the gas above it.
/// </summary>
public abstract class FluidVessel
{
    public const float GasConstant = 8.314f;

    /// <summary>Gas space never drops below this fraction of the volume, so pressure stays finite when full.</summary>
    public const double MinGasFraction = 0.01;

    /// <summary>Fraction of the way to phase equilibrium covered per second.</summary>
    private const double PhaseRate = 4.0;

    /// <summary>Most the temperature may change from boiling or condensing in one step, K. Keeps big swings stable.</summary>
    private const double MaxPhaseTemperatureStep = 2.0;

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

    public abstract double VolumeLiters { get; }

    public double LiquidVolume => Liquids.TotalLiquidVolume;

    public double GasVolumeLiters => Math.Max(VolumeLiters - LiquidVolume, VolumeLiters * MinGasFraction);

    /// <summary>J/K of everything in the vessel: liquids at their heat capacity, the gas at constant volume.</summary>
    public double HeatCapacity => Liquids.HeatCapacity + Gases.IsochoricHeatCapacity;

    public bool IsEmpty => Liquids.IsEmpty && Gases.IsEmpty;

    /// <summary>Gas pressure in pascals (ideal gas).</summary>
    public double Pressure => PartialPressure(Gases.TotalMoles);

    public double PartialPressure(double moles)
        => GasVolumeLiters <= 0.0 ? 0.0 : moles * GasConstant * Temperature / (GasVolumeLiters / 1000.0);

    /// <summary>Moles of gas that fit in the gas space at the given pressure.</summary>
    public double MolesAtPressure(double pressure)
        => pressure * (GasVolumeLiters / 1000.0) / (GasConstant * Math.Max(Temperature, 1.0f));

    protected virtual void OnChanged() { }

    /// <summary>
    /// Adds fluid to a pool and finds the new shared temperature from the energy balance. Incoming gas brings its
    /// enthalpy (energy plus the work of pushing it in); incoming liquid does work compressing the gas.
    /// </summary>
    public void AddToPool(FluidMixture pool, FluidMixture incoming)
    {
        if (incoming.IsEmpty) { return; }
        bool gas = pool == Gases;
        double existing = HeatCapacity;
        double energy = existing * Temperature + incoming.HeatCapacity * incoming.Temperature;
        double gasVolumeBefore = GasVolumeLiters, pressureBefore = Pressure;
        double addedCapacity = gas ? incoming.IsochoricHeatCapacity : incoming.HeatCapacity;

        float temperature = Temperature;
        pool.Merge(incoming);
        if (!gas) { energy += CompressionWork(pressureBefore, gasVolumeBefore); }
        if (existing + addedCapacity > 0.0) { temperature = (float)Math.Max(1.0, energy / (existing + addedCapacity)); }
        Temperature = temperature;
        OnChanged();
    }

    /// <summary>Work done on the gas (J) as its space shrank from <paramref name="gasVolumeBefore"/> liters to now.</summary>
    private double CompressionWork(double pressureBefore, double gasVolumeBefore)
        => pressureBefore * (gasVolumeBefore - GasVolumeLiters) / 1000.0;

    /// <summary>Spreads an energy change (J) over the vessel's heat capacity.</summary>
    private void AddEnergy(double joules)
    {
        double capacity = HeatCapacity;
        if (capacity <= 0.0 || joules == 0.0) { return; }
        Temperature = (float)Math.Max(1.0, Temperature + joules / capacity);
    }

    /// <summary>Temperature when OnChanged was last raised for slow heating, so tiny changes don't trigger syncs.</summary>
    private float notifiedTemperature;

    /// <summary>Adds heat from outside (J; negative removes it), e.g. conduction through walls.</summary>
    public void AddHeat(double joules)
    {
        AddEnergy(joules);
        if (Math.Abs(Temperature - notifiedTemperature) > 0.2f)
        {
            notifiedTemperature = Temperature;
            OnChanged();
        }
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
        AddEnergy(CompressionWork(pressureBefore, gasVolumeBefore));
        OnChanged();
        return taken;
    }

    /// <summary>
    /// Removes the given fraction of the gas pool. What's pushed out carries its enthalpy with it, so the gas left
    /// behind expands and cools.
    /// </summary>
    public FluidMixture TakeGas(double fraction)
    {
        double before = HeatCapacity;
        double energy = before * Temperature;
        FluidMixture taken = Gases.ExtractFraction(fraction);
        if (taken.IsEmpty) { return taken; }
        energy -= taken.HeatCapacity * taken.Temperature;
        double after = before - taken.IsochoricHeatCapacity;
        if (after > 0.0) { Temperature = (float)Math.Max(1.0, energy / after); }
        OnChanged();
        return taken;
    }

    /// <summary>
    /// Draws <paramref name="liters"/> through an opening: liquid first (up to <paramref name="liquidAvailable"/>),
    /// then gas, taken by its share of the gas space.
    /// </summary>
    public FluidPacket TakeVolume(double liters, double liquidAvailable = double.PositiveInfinity)
    {
        var packet = new FluidPacket();
        double liquid = Math.Min(liters, Math.Min(liquidAvailable, LiquidVolume));
        if (liquid > 0.0) { packet.Liquid.Merge(TakeLiquid(liquid)); }
        double gas = liters - liquid;
        if (gas > 0.0 && GasVolumeLiters > 0.0) { packet.Gas.Merge(TakeGas(gas / GasVolumeLiters)); }
        return packet;
    }

    /// <summary>Moves every fluid part of the way toward phase equilibrium.</summary>
    /// <returns>Moles that changed phase.</returns>
    public double UpdatePhases(float deltaTime)
    {
        if (IsEmpty || Temperature <= 0.0f) { return 0.0; }
        double rate = Math.Min(1.0, deltaTime * PhaseRate);
        double gasVolume = GasVolumeLiters / 1000.0;
        double moved = 0.0;

        var types = Liquids.Moles.Keys.Union(Gases.Moles.Keys).ToList();
        foreach (FluidType type in types)
        {
            double liquid = Liquids.GetMoles(type), gas = Gases.GetMoles(type);
            double total = liquid + gas;
            if (total <= 0.0) { continue; }

            double target = EquilibriumGas(type, total, Liquids.TotalMoles - liquid, gasVolume);
            double change = (target - gas) * rate;

            // Boiling cools and condensing warms; limit the swing per step. At constant volume the vapor doesn't
            // push anything aside, so the energy is the latent heat less the expansion work (RT per mole).
            double latent = Math.Max(0.0, type.LatentHeatAt(Temperature) - GasConstant * Temperature);
            double heatCapacity = HeatCapacity;
            if (latent > 0.0 && heatCapacity > 0.0)
            {
                double maxChange = MaxPhaseTemperatureStep * heatCapacity / latent;
                change = Math.Clamp(change, -maxChange, maxChange);
            }
            change = Math.Clamp(change, -gas, liquid);
            if (Math.Abs(change) < 1e-9) { continue; }

            if (change > 0.0)
            {
                Liquids.Remove(type, change);
                Gases.Add(type, change);
            }
            else
            {
                Gases.Remove(type, -change);
                Liquids.Add(type, -change);
            }
            if (heatCapacity > 0.0)
            {
                Temperature = (float)Math.Max(1.0, Temperature - change * latent / heatCapacity);
            }
            moved += Math.Abs(change);
        }
        if (moved > 0.0) { OnChanged(); }
        return moved;
    }

    /// <summary>
    /// Moles of a fluid in the gas phase at equilibrium, with <paramref name="total"/> moles of it in the vessel and
    /// <paramref name="otherLiquid"/> moles of other liquids it dissolves into. Solves
    /// n_gas·RT/V = (n_liquid / (otherLiquid + n_liquid))·p_vap for n_gas.
    /// </summary>
    private double EquilibriumGas(FluidType type, double total, double otherLiquid, double gasVolume)
    {
        double vaporPressure = type.VaporPressure(Temperature);
        if (double.IsPositiveInfinity(vaporPressure)) { return total; }
        if (vaporPressure <= 0.0) { return 0.0; }
        double a = GasConstant * Temperature / gasVolume;
        double b = a * (otherLiquid + total) + vaporPressure;
        double discriminant = Math.Max(0.0, b * b - 4.0 * a * vaporPressure * total);
        // Smaller root of a·n² - b·n + p·total = 0, in a form that stays accurate when a is small.
        return Math.Clamp(2.0 * vaporPressure * total / (b + Math.Sqrt(discriminant)), 0.0, total);
    }

    public void ReplaceWith(float temperature, IEnumerable<(Identifier, double)> liquids, IEnumerable<(Identifier, double)> gases)
    {
        Liquids.Clear();
        Gases.Clear();
        Temperature = temperature;
        foreach (var (id, moles) in liquids) { if (FluidTypes.TryGet(id, out var t)) { Liquids.Add(t, moles); } }
        foreach (var (id, moles) in gases) { if (FluidTypes.TryGet(id, out var t)) { Gases.Add(t, moles); } }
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
        msg.WriteSingle(Temperature);
        WritePool(msg, Liquids);
        WritePool(msg, Gases);
    }

    public void Read(IReadMessage msg)
    {
        Liquids.Clear();
        Gases.Clear();
        Temperature = msg.ReadSingle();
        ReadPool(msg, Liquids);
        ReadPool(msg, Gases);
    }

    private static void WritePool(IWriteMessage msg, FluidMixture pool)
    {
        msg.WriteVariableUInt32((uint)pool.Moles.Count);
        foreach (var (type, moles) in pool.Moles)
        {
            msg.WriteIdentifier(type.Identifier);
            msg.WriteDouble(moles);
        }
    }

    private static void ReadPool(IReadMessage msg, FluidMixture pool)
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
