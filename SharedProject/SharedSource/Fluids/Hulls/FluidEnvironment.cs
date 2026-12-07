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

    /// <summary>Whether an opening at the given height is in the hull's gas rather than under its liquid.</summary>
    public static bool InGas(Hull hull, float worldY) => worldY >= hull.WorldSurface;

    /// <summary>
    /// The pool of a hull that something at the given height exchanges heat with: the liquid if it's submerged, the
    /// gas otherwise, or the other one if that's empty. Null outside or in an empty hull.
    /// </summary>
    public static (HullFluids Room, Phase Phase)? SurroundingPool(Hull? hull, float worldY)
    {
        if (hull == null) { return null; }
        HullFluids room = HullFluids.Get(hull);
        Phase phase = InGas(hull, worldY) ? Phase.Gas : Phase.Liquid;
        if (room.HeatCapacityOf(phase) <= 0.0) { phase = phase == Phase.Gas ? Phase.Liquid : Phase.Gas; }
        if (room.HeatCapacityOf(phase) <= 0.0) { return null; }
        return (room, phase);
    }

    /// <summary>Adds heat (J; negative removes it) to the pool around an item. Outside, the sea takes it without warming.</summary>
    public static void HeatSurroundings(Item item, double joules)
    {
        if (SurroundingPool(item.CurrentHull, item.WorldPosition.Y) is var (room, phase)) { room.AddHeat(phase, joules); }
    }

    /// <summary>
    /// Draws the given phases through an opening at the given height: liquid above it first, then the hull's gas if
    /// the opening is above the surface. Outside, it's sea fluid at sea temperature.
    /// </summary>
    public static FluidPacket Take(Hull? hull, float worldY, double liters, PhaseMask phases = PhaseMask.Both)
    {
        if (hull != null && !InGas(hull, worldY)) { phases &= ~PhaseMask.Gas; }
        if (phases == PhaseMask.None) { return new FluidPacket(); }
        if (hull == null)
        {
            if ((phases & PhaseMask.Liquid) == 0) { return new FluidPacket(); }
            var sea = new FluidMixture { Temperature = FluidNetwork.AmbientTemperature };
            sea.Add(FluidNetwork.SeaFluid, liters * FluidNetwork.SeaFluid.MolesPerLiter);
            return FluidPacket.OfLiquid(sea);
        }
        HullFluids fluids = HullFluids.Get(hull);
        if ((phases & PhaseMask.Gas) != 0) { fluids.ReconcileOxygen(); }
        FluidPacket taken = fluids.TakeVolume(liters, AvailableLiquid(hull, worldY), phases);
        if (!taken.Liquid.IsEmpty) { SyncWater(hull); }
        if (!taken.Gas.IsEmpty) { fluids.WriteOxygen(); }
        OxygenLedger.RecordOutOfRoom(taken);
        return taken;
    }

    /// <summary>
    /// Liters of the given phases that can be drawn at the given height before the pressure there falls to
    /// <paramref name="targetPressure"/>: the liquid above it, plus as much gas as can expand out if it's above the
    /// surface.
    /// </summary>
    public static double AvailableVolume(Hull? hull, float worldY, double targetPressure, PhaseMask phases = PhaseMask.Both)
    {
        bool liquid = (phases & PhaseMask.Liquid) != 0;
        if (hull == null) { return liquid ? double.PositiveInfinity : 0.0; }
        HullFluids fluids = HullFluids.Get(hull);
        double gas = 0.0, pressure = fluids.Pressure;
        if ((phases & PhaseMask.Gas) != 0 && InGas(hull, worldY) && pressure > targetPressure && pressure > 0.0)
        {
            gas = fluids.GasVolumeLiters * (1.0 - Math.Max(targetPressure, 0.0) / pressure);
        }
        return (liquid ? AvailableLiquid(hull, worldY) : 0.0) + gas;
    }

    /// <summary>Releases fluid into the hull (keeping vanilla water and oxygen in step), or into the sea, where it's lost.</summary>
    public static void Add(Hull? hull, FluidPacket fluid)
    {
        OxygenLedger.RecordIntoRoom(fluid, sea: hull == null);
        if (hull == null)
        {
            fluid.Clear();
            return;
        }
        HullFluids fluids = HullFluids.Get(hull);
        bool liquid = !fluid.Liquid.IsEmpty, gas = !fluid.Gas.IsEmpty;
        // Apply vanilla's pending oxygen changes (breathing) first, or writing oxygen back would undo them.
        if (gas) { fluids.ReconcileOxygen(); }
        fluids.Add(fluid);
        if (liquid) { SyncWater(hull); }
        if (gas) { fluids.WriteOxygen(); }
    }

    public static void AddLiquid(Hull? hull, FluidMixture liquid) => Add(hull, FluidPacket.OfLiquid(liquid));

    public static void AddGas(Hull? hull, FluidMixture gas)
    {
        var packet = new FluidPacket();
        packet.Gas.Merge(gas);
        Add(hull, packet);
    }

    /// <summary>Takes a fraction of the hull's gas. Outside there's no gas to take.</summary>
    public static FluidMixture TakeGas(Hull? hull, double fraction)
    {
        if (hull == null) { return new FluidMixture(); }
        HullFluids fluids = HullFluids.Get(hull);
        fluids.ReconcileOxygen();
        FluidMixture taken = fluids.TakeGas(fraction);
        fluids.WriteOxygen();
        if (OxygenLedger.Enabled) { OxygenLedger.OutOfRoomsToPipes += taken.GetMoles(FluidTypes.Oxygen); }
        return taken;
    }

    /// <summary>Sets vanilla water to the hull's liquid pool.</summary>
    private static void SyncWater(Hull hull)
        => hull.WaterVolume = (float)(HullFluids.Get(hull).LiquidVolume / FluidNetwork.LitersPerHullUnit);
}
