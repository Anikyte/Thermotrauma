using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Cylinder filling station: fills the cylinder in it from fluid_in, gas or liquid, until the cylinder reaches the
/// fill pressure or its own rating, whichever is lower. It's only a valve, so it can't fill past the line's pressure;
/// a check valve keeps the cylinder from emptying back into the line. set_pressure sets the fill pressure (kPa). No power.
/// </summary>
public partial class CylinderFiller : CylinderStation, IFluidDevice, IClientSerializable
{
    public const string InPort = "fluid_in";

    [Serialize(5.0f, IsPropertySaveable.No, description: "How easily fluid flows in, in L/s per kPa of pressure difference.")]
    public float InletConductance { get; set; }

    [Serialize(20000.0f, IsPropertySaveable.No, description: "Highest fill pressure it can be set to, kPa.")]
    public float MaxFillPressure { get; set; }

    private float fillPressure = 5000.0f;

    [Serialize(5000.0f, IsPropertySaveable.Yes, description: "Pressure to fill cylinders to, kPa."), Editable]
    public float FillPressure
    {
        get => fillPressure;
        set
        {
            float clamped = float.IsFinite(value) ? MathHelper.Clamp(value, 0.0f, MaxFillPressure > 0.0f ? MaxFillPressure : float.MaxValue) : fillPressure;
            if (clamped == fillPressure) { return; }
            fillPressure = clamped;
            sync.MarkDirty();
            RefreshGUI();
        }
    }

    public CylinderFiller(Item item, ContentXElement element) : base(item, element) { }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        FillPressure = fillPressure;
        RefreshGUI();
    }

    /// <summary>Pressure the cylinder in it is filled to, kPa: the fill pressure, or the cylinder's rating if lower.</summary>
    public static float TargetFor(Cylinder cylinder, float fillPressure) => Math.Min(fillPressure, cylinder.MaxPressure);

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        FluidNetwork.OnSignal(this, connection);
        if (connection.Name == "set_pressure" && HullSim.IsAuthority &&
            float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float value))
        {
            FillPressure = value;
        }
    }

    public override bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = conductance = 0.0;
        if (port.Name != InPort || Held is not Cylinder cylinder) { return false; }
        pressure = cylinder.Contents.TopPressure;
        conductance = InletConductance * FluidNetwork.PerKilopascal;
        return true;
    }

    public override PhaseMask AcceptedPhases(Connection port) => port.Name == InPort && Held != null ? PhaseMask.Both : PhaseMask.None;

    public override double MaxInflow(Connection port, double targetPressure)
    {
        if (port.Name != InPort || Held is not Cylinder cylinder) { return 0.0; }
        Reservoir contents = cylinder.Contents;
        double target = Math.Min(targetPressure, TargetFor(cylinder, fillPressure) * 1000.0);
        // Gas arrives measured at the line's pressure, which can be far above the target, so a liter of it raises the
        // cylinder's pressure by line pressure / gas volume, not target / gas volume. Allowing for that keeps a small
        // cylinder on a high-pressure line from overshooting.
        double perLiter = Math.Max(linePressure, Math.Max(target, contents.Pressure)) / Math.Max(contents.GasVolumeLiters, 1e-6);
        double gasLimit = Math.Max(0.0, (target - contents.TopPressure) / perLiter);
        return Math.Min(contents.MaxInflow(target), gasLimit);
    }

    /// <summary>Pressure of the line feeding it, Pa, as of last frame.</summary>
    private double linePressure;

    public void OnNetworkPressure(Connection port, double pressure, double conductance)
    {
        if (port.Name == InPort) { linePressure = pressure; }
    }

    public override double MaxOutflow(Connection port, double targetPressure, PhaseMask phases) => 0.0;

    public override FluidPacket Extract(Connection port, double liters, PhaseMask phases) => new();

    public override void Insert(Connection port, FluidPacket fluid, double liters)
    {
        if (port.Name != InPort) { return; }
        if (Held is Cylinder cylinder) { cylinder.Contents.Add(fluid); }
        // The cylinder was taken out mid-fill: what was on its way in escapes.
        else { FluidEnvironment.Add(item.CurrentHull, fluid); }
    }

    protected override void WriteState(IWriteMessage msg) => msg.WriteSingle(fillPressure);

    protected override void ReadState(IReadMessage msg) => FillPressure = msg.ReadSingle();
}
