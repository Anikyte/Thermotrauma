namespace Thermotrauma.Fluids;

/// <summary>
/// A closed tank inside a device, with the same pressures as a closed FluidContainer: the top sits at the gas
/// pressure, the bottom adds the weight of the liquid, and once it's packed full of liquid the pressure climbs
/// steeply. Gas is drawn from the top, liquid from the bottom.
/// </summary>
public sealed class Reservoir : FluidVessel
{
    /// <summary>Volume, L.</summary>
    public double Capacity;

    /// <summary>Height, m. Sets how much the liquid's weight adds at the bottom.</summary>
    public double Height = 1.0;

    /// <summary>Raised when the contents change noticeably, for syncing.</summary>
    public Action? Changed;

    public Reservoir(double capacity)
    {
        Capacity = capacity;
        Temperature = FluidNetwork.AmbientTemperature;
    }

    public override double VolumeLiters => Capacity;

    protected override void OnChanged() => Changed?.Invoke();

    /// <summary>Liquid volume relative to capacity, 0-1.</summary>
    public double FillRatio => LiquidFraction;

    /// <summary>Pressure at the top, Pa.</summary>
    public double TopPressure => Pressure + OverfillPressure;

    /// <summary>Pressure at the bottom, Pa.</summary>
    public double BottomPressure => TopPressure + FullPressure * Math.Min(LiquidVolume, Capacity) / Math.Max(Capacity, 1e-6);

    private double OverfillPressure
        => Capacity <= 0.0 ? 0.0 : FluidContainer.BulkModulus * Math.Max(0.0, LiquidVolume - Capacity) / Capacity;

    /// <summary>Weight of the liquid at the bottom when exactly full, Pa.</summary>
    private double FullPressure
    {
        get
        {
            double volume = LiquidVolume;
            return volume > 0.0 ? Liquids.TotalMass / volume * FluidEnvironment.Gravity * Height : 0.0;
        }
    }

    /// <summary>How much the gas pressure changes per liter added or removed, Pa/L.</summary>
    private double GasStiffness(double pressure) => Math.Max(pressure, 0.0) / Math.Max(GasVolumeLiters, 1e-6);

    private double OverfillStiffness => LiquidVolume >= Capacity && Capacity > 0.0 ? FluidContainer.BulkModulus / Capacity : 0.0;

    /// <summary>Liters that can come in at the top before it reaches <paramref name="targetPressure"/>.</summary>
    public double MaxInflow(double targetPressure)
    {
        double stiffness = GasStiffness(Math.Max(targetPressure, Pressure)) + OverfillStiffness;
        if (stiffness <= 0.0) { return double.PositiveInfinity; }
        return Math.Max(0.0, (targetPressure - TopPressure) / stiffness);
    }

    /// <summary>
    /// Liters of the given phases that can leave before the outlet falls to <paramref name="targetPressure"/>: from
    /// the bottom if liquid is drawn, otherwise from the top.
    /// </summary>
    public double MaxOutflow(double targetPressure, PhaseMask phases)
    {
        bool liquid = (phases & PhaseMask.Liquid) != 0, gas = (phases & PhaseMask.Gas) != 0;
        double available = (liquid ? LiquidVolume : 0.0) + (gas && !Gases.IsEmpty ? GasVolumeLiters : 0.0);
        if (available <= 0.0) { return 0.0; }
        double pressure = liquid ? BottomPressure : TopPressure;
        double stiffness = GasStiffness(Pressure) + OverfillStiffness +
            (liquid && LiquidVolume > 0.0 && Capacity > 0.0 ? FullPressure / Capacity : 0.0);
        if (stiffness <= 0.0) { return available; }
        return Math.Clamp((pressure - targetPressure) / stiffness, 0.0, available);
    }

    /// <summary>Moles of gas it can still take before its gas reaches <paramref name="pressure"/> (Pa) at <paramref name="temperature"/>.</summary>
    public double GasHeadroom(double pressure, float temperature)
    {
        float t = Gases.IsEmpty ? temperature : GasTemperature;
        double full = pressure * (GasVolumeLiters / 1000.0) / (GasConstant * Math.Max(t, 1.0f));
        return Math.Max(0.0, full - Gases.TotalMoles);
    }

    public void Clear()
    {
        Liquids.Clear();
        Gases.Clear();
    }
}
