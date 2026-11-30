using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// One line, fluid_in to fluid_out, exchanging heat with whatever surrounds the item: the room's liquid if it's
/// submerged, the room's gas otherwise, or the sea outside. Each frame, the fluid that came through exchanges heat as
/// if mixed with the surroundings: at 100% Proportion it leaves at the temperature the two would mix to (the sea's,
/// outside), at 50% halfway there. The room takes or gives the heat. set_proportion sets it by signal.
/// </summary>
public class HeatExchanger : ItemComponent, IFluidDevice
{
    private readonly FluidPassage passage = new(holds: true);

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily fluid flows through, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    private float proportion = 80.0f;

    [Serialize(80.0f, IsPropertySaveable.Yes, description: "How far the fluid moves toward the temperature it would mix to with the surroundings, 0-100%.", alwaysUseInstanceValues: true),
        InGameEditable(MinValueFloat = 0.0f, MaxValueFloat = 100.0f)]
    public float Proportion
    {
        get => proportion;
        set => proportion = MathHelper.Clamp(value, 0.0f, 100.0f);
    }

    public HeatExchanger(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        FluidNetwork.Register(this);
    }

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        FluidNetwork.OnSignal(this, connection);
        if (connection.Name == "set_proportion" &&
            float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float value))
        {
            Proportion = value;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        passage.Conductance = FlowConductance * FluidNetwork.PerKilopascal;
        passage.Update(deltaTime);
        if (!HullSim.IsAuthority) { return; }

        // What came in since the last frame.
        FluidPacket fluid = passage.Held;
        double capacity = fluid.HeatCapacity;
        if (capacity > 0.0) { Exchange(fluid, capacity, proportion / 100.0); }
        passage.Release();
    }

    private void Exchange(FluidPacket fluid, double capacity, double fraction)
    {
        Hull? hull = item.CurrentHull;
        if (hull == null)
        {
            // The sea doesn't warm up.
            fluid.AddHeat(fraction * (FluidNetwork.AmbientTemperature - fluid.Temperature) * capacity);
            return;
        }
        HullFluids room = HullFluids.Get(hull);
        Phase phase = FluidEnvironment.InGas(hull, item.WorldPosition.Y) ? Phase.Gas : Phase.Liquid;
        // An empty pool can't take heat; use the other.
        if (room.HeatCapacityOf(phase) <= 0.0) { phase = phase == Phase.Gas ? Phase.Liquid : Phase.Gas; }
        double surroundings = room.HeatCapacityOf(phase);
        if (surroundings <= 0.0) { return; }
        double heat = fraction * (room.TemperatureOf(phase) - fluid.Temperature) * capacity * surroundings / (capacity + surroundings);
        if (heat == 0.0) { return; }
        fluid.AddHeat(heat);
        room.AddHeat(phase, -heat);
    }

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = conductance = 0.0;
        return passage.IsPort(port) && passage.TryGetPort(port, out pressure, out conductance);
    }

    public void OnNetworkPressure(Connection port, double pressure, double conductance) => passage.OnNetworkPressure(port, pressure, conductance);
    public void OnNetworkPhases(Connection port, PhaseMask accepted) => passage.OnNetworkPhases(port, accepted);
    public PhaseMask AcceptedPhases(Connection port) => passage.AcceptedPhases(port);
    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases) => passage.MaxOutflow(port, phases);
    public double MaxInflow(Connection port, double targetPressure) => passage.MaxInflow(port);
    public FluidPacket Extract(Connection port, double liters, PhaseMask phases) => passage.Extract(port, liters, phases);
    public void Insert(Connection port, FluidPacket fluid, double liters) => passage.Insert(port, fluid, liters);
}
