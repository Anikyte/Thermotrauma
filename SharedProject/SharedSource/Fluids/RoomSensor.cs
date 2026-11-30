using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;

namespace Thermotrauma.Fluids;

/// <summary>
/// Reads the surroundings at the item: a thermostat sends the temperature on temperature_out (K), of the room's
/// liquid if it's submerged and its gas otherwise; a barostat sends the pressure there on pressure_out (kPa),
/// including the weight of any liquid above. Outside the sub, it reads the sea.
/// </summary>
public class RoomSensor : ItemComponent
{
    [Serialize(false, IsPropertySaveable.No, description: "Read pressure (kPa) instead of temperature (K).")]
    public bool ReadsPressure { get; set; }

    public RoomSensor(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
    }

    public float Reading
    {
        get
        {
            Hull? hull = item.CurrentHull;
            float y = item.WorldPosition.Y;
            if (ReadsPressure) { return (float)(FluidEnvironment.PressureAt(hull, y) / 1000.0); }
            if (hull == null) { return FluidNetwork.AmbientTemperature; }
            HullFluids fluids = HullFluids.Get(hull);
            bool submerged = !FluidEnvironment.InGas(hull, y);
            // An empty pool has no temperature of its own; read the other one.
            if (submerged && fluids.Liquids.IsEmpty) { submerged = false; }
            if (!submerged && fluids.Gases.IsEmpty && !fluids.Liquids.IsEmpty) { submerged = true; }
            return submerged ? fluids.LiquidTemperature : fluids.GasTemperature;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        item.SendSignal(Reading.ToString("0.##", CultureInfo.InvariantCulture), ReadsPressure ? "pressure_out" : "temperature_out");
    }
}
