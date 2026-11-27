using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// A sealed, rigid container. Until phase changes exist, the space above the liquid holds no gas, so the pressure
/// at its ports is the weight of the liquid, and once full it climbs steeply as liquid is forced in.
/// Ports are at the bottom.
/// </summary>
public partial class FluidContainer
{
    /// <summary>How fast pressure climbs once the container is overfilled: Pa per 100% of excess volume.</summary>
    public const double BulkModulus = 1.0e8;

    /// <summary>Pressure at the ports, Pa.</summary>
    public double Pressure => PressureAtVolume(Contents.TotalLiquidVolume);

    /// <summary>Liquid density in kg/m³ (g/L), or the sea fluid's when empty.</summary>
    private double Density
    {
        get
        {
            double volume = Contents.TotalLiquidVolume;
            return volume > 0.0 ? Contents.TotalMass / volume : FluidNetwork.SeaFluid.Density * 1000.0;
        }
    }

    /// <summary>Pressure at the bottom when exactly full.</summary>
    private double FullPressure => Density * FluidEnvironment.Gravity * item.Rect.Height * Physics.DisplayToRealWorldRatio;

    private double PressureAtVolume(double liters)
    {
        if (Capacity <= 0.0f) { return 0.0; }
        return liters <= Capacity
            ? FullPressure * liters / Capacity
            : FullPressure + BulkModulus * (liters - Capacity) / Capacity;
    }

    private double VolumeAtPressure(double pressure)
    {
        double full = FullPressure;
        if (pressure <= 0.0) { return 0.0; }
        return pressure <= full && full > 0.0
            ? Capacity * pressure / full
            : Capacity + Capacity * (pressure - full) / BulkModulus;
    }

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = Pressure;
        conductance = FlowConductance * FluidNetwork.PerKilopascal;
        return true;
    }

    public double MaxOutflow(Connection port, double targetPressure)
        => Math.Clamp(Contents.TotalLiquidVolume - VolumeAtPressure(targetPressure), 0.0, Contents.TotalLiquidVolume);

    public double MaxInflow(Connection port, double targetPressure)
        => Math.Max(0.0, VolumeAtPressure(targetPressure) - Contents.TotalLiquidVolume);

    public FluidMixture Extract(Connection port, double liters)
    {
        FluidMixture taken = Contents.ExtractVolume(liters);
        if (!taken.IsEmpty) { OnContentsChanged(); }
        return taken;
    }

    public void Insert(Connection port, FluidMixture fluid)
    {
        Contents.Merge(fluid);
        OnContentsChanged();
    }
}
