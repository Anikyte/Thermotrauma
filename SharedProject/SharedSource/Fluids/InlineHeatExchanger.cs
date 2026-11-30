using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Two separate lines, fluid_in_1 to fluid_out_1 and fluid_in_2 to fluid_out_2. Each frame, the fluid that came
/// through both lines exchanges heat as if mixed: at 100% Proportion both leave at the temperature they'd mix to,
/// at 50% halfway there. The fluids themselves never mix. set_proportion sets it by signal.
/// </summary>
public class InlineHeatExchanger : ItemComponent, IFluidDevice
{
    private readonly FluidPassage first = new("fluid_in_1", "fluid_out_1", holds: true);
    private readonly FluidPassage second = new("fluid_in_2", "fluid_out_2", holds: true);

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily fluid flows through each line, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    private float proportion = 80.0f;

    [Serialize(80.0f, IsPropertySaveable.Yes, description: "How far each line moves toward the temperature the two would mix to, 0-100%.", alwaysUseInstanceValues: true),
        InGameEditable(MinValueFloat = 0.0f, MaxValueFloat = 100.0f)]
    public float Proportion
    {
        get => proportion;
        set => proportion = MathHelper.Clamp(value, 0.0f, 100.0f);
    }

    public InlineHeatExchanger(Item item, ContentXElement element) : base(item, element)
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
        double conductance = FlowConductance * FluidNetwork.PerKilopascal;
        first.Conductance = second.Conductance = conductance;
        first.Update(deltaTime);
        second.Update(deltaTime);
        if (!HullSim.IsAuthority) { return; }

        // What came in through each line since the last frame.
        FluidPacket a = first.Held, b = second.Held;
        double ca = a.HeatCapacity, cb = b.HeatCapacity;
        if (ca > 0.0 && cb > 0.0)
        {
            double heat = proportion / 100.0 * (b.Temperature - a.Temperature) * ca * cb / (ca + cb);
            a.AddHeat(heat);
            b.AddHeat(-heat);
        }
        first.Release();
        second.Release();
    }

    private FluidPassage? PassageFor(Connection port)
        => first.IsPort(port) ? first : second.IsPort(port) ? second : null;

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = conductance = 0.0;
        return PassageFor(port) is FluidPassage p && p.TryGetPort(port, out pressure, out conductance);
    }

    public void OnNetworkPressure(Connection port, double pressure, double conductance) => PassageFor(port)?.OnNetworkPressure(port, pressure, conductance);
    public void OnNetworkPhases(Connection port, PhaseMask accepted) => PassageFor(port)?.OnNetworkPhases(port, accepted);
    public PhaseMask AcceptedPhases(Connection port) => PassageFor(port)?.AcceptedPhases(port) ?? PhaseMask.None;
    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases) => PassageFor(port)?.MaxOutflow(port, phases) ?? 0.0;
    public double MaxInflow(Connection port, double targetPressure) => PassageFor(port)?.MaxInflow(port) ?? 0.0;
    public FluidPacket Extract(Connection port, double liters, PhaseMask phases) => PassageFor(port)?.Extract(port, liters, phases) ?? new FluidPacket();
    public void Insert(Connection port, FluidPacket fluid, double liters) => PassageFor(port)?.Insert(port, fluid, liters);
}
