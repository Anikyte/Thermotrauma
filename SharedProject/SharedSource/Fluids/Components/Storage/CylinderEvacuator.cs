using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Cylinder evacuation station: a vacuum pump that empties the cylinder in it down to a vacuum, liquid and gas.
/// It compresses what it draws into a small receiver, up to the discharge pressure, and the receiver drains out of
/// fluid_out. If the line can't take it, the receiver fills and pumping waits. Needs power.
/// </summary>
public partial class CylinderEvacuator : CylinderStation
{
    public const string OutPort = "fluid_out";

    private const string ReceiverElementName = "Receiver";

    /// <summary>Below this many moles left, the cylinder is pumped empty.</summary>
    private const double VacuumMoles = 1e-4;

    private readonly Reservoir receiver = new(10.0);

    [Serialize(10.0f, IsPropertySaveable.No, description: "Volume of the receiver, L.")]
    public float ReceiverVolume
    {
        get => (float)receiver.Capacity;
        set => receiver.Capacity = Math.Max(value, 0.1f);
    }

    [Serialize(3000.0f, IsPropertySaveable.No, description: "Pressure the pump compresses up to, kPa.")]
    public float DischargePressure { get; set; }

    [Serialize(0.5f, IsPropertySaveable.No, description: "Fraction of the cylinder's gas drawn out per second at full power.")]
    public float EvacuationRate { get; set; }

    [Serialize(2.0f, IsPropertySaveable.No, description: "Liters of liquid drawn out per second at full power.")]
    public float LiquidRate { get; set; }

    [Serialize(10.0f, IsPropertySaveable.No, description: "How easily fluid flows out, in L/s per kPa of pressure difference.")]
    public float OutletConductance { get; set; }

    public Reservoir Receiver => receiver;

    /// <summary>How hard it's pumping, 0-1, averaged. Sets the power draw.</summary>
    public float Activity { get; private set; }

    /// <summary>0-100, for sounds and animations.</summary>
    public float CurrFlow => Activity * 100.0f;

    public bool IsRunning { get; private set; }

    public CylinderEvacuator(Item item, ContentXElement element) : base(item, element)
    {
        receiver.Changed = () => sync.MarkDirty();
    }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        receiver.Height = item.Rect.Height * Physics.DisplayToRealWorldRatio;
    }

    public override void ReceiveSignal(Signal signal, Connection connection) => FluidNetwork.OnSignal(this, connection);

    protected override void UpdateStation(float deltaTime)
    {
        bool powered = PowerConsumption <= 0.0f || HasPower;
        IsRunning = powered && item.Condition > 0.0f;
        if (HullSim.IsAuthority)
        {
            float activity = IsRunning && Held is Cylinder cylinder ? Evacuate(cylinder.Contents, deltaTime) : 0.0f;
            Activity = MathHelper.Lerp(Activity, activity, Math.Min(1.0f, deltaTime * 2.0f));
            if (Activity < 1e-3f) { Activity = 0.0f; }
            HeatTransfer.ConductThroughShell(item, receiver, deltaTime);
            receiver.UpdatePhases(deltaTime);
        }
        if (Activity > 0.0f) { ApplyStatusEffects(ActionType.OnActive, deltaTime); }
    }

    /// <summary>Pumps part of the cylinder into the receiver.</summary>
    /// <returns>How hard it pumped, 0-1.</returns>
    private float Evacuate(Reservoir cylinder, float deltaTime)
    {
        if (cylinder.IsEmpty) { return 0.0f; }
        float voltageFactor = PowerConsumption <= 0.0f ? 1.0f : Math.Min(Voltage, 1.0f);
        float conditionFactor = MathHelper.Lerp(0.5f, 1.0f, item.Condition / item.MaxCondition);
        double power = voltageFactor * conditionFactor;
        double discharge = DischargePressure * 1000.0;
        bool worked = false;

        // Liquid first, while the receiver has room and pressure to spare.
        double liquid = cylinder.LiquidVolume;
        if (liquid > 0.0 && receiver.TopPressure < discharge)
        {
            double room = Math.Max(0.0, receiver.Capacity * (1.0 - 2.0 * FluidVessel.MinGasFraction) - receiver.LiquidVolume);
            double liters = Math.Min(Math.Min(liquid, LiquidRate * power * deltaTime), room);
            if (liters > 0.0)
            {
                receiver.AddToPool(receiver.Liquids, cylinder.TakeLiquid(liters));
                worked = true;
            }
        }

        double gas = cylinder.Gases.TotalMoles;
        if (gas > 0.0)
        {
            double wanted = gas < VacuumMoles ? gas : gas * Math.Min(1.0, EvacuationRate * power * deltaTime);
            double moles = Math.Min(wanted, receiver.GasHeadroom(discharge, cylinder.GasTemperature));
            if (moles > 0.0)
            {
                // Taking the last of it: clear rounding leftovers too.
                if (moles >= gas) { receiver.AddToPool(receiver.Gases, cylinder.TakeGas(1.0)); }
                else { receiver.AddToPool(receiver.Gases, cylinder.TakeGas(moles / gas)); }
                worked = true;
            }
        }
        return worked ? (float)power : 0.0f;
    }

    public override float GetCurrentPowerConsumption(Connection? connection = null)
    {
        if (connection != powerIn) { return 0.0f; }
        currPowerConsumption = PowerConsumption * Math.Max(Activity, 0.02f);
        item.GetComponent<Repairable>()?.AdjustPowerConsumption(ref currPowerConsumption);
        return currPowerConsumption;
    }

    public override bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = conductance = 0.0;
        if (port.Name != OutPort) { return false; }
        pressure = receiver.Liquids.IsEmpty ? receiver.TopPressure : receiver.BottomPressure;
        conductance = OutletConductance * FluidNetwork.PerKilopascal;
        return !receiver.IsEmpty;
    }

    public override PhaseMask AcceptedPhases(Connection port) => PhaseMask.None;

    public override double MaxInflow(Connection port, double targetPressure) => 0.0;

    public override double MaxOutflow(Connection port, double targetPressure, PhaseMask phases)
        => port.Name == OutPort ? receiver.MaxOutflow(targetPressure, phases) : 0.0;

    public override FluidPacket Extract(Connection port, double liters, PhaseMask phases)
        => port.Name == OutPort ? receiver.TakeVolume(liters, phases: phases) : new FluidPacket();

    public override void Insert(Connection port, FluidPacket fluid, double liters) { }

    public override XElement Save(XElement parentElement)
    {
        XElement componentElement = base.Save(parentElement);
        var receiverElement = new XElement(ReceiverElementName);
        receiver.WriteTemperatures(receiverElement);
        receiver.WritePools(receiverElement);
        componentElement.Add(receiverElement);
        return componentElement;
    }

    public override void Load(ContentXElement componentElement, bool usePrefabValues, IdRemap idRemap, bool isItemSwap)
    {
        base.Load(componentElement, usePrefabValues, idRemap, isItemSwap);
        if (componentElement?.Element.Element(ReceiverElementName) is not XElement receiverElement) { return; }
        receiver.Clear();
        receiver.ReadTemperatures(receiverElement);
        receiver.ReadPools(receiverElement);
    }

    protected override void WriteState(IWriteMessage msg)
    {
        msg.WriteSingle(Activity);
        receiver.Write(msg);
    }

    protected override void ReadState(IReadMessage msg)
    {
        Activity = msg.ReadSingle();
        receiver.Read(msg);
    }
}
