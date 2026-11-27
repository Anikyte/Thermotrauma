using Barotrauma;

namespace Thermotrauma.Fluids;

/// <summary>
/// The surroundings of a point in the world: the liquid and gas of a hull, or the open sea outside.
/// </summary>
public static class FluidEnvironment
{
    /// <summary>Titan's surface gravity, m/s².</summary>
    public const double Gravity = 1.352;

    /// <summary>Atmospheric pressure at Titan's sea surface, Pa.</summary>
    public const double SurfacePressure = 146700.0;

    /// <summary>
    /// Depth below the sea surface in meters, as shown on the nav terminal. Without a level (sub editor test mode),
    /// it's the distance below the world origin, like vanilla's sonar falls back to.
    /// </summary>
    public static double DepthAt(float worldY)
        => Math.Max(0.0, Level.Loaded?.GetRealWorldDepth(worldY) ?? -worldY * Physics.DisplayToRealWorldRatio);

    /// <summary>Pressure of the sea at the given world height, Pa.</summary>
    public static double SeaPressureAt(float worldY)
        => SurfacePressure + FluidNetwork.SeaFluid.Density * 1000.0 * Gravity * DepthAt(worldY);

    /// <summary>Pressure at a point: hydrostatic pressure in a hull's liquid, its gas pressure above, or the sea outside.</summary>
    public static double PressureAt(Hull? hull, float worldY)
        => hull == null ? SeaPressureAt(worldY) : HullFluids.Get(hull).PressureAt(worldY);

    /// <summary>Liters of liquid that can be drawn from the point: whatever lies above it.</summary>
    public static double AvailableLiquid(Hull? hull, float worldY)
    {
        if (hull == null) { return double.PositiveInfinity; }
        double depth = hull.WorldSurface - Math.Max(worldY, hull.WorldRect.Y - hull.WorldRect.Height);
        if (depth <= 0.0) { return 0.0; }
        double above = depth * hull.WorldRect.Width * FluidNetwork.LitersPerHullUnit;
        return Math.Min(above, HullFluids.Get(hull).Liquids.TotalLiquidVolume);
    }

    /// <summary>Liters of liquid the point can take before its hull is full.</summary>
    public static double FreeVolume(Hull? hull)
        => hull == null ? double.PositiveInfinity : Math.Max(0.0, (hull.Volume - hull.WaterVolume) * FluidNetwork.LitersPerHullUnit);

    /// <summary>Removes liquid from the hull (keeping vanilla water in step), or draws sea fluid.</summary>
    public static FluidMixture TakeLiquid(Hull? hull, double liters)
    {
        if (hull == null)
        {
            var sea = new FluidMixture { Temperature = FluidNetwork.AmbientTemperature };
            sea.Add(FluidNetwork.SeaFluid, liters * FluidNetwork.SeaFluid.MolesPerLiter);
            return sea;
        }
        FluidMixture taken = HullFluids.Get(hull).TakeLiquid(liters);
        hull.WaterVolume -= (float)(taken.TotalLiquidVolume / FluidNetwork.LitersPerHullUnit);
        return taken;
    }

    /// <summary>Adds liquid to the hull (keeping vanilla water in step), or dumps it into the sea.</summary>
    public static void AddLiquid(Hull? hull, FluidMixture fluid)
    {
        if (hull == null)
        {
            fluid.Clear();
            return;
        }
        double liters = fluid.TotalLiquidVolume;
        HullFluids fluids = HullFluids.Get(hull);
        fluids.AddToPool(fluids.Liquids, fluid);
        hull.WaterVolume += (float)(liters / FluidNetwork.LitersPerHullUnit);
    }
}
