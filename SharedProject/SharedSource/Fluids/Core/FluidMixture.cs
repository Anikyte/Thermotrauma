using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// A mixture of fluids, tracked as moles per fluid type, at a single temperature.
/// </summary>
public class FluidMixture
{
    private const double Epsilon = 1e-6;

    private readonly Dictionary<FluidType, double> moles = new();

    /// <summary>Kelvin.</summary>
    public float Temperature { get; set; }

    public IReadOnlyDictionary<FluidType, double> Moles => moles;

    public bool IsEmpty => moles.Count == 0;

    public double TotalMoles => moles.Values.Sum();
    public double TotalMass => moles.Keys.Sum(GetMass);
    public double TotalLiquidVolume => moles.Keys.Sum(GetLiquidVolume);

    public double GetMoles(FluidType type) => moles.TryGetValue(type, out double n) ? n : 0.0;

    /// <summary>Grams.</summary>
    public double GetMass(FluidType type) => GetMoles(type) * type.MolarMass;

    /// <summary>Liters, assuming the fluid is condensed.</summary>
    public double GetLiquidVolume(FluidType type) => GetMoles(type) / type.MolesPerLiter;

    /// <summary>Heat capacity of the whole mixture in J/K (at constant pressure, for gases).</summary>
    public double HeatCapacity => moles.Keys.Sum(type => GetMass(type) * type.SpecificHeat);

    /// <summary>Heat capacity in J/K at constant volume, treating the mixture as an ideal gas.</summary>
    public double IsochoricHeatCapacity => moles.Sum(kvp => kvp.Value * kvp.Key.MolarIsochoricHeatCapacity);

    /// <summary>Adds fluid at the mixture's current temperature.</summary>
    public void Add(FluidType type, double amount)
    {
        if (amount <= 0.0) { return; }
        moles[type] = GetMoles(type) + amount;
    }

    /// <summary>Adds fluid at the given temperature, mixing temperatures by heat capacity.</summary>
    public void Add(FluidType type, double amount, float temperature)
    {
        if (amount <= 0.0) { return; }
        double existing = HeatCapacity;
        double incoming = amount * type.MolarMass * type.SpecificHeat;
        Temperature = existing <= 0.0
            ? temperature
            : (float)((existing * Temperature + incoming * temperature) / (existing + incoming));
        Add(type, amount);
    }

    /// <returns>The amount actually removed.</returns>
    public double Remove(FluidType type, double amount)
    {
        if (amount <= 0.0 || !moles.TryGetValue(type, out double current)) { return 0.0; }
        double removed = Math.Min(amount, current);
        Set(type, current - removed);
        return removed;
    }

    public void Set(FluidType type, double amount)
    {
        if (amount <= Epsilon) { moles.Remove(type); }
        else { moles[type] = amount; }
    }

    public void Clear() => moles.Clear();

    /// <summary>Removes the given fraction of every fluid and returns it as a new mixture at this temperature.</summary>
    public FluidMixture ExtractFraction(double fraction)
    {
        var result = new FluidMixture { Temperature = Temperature };
        fraction = Math.Clamp(fraction, 0.0, 1.0);
        if (fraction <= 0.0) { return result; }
        foreach (var type in moles.Keys.ToList())
        {
            double amount = moles[type] * fraction;
            result.Add(type, amount);
            Set(type, moles[type] - amount);
        }
        return result;
    }

    /// <summary>
    /// Removes up to <paramref name="liters"/> of liquid volume, proportionally across all fluids
    /// (or only <paramref name="filter"/> if given), and returns it as a new mixture at this temperature.
    /// </summary>
    public FluidMixture ExtractVolume(double liters, FluidType? filter = null)
    {
        if (filter != null)
        {
            var result = new FluidMixture { Temperature = Temperature };
            result.Add(filter, Remove(filter, liters * filter.MolesPerLiter));
            return result;
        }
        double total = TotalLiquidVolume;
        return total <= 0.0 ? new FluidMixture { Temperature = Temperature } : ExtractFraction(liters / total);
    }

    /// <summary>Moves everything from <paramref name="other"/> into this mixture, mixing temperatures by heat capacity.</summary>
    public void Merge(FluidMixture other)
    {
        if (other.IsEmpty) { return; }
        double existing = HeatCapacity;
        double incoming = other.HeatCapacity;
        if (existing + incoming > 0.0)
        {
            Temperature = (float)((existing * Temperature + incoming * other.Temperature) / (existing + incoming));
        }
        foreach (var (type, amount) in other.moles) { Add(type, amount); }
        other.Clear();
    }

    /// <summary>Colors of the contents, blended by liquid volume.</summary>
    public Color Color
    {
        get
        {
            double total = TotalLiquidVolume;
            if (total <= 0.0) { return Color.Transparent; }
            Vector4 sum = Vector4.Zero;
            foreach (var type in moles.Keys)
            {
                sum += type.Color.ToVector4() * (float)(GetLiquidVolume(type) / total);
            }
            return new Color(sum);
        }
    }
}
