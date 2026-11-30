using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// Pressure in the tank. The top sees the gas pressure (the surroundings' if open); the bottom adds the weight of
/// the liquid. A closed tank completely full of liquid resists further filling steeply.
/// </summary>
public partial class FluidContainer
{
    /// <summary>How fast pressure climbs once a closed tank is overfilled with liquid: Pa per 100% of excess volume.</summary>
    public const double BulkModulus = 1.0e8;

    /// <summary>Pressure of the surroundings at the top of the tank, Pa.</summary>
    private double AmbientPressure => FluidEnvironment.PressureAt(item.CurrentHull, item.WorldRect.Y);

    /// <summary>Pressure on top of the liquid, Pa.</summary>
    public double HeadspacePressure => open ? AmbientPressure : contents.Pressure;

    /// <summary>Pressure at the top (fluid_in), Pa.</summary>
    public double TopPressure => HeadspacePressure + OverfillPressure;

    /// <summary>Pressure at the bottom (fluid_out), Pa.</summary>
    public double Pressure => TopPressure + FullPressure * Math.Min(contents.LiquidVolume, Capacity) / Math.Max(Capacity, 1e-6f);

    private double OverfillPressure
        => open || Capacity <= 0.0f ? 0.0 : BulkModulus * Math.Max(0.0, contents.LiquidVolume - Capacity) / Capacity;

    /// <summary>Liquid density in kg/m³ (g/L), or the sea fluid's when empty.</summary>
    private double Density
    {
        get
        {
            double volume = contents.LiquidVolume;
            return volume > 0.0 ? contents.Liquids.TotalMass / volume : FluidNetwork.SeaFluid.Density * 1000.0;
        }
    }

    /// <summary>Weight of the liquid at the bottom when exactly full.</summary>
    private double FullPressure => Density * FluidEnvironment.Gravity * item.Rect.Height * Physics.DisplayToRealWorldRatio;

    /// <summary>How much the gas pressure changes per liter added or removed, Pa/L. Zero when open.</summary>
    private double GasStiffness(double pressure)
        => open ? 0.0 : Math.Max(pressure, 0.0) / Math.Max(contents.GasVolumeLiters, 1e-6);

    private double OverfillStiffness
        => !open && contents.LiquidVolume >= Capacity && Capacity > 0.0f ? BulkModulus / Capacity : 0.0;

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        conductance = FlowConductance * FluidNetwork.PerKilopascal;
        switch (port.Name)
        {
            case InPort:
                pressure = TopPressure;
                return true;
            case OutPort:
                pressure = Pressure;
                return true;
            default:
                pressure = 0.0;
                return false;
        }
    }

    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases)
    {
        if (port.Name != OutPort) { return 0.0; }
        double available = ((phases & PhaseMask.Liquid) != 0 ? contents.LiquidVolume : 0.0) +
            ((phases & PhaseMask.Gas) != 0 && !contents.Gases.IsEmpty ? contents.GasVolumeLiters : 0.0);
        double stiffness = GasStiffness(contents.Pressure) + OverfillStiffness +
            (contents.LiquidVolume > 0.0 && Capacity > 0.0f ? FullPressure / Capacity : 0.0);
        if (stiffness <= 0.0) { return available; }
        return Math.Clamp((Pressure - targetPressure) / stiffness, 0.0, available);
    }

    public double MaxInflow(Connection port, double targetPressure)
    {
        if (port.Name != InPort) { return 0.0; }
        // Open, anything beyond capacity just spills out.
        if (open) { return double.PositiveInfinity; }
        double stiffness = GasStiffness(Math.Max(targetPressure, contents.Pressure)) + OverfillStiffness;
        if (stiffness <= 0.0) { return double.PositiveInfinity; }
        return Math.Max(0.0, (targetPressure - TopPressure) / stiffness);
    }

    public FluidPacket Extract(Connection port, double liters, PhaseMask phases) => contents.TakeVolume(liters, phases: phases);

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        contents.Add(fluid);
        Overflow();
    }

    /// <summary>An open tank spills whatever liquid is beyond capacity into its surroundings.</summary>
    private void Overflow()
    {
        double excess = contents.LiquidVolume - Capacity;
        if (!open || excess <= 0.0) { return; }
        FluidEnvironment.AddLiquid(item.CurrentHull, contents.TakeLiquid(excess));
    }
}
