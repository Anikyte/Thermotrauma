namespace Thermotrauma.Fluids;

[Flags]
public enum PhaseMask : byte
{
    None = 0,
    Liquid = 1,
    Gas = 2,
    Both = Liquid | Gas
}

public static class PhaseMasks
{
    /// <summary>Parses "liquid", "gas" or "both" (anything else).</summary>
    public static PhaseMask Parse(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "liquid" => PhaseMask.Liquid,
        "gas" => PhaseMask.Gas,
        _ => PhaseMask.Both
    };
}

/// <summary>
/// Fluid held inside an inline device on its way through, with a ledger of the volume each phase was drawn as.
/// </summary>
public sealed class FluidChamber
{
    public FluidPacket Contents { get; } = new();

    private double liquidLiters, gasLiters;

    public double Liters => liquidLiters + gasLiters;

    public bool IsEmpty => Contents.IsEmpty;

    public double Available(PhaseMask phases)
        => ((phases & PhaseMask.Liquid) != 0 ? liquidLiters : 0.0) + ((phases & PhaseMask.Gas) != 0 ? gasLiters : 0.0);

    public void Insert(FluidPacket fluid, double liters)
    {
        double liquid = fluid.Gas.IsEmpty ? liters : Math.Min(liters, fluid.Liquid.TotalLiquidVolume);
        liquidLiters += liquid;
        gasLiters += liters - liquid;
        Contents.Merge(fluid);
    }

    /// <summary>Removes up to <paramref name="liters"/> of the given phases, each phase in proportion to its volume.</summary>
    /// <returns>The fluid and the volume it was held as.</returns>
    public (FluidPacket Fluid, double Liters) Extract(double liters, PhaseMask phases)
    {
        var result = new FluidPacket();
        bool liquid = (phases & PhaseMask.Liquid) != 0, gas = (phases & PhaseMask.Gas) != 0;
        double available = Available(phases);
        if (available <= 0.0)
        {
            // Rounding can leave fluid with no volume on the ledger; let it go with whatever's asked.
            if (liquid) { result.Liquid.Merge(Contents.Liquid); }
            if (gas) { result.Gas.Merge(Contents.Gas); }
            return (result, 0.0);
        }
        double fraction = Math.Min(1.0, liters / available);
        double moved = 0.0;
        if (liquid)
        {
            result.Liquid.Merge(Contents.Liquid.ExtractFraction(fraction));
            moved += liquidLiters * fraction;
            liquidLiters = Contents.Liquid.IsEmpty ? 0.0 : liquidLiters * (1.0 - fraction);
        }
        if (gas)
        {
            result.Gas.Merge(Contents.Gas.ExtractFraction(fraction));
            moved += gasLiters * fraction;
            gasLiters = Contents.Gas.IsEmpty ? 0.0 : gasLiters * (1.0 - fraction);
        }
        return (result, moved);
    }
}

/// <summary>
/// A lump of metal fluid passes through, like a heat exchanger's core or a radiator's fins. Each bit of fluid that
/// passes moves part of the way to the metal's temperature; the metal takes or gives the heat.
/// </summary>
public sealed class ThermalMass
{
    /// <summary>J/K.</summary>
    public double HeatCapacity;

    public float Temperature = FluidNetwork.AmbientTemperature;

    /// <summary>Moves <paramref name="fluid"/> <paramref name="effectiveness"/> (0-1) of the way to where the two would settle.</summary>
    /// <returns>Heat given to the fluid, J.</returns>
    public double Exchange(FluidPacket fluid, double effectiveness)
    {
        double capacity = fluid.HeatCapacity;
        if (capacity <= 0.0 || HeatCapacity <= 0.0) { return 0.0; }
        double heat = effectiveness * (Temperature - fluid.Temperature) * capacity * HeatCapacity / (capacity + HeatCapacity);
        fluid.AddHeat(heat);
        Temperature = (float)Math.Max(1.0, Temperature - heat / HeatCapacity);
        return heat;
    }

    /// <summary>Exchanges heat with a pool at <paramref name="conductance"/> W/K, never past equal temperatures.</summary>
    public void Conduct(FluidVessel vessel, Phase phase, double conductance, float deltaTime)
    {
        double other = vessel.HeatCapacityOf(phase);
        if (other <= 0.0 || HeatCapacity <= 0.0) { return; }
        double difference = vessel.TemperatureOf(phase) - Temperature;
        double limit = Math.Abs(difference) * HeatCapacity * other / (HeatCapacity + other);
        double heat = Math.Clamp(conductance * difference * deltaTime, -limit, limit);
        if (heat == 0.0) { return; }
        Temperature = (float)Math.Max(1.0, Temperature + heat / HeatCapacity);
        vessel.AddHeat(phase, -heat);
    }

    /// <summary>Exchanges heat with the sea at <paramref name="conductance"/> W/K.</summary>
    public void ConductToSea(double conductance, float deltaTime)
    {
        if (HeatCapacity <= 0.0) { return; }
        double difference = FluidNetwork.AmbientTemperature - Temperature;
        double heat = Math.Clamp(conductance * difference * deltaTime, -Math.Abs(difference) * HeatCapacity, Math.Abs(difference) * HeatCapacity);
        Temperature = (float)Math.Max(1.0, Temperature + heat / HeatCapacity);
    }
}
