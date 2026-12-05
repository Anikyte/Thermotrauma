namespace Thermotrauma.Fluids;

/// <summary>Fluid on the move through pipes: some liquid and some gas.</summary>
public sealed class FluidPacket
{
    public FluidMixture Liquid { get; } = new();
    public FluidMixture Gas { get; } = new();

    public bool IsEmpty => Liquid.IsEmpty && Gas.IsEmpty;

    public double HeatCapacity => Liquid.HeatCapacity + Gas.HeatCapacity;

    /// <summary>Temperature of the whole packet, mixing both phases by heat capacity.</summary>
    public float Temperature
    {
        get
        {
            double l = Liquid.HeatCapacity, g = Gas.HeatCapacity;
            if (l + g <= 0.0) { return Liquid.IsEmpty ? Gas.Temperature : Liquid.Temperature; }
            return (float)((l * Liquid.Temperature + g * Gas.Temperature) / (l + g));
        }
        set
        {
            Liquid.Temperature = value;
            Gas.Temperature = value;
        }
    }

    /// <summary>Adds heat (J; negative removes it), leaving both phases at one temperature.</summary>
    public void AddHeat(double joules)
    {
        double capacity = HeatCapacity;
        if (capacity <= 0.0 || joules == 0.0) { return; }
        Temperature = (float)Math.Max(1.0, Temperature + joules / capacity);
    }

    public void Merge(FluidPacket other)
    {
        Liquid.Merge(other.Liquid);
        Gas.Merge(other.Gas);
    }

    /// <summary>A copy that leaves this packet as it is.</summary>
    public FluidPacket Copy()
    {
        var result = new FluidPacket();
        result.Liquid.Temperature = Liquid.Temperature;
        result.Gas.Temperature = Gas.Temperature;
        foreach (var (type, moles) in Liquid.Moles) { result.Liquid.Add(type, moles); }
        foreach (var (type, moles) in Gas.Moles) { result.Gas.Add(type, moles); }
        return result;
    }

    public FluidPacket ExtractFraction(double fraction)
    {
        var result = new FluidPacket();
        result.Liquid.Merge(Liquid.ExtractFraction(fraction));
        result.Gas.Merge(Gas.ExtractFraction(fraction));
        return result;
    }

    public void Clear()
    {
        Liquid.Clear();
        Gas.Clear();
    }

    public static FluidPacket OfLiquid(FluidMixture liquid)
    {
        var packet = new FluidPacket();
        packet.Liquid.Merge(liquid);
        return packet;
    }
}
