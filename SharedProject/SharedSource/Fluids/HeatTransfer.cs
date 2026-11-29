using System.Runtime.CompilerServices;
using Barotrauma;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Slow heat conduction: between hulls that share a wall, from hulls to the sea through walls that face no other
/// hull, and between tanks and the hull they're in.
/// </summary>
public static class HeatTransfer
{
    /// <summary>W per m² per K through a hull wall. Low: walls are insulated.</summary>
    public const double WallConductance = 5.0;

    /// <summary>W per m² per K through a tank's shell.</summary>
    public const double TankConductance = 5.0;

    /// <summary>Walls up to this far apart (px) count as shared, to bridge the wall's thickness.</summary>
    private const float AdjacencyTolerance = 64.0f;

    /// <summary>Hulls are treated as 1 m deep, matching the hull volume conversion.</summary>
    private const double Depth = 1.0;

    private sealed class Contacts
    {
        public Rectangle Rect;
        public readonly List<(Hull Other, double Area)> Neighbours = new();
        public double SeaArea;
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
            foreach (var (other, area) in c.Neighbours)
            {
                // Each pair once.
                if (other.ID <= hull.ID || other.Removed) { continue; }
                Conduct(fluids, HullFluids.Get(other), WallConductance * area, deltaTime);
            }
            if (c.SeaArea > 0.0)
            {
                ConductToSea(fluids, WallConductance * c.SeaArea, deltaTime);
            }
        }
    }

    /// <summary>Moves heat between two vessels at <paramref name="conductance"/> W/K, never past equal temperatures.</summary>
    public static void Conduct(FluidVessel a, FluidVessel b, double conductance, float deltaTime)
    {
        double ca = a.HeatCapacity, cb = b.HeatCapacity;
        if (ca <= 0.0 || cb <= 0.0) { return; }
        double difference = b.Temperature - a.Temperature;
        double limit = Math.Abs(difference) * ca * cb / (ca + cb);
        double heat = Math.Clamp(conductance * difference * deltaTime, -limit, limit);
        if (heat == 0.0) { return; }
        a.AddHeat(heat);
        b.AddHeat(-heat);
    }

    /// <summary>Moves heat between a vessel and the sea, which stays at its own temperature.</summary>
    public static void ConductToSea(FluidVessel vessel, double conductance, float deltaTime)
    {
        double capacity = vessel.HeatCapacity;
        if (capacity <= 0.0) { return; }
        double difference = FluidNetwork.AmbientTemperature - vessel.Temperature;
        double limit = Math.Abs(difference) * capacity;
        double heat = Math.Clamp(conductance * difference * deltaTime, -limit, limit);
        if (heat != 0.0) { vessel.AddHeat(heat); }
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
            double shared = 0.0;
            double horizontal = Overlap(r.X, r.Right, o.X, o.Right);
            double vertical = Overlap(r.Y - r.Height, r.Y, o.Y - o.Height, o.Y);
            if (horizontal > 0.0)
            {
                if (Math.Abs(r.Y - (o.Y - o.Height)) <= AdjacencyTolerance) { shared += horizontal; top -= horizontal; }
                if (Math.Abs((r.Y - r.Height) - o.Y) <= AdjacencyTolerance) { shared += horizontal; bottom -= horizontal; }
            }
            if (vertical > 0.0)
            {
                if (Math.Abs(r.X - o.Right) <= AdjacencyTolerance) { shared += vertical; left -= vertical; }
                if (Math.Abs(r.Right - o.X) <= AdjacencyTolerance) { shared += vertical; right -= vertical; }
            }
            if (shared > 0.0) { result.Neighbours.Add((other, shared * Physics.DisplayToRealWorldRatio * Depth)); }
        }
        double exposed = Math.Max(0.0, top) + Math.Max(0.0, bottom) + Math.Max(0.0, left) + Math.Max(0.0, right);
        result.SeaArea = exposed * Physics.DisplayToRealWorldRatio * Depth;
        return result;
    }

    private static double Overlap(double aMin, double aMax, double bMin, double bMax)
        => Math.Max(0.0, Math.Min(aMax, bMax) - Math.Max(aMin, bMin));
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
