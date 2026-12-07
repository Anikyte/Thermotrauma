using System.Globalization;
using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// A flash drum. Fluid comes in through fluid_in into a drum where it settles into liquid and gas at the drum's
/// temperature and pressure; gas leaves from the top through fluid_gas_out, liquid from the bottom through
/// fluid_liquid_out. The inlet throttles the feed so the drum stays at or below the flash pressure: dropping a hot
/// or pressurized liquid to a lower pressure boils off whatever is near its boiling point, cooling what's left.
/// Heat leaks through the shell to the surroundings. set_pressure sets the flash pressure (kPa); pressure_out sends
/// the drum's pressure (kPa) and fill_out how full of liquid it is (0-100). Needs no power.
/// </summary>
public partial class GasLiquidSeparator : ItemComponent, IFluidDevice, IServerSerializable, IClientSerializable
{
    public const string InPort = "fluid_in";
    public const string GasPort = "fluid_gas_out";
    public const string LiquidPort = "fluid_liquid_out";

    private const string DrumElementName = "Drum";

    private readonly Reservoir drum = new(50.0);

    [Serialize(50.0f, IsPropertySaveable.No, description: "Volume of the drum, L.")]
    public float Capacity
    {
        get => (float)drum.Capacity;
        set => drum.Capacity = Math.Max(value, 1.0f);
    }

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily fluid flows in, in L/s per kPa of pressure difference.")]
    public float InletConductance { get; set; }

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily gas and liquid flow out, in L/s per kPa of pressure difference.")]
    public float OutletConductance { get; set; }

    [Serialize(5000.0f, IsPropertySaveable.No, description: "Highest flash pressure, kPa.")]
    public float MaxFlashPressure { get; set; }

    private float flashPressure = 500.0f;

    [Serialize(500.0f, IsPropertySaveable.Yes, description: "Highest pressure the drum is let up to, kPa. The inlet throttles the feed down to it."), Editable]
    public float FlashPressure
    {
        get => flashPressure;
        set
        {
            float clamped = MathHelper.Clamp(value, 0.0f, MaxFlashPressure > 0.0f ? MaxFlashPressure : float.MaxValue);
            if (clamped == flashPressure) { return; }
            flashPressure = clamped;
            sync.MarkDirty();
            RefreshGUI();
        }
    }

    public FluidVessel Drum => drum;

    /// <summary>Liters per second boiling off or condensing in the drum, averaged; for sounds.</summary>
    public float CurrFlow { get; private set; }

    public GasLiquidSeparator(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        drum.Changed = () => sync.MarkDirty();
        FluidNetwork.Register(this);
#if CLIENT
        CreateGUI();
#endif
    }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        drum.Height = item.Rect.Height * Physics.DisplayToRealWorldRatio;
        FlashPressure = flashPressure;
        RefreshGUI();
    }

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        FluidNetwork.OnSignal(this, connection);
        if (connection.Name == "set_pressure" && HullSim.IsAuthority &&
            float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float value))
        {
            FlashPressure = value;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        if (HullSim.IsAuthority)
        {
            HeatTransfer.ConductThroughShell(item, drum, deltaTime);
            double moved = drum.UpdatePhases(deltaTime);
            float rate = (float)(moved * 22.4 / Math.Max(deltaTime, 1e-4f));
            CurrFlow = MathHelper.Lerp(CurrFlow, rate, Math.Min(1.0f, deltaTime * 2.0f));
            if (CurrFlow < 0.01f) { CurrFlow = 0.0f; }
        }
        item.SendSignal((drum.Pressure / 1000.0).ToString("0.##", CultureInfo.InvariantCulture), "pressure_out");
        item.SendSignal((drum.FillRatio * 100.0).ToString("0.##", CultureInfo.InvariantCulture), "fill_out");
        sync.Update(this, deltaTime);
    }

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        switch (port.Name)
        {
            case InPort:
                pressure = drum.TopPressure;
                conductance = InletConductance * FluidNetwork.PerKilopascal;
                return true;
            case GasPort:
                pressure = drum.TopPressure;
                conductance = OutletConductance * FluidNetwork.PerKilopascal;
                return !drum.Gases.IsEmpty;
            case LiquidPort:
                pressure = drum.BottomPressure;
                conductance = OutletConductance * FluidNetwork.PerKilopascal;
                return !drum.Liquids.IsEmpty;
            default:
                pressure = conductance = 0.0;
                return false;
        }
    }

    public PhaseMask AcceptedPhases(Connection port) => port.Name == InPort ? PhaseMask.Both : PhaseMask.None;

    public double MaxInflow(Connection port, double targetPressure)
        => port.Name == InPort ? drum.MaxInflow(Math.Min(targetPressure, flashPressure * 1000.0)) : 0.0;

    private static PhaseMask PhaseOf(Connection port) => port.Name switch
    {
        GasPort => PhaseMask.Gas,
        LiquidPort => PhaseMask.Liquid,
        _ => PhaseMask.None
    };

    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases)
    {
        PhaseMask phase = PhaseOf(port) & phases;
        return phase == PhaseMask.None ? 0.0 : drum.MaxOutflow(targetPressure, phase);
    }

    public FluidPacket Extract(Connection port, double liters, PhaseMask phases)
    {
        PhaseMask phase = PhaseOf(port) & phases;
        return phase == PhaseMask.None ? new FluidPacket() : drum.TakeVolume(liters, phases: phase);
    }

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        if (port.Name == InPort) { drum.Add(fluid); }
    }

    public override XElement Save(XElement parentElement)
    {
        XElement componentElement = base.Save(parentElement);
        var drumElement = new XElement(DrumElementName);
        drum.WriteTemperatures(drumElement);
        drum.WritePools(drumElement);
        componentElement.Add(drumElement);
        return componentElement;
    }

    public override void Load(ContentXElement componentElement, bool usePrefabValues, IdRemap idRemap, bool isItemSwap)
    {
        base.Load(componentElement, usePrefabValues, idRemap, isItemSwap);
        if (componentElement?.Element.Element(DrumElementName) is not XElement drumElement) { return; }
        drum.Clear();
        drum.ReadTemperatures(drumElement);
        drum.ReadPools(drumElement);
    }

    private readonly SyncThrottle sync = new();

    partial void RefreshGUI();

    private void WriteState(IWriteMessage msg)
    {
        msg.WriteSingle(flashPressure);
        msg.WriteSingle(CurrFlow);
        drum.Write(msg);
    }

    private void ReadState(IReadMessage msg)
    {
        FlashPressure = msg.ReadSingle();
        CurrFlow = msg.ReadSingle();
        drum.Read(msg);
    }
}
