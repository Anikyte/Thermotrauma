using System.Reflection;
using Barotrauma;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Debug: tallies where O₂ goes, to find where it disappears. While on, prints every few seconds how much electrolysers
/// made, what went into and out of the rooms by each route, and how the O₂ held in the rooms changed. Whatever
/// none of those explain is "unaccounted".
/// </summary>
public static class OxygenLedger
{
    public static bool Enabled { get; private set; }

    private const float Interval = 10.0f;

    private static float elapsed;
    private static double startHullOxygen;
    private static Dictionary<IFluidDevice, double> startDeviceOxygen = new();

    /// <summary>Moles of O₂ since the last report.</summary>
    public static double Produced, IntoRoomsFromPipes, OutOfRoomsToPipes, Breathed, VanillaRemoved, VanillaAdded, VentedToSea, DumpedToSea, TestBreathed;

    public static void Toggle(string[] args)
    {
        Enabled = !Enabled;
        Reset();
        Plugin.DebugConsole.NewMessage(Enabled
            ? $"O2 ledger on: reporting every {Interval:0} s. Run o2ledger again to stop."
            : "O2 ledger off", Color.White);
    }

    private static void Reset()
    {
        elapsed = 0.0f;
        Produced = IntoRoomsFromPipes = OutOfRoomsToPipes = Breathed = VanillaRemoved = VanillaAdded = VentedToSea = DumpedToSea = TestBreathed = 0.0;
        startHullOxygen = HullOxygen();
        startDeviceOxygen = FluidNetwork.Devices.ToDictionary(d => d, DeviceOxygen);
    }

    /// <summary>O₂ held anywhere inside a device: its tanks, buffers and pass-through chambers.</summary>
    private static double DeviceOxygen(IFluidDevice device) => OxygenIn(device, 0, new HashSet<object>(ReferenceEqualityComparer.Instance));

    private static double OxygenIn(object? obj, int depth, HashSet<object> seen)
    {
        if (obj == null || depth > 4 || !seen.Add(obj)) { return 0.0; }
        switch (obj)
        {
            case FluidMixture mixture: return mixture.GetMoles(FluidTypes.Oxygen);
            case FluidPacket packet: return packet.Gas.GetMoles(FluidTypes.Oxygen) + packet.Liquid.GetMoles(FluidTypes.Oxygen);
            case FluidVessel vessel when vessel is not HullFluids: return vessel.Gases.GetMoles(FluidTypes.Oxygen) + vessel.Liquids.GetMoles(FluidTypes.Oxygen);
            case FluidVessel: return 0.0;
        }
        if (depth > 0 && obj is not (FluidChamber or FluidPassage)) { return 0.0; }
        double total = 0.0;
        for (Type? type = obj.GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (field.FieldType.IsValueType || field.FieldType == typeof(string)) { continue; }
                object? value = field.GetValue(obj);
                if (value is FluidMixture or FluidPacket or FluidVessel or FluidChamber or FluidPassage) { total += OxygenIn(value, depth + 1, seen); }
            }
        }
        return total;
    }

    private static double HullOxygen()
    {
        double total = 0.0;
        foreach (Hull hull in Hull.HullList)
        {
            if (hull.Removed || !HullFluids.TryGet(hull, out HullFluids fluids)) { continue; }
            total += fluids.Gases.GetMoles(FluidTypes.Oxygen) + fluids.Liquids.GetMoles(FluidTypes.Oxygen);
        }
        return total;
    }

    public static void RecordIntoRoom(FluidPacket fluid, bool sea)
    {
        if (!Enabled) { return; }
        double o2 = fluid.Gas.GetMoles(FluidTypes.Oxygen) + fluid.Liquid.GetMoles(FluidTypes.Oxygen);
        if (sea) { DumpedToSea += o2; }
        else { IntoRoomsFromPipes += o2; }
    }

    public static void RecordOutOfRoom(FluidPacket fluid)
    {
        if (!Enabled) { return; }
        OutOfRoomsToPipes += fluid.Gas.GetMoles(FluidTypes.Oxygen) + fluid.Liquid.GetMoles(FluidTypes.Oxygen);
    }

    public static void Update(float deltaTime)
    {
        if (!Enabled) { return; }
        elapsed += deltaTime;
        if (elapsed < Interval) { return; }

        double t = elapsed;
        double change = HullOxygen() - startHullOxygen;
        // Everything that should have changed the rooms' O₂.
        double expected = IntoRoomsFromPipes - OutOfRoomsToPipes + VanillaAdded - VanillaRemoved - VentedToSea - TestBreathed;
        string Rate(double moles) => $"{moles / t:0.0000} mol/s";

        Plugin.DebugConsole.NewMessage($"--- O2 ledger, last {t:0.#} s ---", Color.Cyan);
        Plugin.DebugConsole.NewMessage($"Electrolysers made: {Rate(Produced)}", Color.White);
        Plugin.DebugConsole.NewMessage($"Into rooms from pipes: {Rate(IntoRoomsFromPipes)}    Out of rooms into pipes: {Rate(OutOfRoomsToPipes)}", Color.White);
        Plugin.DebugConsole.NewMessage($"Dumped to sea from pipes: {Rate(DumpedToSea)}    Vented to sea through gaps: {Rate(VentedToSea)}", Color.White);
        Plugin.DebugConsole.NewMessage($"Breathed by characters: {Rate(Breathed)}    by test breathers: {Rate(TestBreathed)}    Vanilla oxygen removed: {Rate(VanillaRemoved)}    added: {Rate(VanillaAdded)}", Color.White);
        Plugin.DebugConsole.NewMessage($"Rooms' O2 changed: {Rate(change)}    expected: {Rate(expected)}    unaccounted: {Rate(change - expected)}", Color.Yellow);
        Plugin.DebugConsole.NewMessage($"Pipes kept (made - into rooms + out of rooms - dumped): {Rate(Produced - IntoRoomsFromPipes + OutOfRoomsToPipes - DumpedToSea)}", Color.Yellow);
        double devicesChange = 0.0;
        var changes = new List<(IFluidDevice Device, double Held, double Change)>();
        foreach (IFluidDevice device in FluidNetwork.Devices)
        {
            double held = DeviceOxygen(device);
            double delta = held - startDeviceOxygen.GetValueOrDefault(device);
            devicesChange += delta;
            changes.Add((device, held, delta));
        }
        Plugin.DebugConsole.NewMessage($"O2 held in devices changed: {Rate(devicesChange)}", Color.Yellow);
        foreach (var (device, held, delta) in changes.OrderByDescending(c => Math.Abs(c.Change)).Take(4))
        {
            Plugin.DebugConsole.NewMessage($"  {device.Item.Name} ({device.GetType().Name}, ID {device.Item.ID}): holds {held:0.##} mol, changed {Rate(delta)}", Color.White);
        }
        Reset();
    }
}
