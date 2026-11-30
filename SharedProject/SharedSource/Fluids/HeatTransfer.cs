using System.Runtime.CompilerServices;
using Barotrauma;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Slow heat conduction: between hulls that share a wall, from hulls to the sea through walls that face no other
/// hull, and between tanks and their surroundings. Each part of a wall conducts to whichever pool touches it: the
/// liquid below the surface, the gas above it.
/// </summary>
public static class HeatTransfer
{
    /// <summary>W per m² per K through a hull wall. Low: walls are insulated.</summary>
    public const double WallConductance = 5.0;

    /// <summary>W per m² per K through a tank's shell in gas.</summary>
    public const double TankConductance = 5.0;

    /// <summary>W per m² per K through a submerged tank's shell: liquid carries heat away far better than gas.</summary>
    public const double SubmergedTankConductance = 50.0;

    /// <summary>Walls up to this far apart (px) count as shared, to bridge the wall's thickness.</summary>
    private const float AdjacencyTolerance = 64.0f;

    /// <summary>Hulls are treated as 1 m deep, matching the hull volume conversion.</summary>
    private const double Depth = 1.0;

    /// <summary>A hull at least this full has liquid against its ceiling.</summary>
    private const double FullFraction = 0.99;

    private enum Side { Beside, Above, Below }

    /// <summary>
    /// A wall shared with another hull. Beside: the vertical span (Min to Max, local px) both share. Above/Below: the
    /// other hull is above or below, sharing Max - Min px of ceiling or floor.
    /// </summary>
    private readonly record struct Contact(Hull Other, Side Side, double Min, double Max);

    private sealed class Contacts
    {
        public Rectangle Rect;
        public readonly List<Contact> Neighbours = new();
        /// <summary>Exposed lengths in px.</summary>
        public double Top, Bottom, Sides;
    }

    private static readonly ConditionalWeakTable<Hull, Contacts> contacts = new();
    private static int cachedHullCount = -1;

    public static void Update(float deltaTime)
    {
        if (Hull.HullList.Count != cachedHullCount)
        {
            contacts.Clear();
            cachedHullCount = Hull.HullList.Count;
        }
        foreach (Hull hull in Hull.HullList)
        {
            if (hull.Removed) { continue; }
            Contacts c = GetContacts(hull);
            HullFluids fluids = HullFluids.Get(hull);
            foreach (Contact contact in c.Neighbours)
            {
                // Each pair once.
                if (contact.Other.ID <= hull.ID || contact.Other.Removed) { continue; }
                ConductThroughWall(hull, fluids, contact, deltaTime);
            }

            double sea = WallConductance * Physics.DisplayToRealWorldRatio * Depth;
            double fill = fluids.LiquidFraction;
            ConductToSea(fluids, Phase.Gas, sea * (c.Top * (fill >= FullFraction ? 0.0 : 1.0) + c.Sides * (1.0 - fill)), deltaTime);
            ConductToSea(fluids, Phase.Liquid, sea * (c.Top * (fill >= FullFraction ? 1.0 : 0.0) + c.Sides * fill), deltaTime);
            ConductToSea(fluids, FloorPhase(fluids), sea * c.Bottom, deltaTime);
        }
    }

    private static void ConductThroughWall(Hull hull, HullFluids fluids, Contact contact, float deltaTime)
    {
        HullFluids other = HullFluids.Get(contact.Other);
        double perPixel = WallConductance * Physics.DisplayToRealWorldRatio * Depth;
        switch (contact.Side)
        {
            case Side.Above:
                Conduct(fluids, CeilingPhase(fluids), other, FloorPhase(other), perPixel * (contact.Max - contact.Min), deltaTime);
                break;
            case Side.Below:
                Conduct(fluids, FloorPhase(fluids), other, CeilingPhase(other), perPixel * (contact.Max - contact.Min), deltaTime);
                break;
            default:
                // Split the shared span at both liquid surfaces; each piece has one phase on each side.
                double surfaceA = Math.Clamp(LiquidLevel(hull), contact.Min, contact.Max);
                double surfaceB = Math.Clamp(LiquidLevel(contact.Other), contact.Min, contact.Max);
                double low = Math.Min(surfaceA, surfaceB), high = Math.Max(surfaceA, surfaceB);
                Span(contact.Min, low);
                Span(low, high);
                Span(high, contact.Max);
                break;
        }

        void Span(double from, double to)
        {
            if (to <= from) { return; }
            double middle = (from + to) / 2.0;
            Phase a = middle < LiquidLevel(hull) ? Phase.Liquid : Phase.Gas;
            Phase b = middle < LiquidLevel(contact.Other) ? Phase.Liquid : Phase.Gas;
            Conduct(fluids, a, other, b, perPixel * (to - from), deltaTime);
        }
    }

    /// <summary>Height of the liquid surface in the hull's local coordinates, from the volume rather than the waves.</summary>
    private static double LiquidLevel(Hull hull)
        => hull.Rect.Y - hull.Rect.Height + Math.Min(hull.WaterVolume / Math.Max(hull.Rect.Width, 1), hull.Rect.Height);

    private static Phase FloorPhase(FluidVessel vessel) => vessel.Liquids.IsEmpty ? Phase.Gas : Phase.Liquid;

    private static Phase CeilingPhase(FluidVessel vessel) => vessel.LiquidFraction >= FullFraction ? Phase.Liquid : Phase.Gas;

    /// <summary>Moves heat between two pools at <paramref name="conductance"/> W/K, never past equal temperatures.</summary>
    public static void Conduct(FluidVessel a, Phase phaseA, FluidVessel b, Phase phaseB, double conductance, float deltaTime)
    {
        if (conductance <= 0.0) { return; }
        double ca = a.HeatCapacityOf(phaseA), cb = b.HeatCapacityOf(phaseB);
        if (ca <= 0.0 || cb <= 0.0) { return; }
        double difference = b.TemperatureOf(phaseB) - a.TemperatureOf(phaseA);
        double limit = Math.Abs(difference) * ca * cb / (ca + cb);
        double heat = Math.Clamp(conductance * difference * deltaTime, -limit, limit);
        if (heat == 0.0) { return; }
        a.AddHeat(phaseA, heat);
        b.AddHeat(phaseB, -heat);
    }

    /// <summary>Moves heat between a pool and the sea, which stays at its own temperature.</summary>
    public static void ConductToSea(FluidVessel vessel, Phase phase, double conductance, float deltaTime)
    {
        if (conductance <= 0.0) { return; }
        double capacity = vessel.HeatCapacityOf(phase);
        if (capacity <= 0.0) { return; }
        double difference = FluidNetwork.AmbientTemperature - vessel.TemperatureOf(phase);
        double limit = Math.Abs(difference) * capacity;
        double heat = Math.Clamp(conductance * difference * deltaTime, -limit, limit);
        if (heat != 0.0) { vessel.AddHeat(phase, heat); }
    }

    /// <summary>
    /// Conducts heat through an item's shell between its contents and its surroundings. The shell touches the liquid
    /// inside over the part it fills and the gas over the rest. Outside, it touches the hull's liquid if the item is
    /// submerged (its center below the surface) and the hull's gas otherwise; outside the sub, the sea.
    /// </summary>
    public static void ConductThroughShell(Item item, FluidVessel contents, float deltaTime)
    {
        Hull? hull = item.CurrentHull;
        bool submerged = hull == null || item.WorldPosition.Y < hull.WorldSurface;
        double conductance = (submerged ? SubmergedTankConductance : TankConductance) * ShellArea(item);
        double fill = contents.LiquidFraction;
        if (hull == null)
        {
            ConductToSea(contents, Phase.Liquid, conductance * fill, deltaTime);
            ConductToSea(contents, Phase.Gas, conductance * (1.0 - fill), deltaTime);
            return;
        }
        HullFluids outside = HullFluids.Get(hull);
        Phase outer = submerged ? Phase.Liquid : Phase.Gas;
        Conduct(contents, Phase.Liquid, outside, outer, conductance * fill, deltaTime);
        Conduct(contents, Phase.Gas, outside, outer, conductance * (1.0 - fill), deltaTime);
    }

    /// <summary>Area of an item's shell in m², treating it as 1 m deep.</summary>
    public static double ShellArea(Item item)
        => 2.0 * (item.Rect.Width + item.Rect.Height) * Physics.DisplayToRealWorldRatio * Depth;

    private static Contacts GetContacts(Hull hull)
    {
        if (contacts.TryGetValue(hull, out Contacts? cached) && cached.Rect == hull.Rect) { return cached; }
        contacts.Remove(hull);
        var result = new Contacts { Rect = hull.Rect };
        contacts.Add(hull, result);

        Rectangle r = hull.Rect;
        // Rect.Y is the top edge; the hull extends downward.
        double top = r.Width, bottom = r.Width, left = r.Height, right = r.Height;
        foreach (Hull other in Hull.HullList)
        {
            if (other == hull || other.Removed || other.Submarine != hull.Submarine) { continue; }
            Rectangle o = other.Rect;
            double horizontalMin = Math.Max(r.X, o.X), horizontalMax = Math.Min(r.Right, o.Right);
            double verticalMin = Math.Max(r.Y - r.Height, o.Y - o.Height), verticalMax = Math.Min(r.Y, o.Y);
            double horizontal = Math.Max(0.0, horizontalMax - horizontalMin);
            double vertical = Math.Max(0.0, verticalMax - verticalMin);
            if (horizontal > 0.0)
            {
                if (Math.Abs(r.Y - (o.Y - o.Height)) <= AdjacencyTolerance)
                {
                    result.Neighbours.Add(new Contact(other, Side.Above, horizontalMin, horizontalMax));
                    top -= horizontal;
                }
                if (Math.Abs((r.Y - r.Height) - o.Y) <= AdjacencyTolerance)
                {
                    result.Neighbours.Add(new Contact(other, Side.Below, horizontalMin, horizontalMax));
                    bottom -= horizontal;
                }
            }
            if (vertical > 0.0)
            {
                if (Math.Abs(r.X - o.Right) <= AdjacencyTolerance)
                {
                    result.Neighbours.Add(new Contact(other, Side.Beside, verticalMin, verticalMax));
                    left -= vertical;
                }
                if (Math.Abs(r.Right - o.X) <= AdjacencyTolerance)
                {
                    result.Neighbours.Add(new Contact(other, Side.Beside, verticalMin, verticalMax));
                    right -= vertical;
                }
            }
        }
        result.Top = Math.Max(0.0, top);
        result.Bottom = Math.Max(0.0, bottom);
        result.Sides = Math.Max(0.0, left) + Math.Max(0.0, right);
        return result;
    }
}

[HarmonyPatch(typeof(MapEntity), nameof(MapEntity.UpdateAll))]
public static class HeatTransferUpdatePatch
{
    public static void Postfix(float deltaTime)
    {
        if (!HullSim.IsAuthority) { return; }
        HeatTransfer.Update(deltaTime);
    }
}
