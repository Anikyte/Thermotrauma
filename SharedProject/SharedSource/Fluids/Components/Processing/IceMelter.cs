using System.Globalization;
using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Melts ice held in the item's container into water. Power goes into warming the ice up to its melting point and
/// melting it, so how fast it melts follows the power it gets. Each ice item gives a set amount of water and wears
/// down (its condition) as it melts, disappearing once it's gone. The water collects in a tank that drains through
/// fluid_water_out at the melting point; melting stops while the tank is full. fill_out sends how full it is, 0-100.
/// </summary>
public partial class IceMelter : Powered, IFluidDevice, IServerSerializable
{
    public const string WaterPort = "fluid_water_out";

    private const string WaterElementName = "Water";

    /// <summary>Ice's specific heat, J/g/K.</summary>
    private const double IceSpecificHeat = 2.09;

    /// <summary>Heat to melt ice at its melting point, J/g.</summary>
    private const double IceLatentHeat = 334.0;

    [Serialize("ice", IsPropertySaveable.No, description: "Identifier of the item that melts.")]
    public Identifier Ice { get; set; }

    [Serialize(10.0f, IsPropertySaveable.No, description: "Liters of water one ice item melts into.")]
    public float WaterPerIce { get; set; }

    [Serialize(94.0f, IsPropertySaveable.No, description: "Temperature the ice starts at, K.")]
    public float IceTemperature { get; set; }

    [Serialize(50.0f, IsPropertySaveable.No, description: "Volume of the water tank, L.")]
    public float WaterCapacity { get; set; }

    [Serialize(5.0f, IsPropertySaveable.No, description: "How easily water drains out, in L/s per kPa of pressure difference.")]
    public float DrainConductance { get; set; }

    /// <summary>Water waiting to drain.</summary>
    public FluidMixture Water { get; } = new() { Temperature = MeltingPoint };

    private static float MeltingPoint => FluidTypes.Water.MeltingPoint;

    public double WaterFillRatio => WaterCapacity <= 0.0f ? 0.0 : Math.Clamp(Water.TotalLiquidVolume / WaterCapacity, 0.0, 1.0);

    /// <summary>Energy to turn one liter of ice into water at the melting point, J.</summary>
    public double EnergyPerLiter
        => FluidTypes.Water.Density * 1000.0 * (IceSpecificHeat * Math.Max(0.0, MeltingPoint - IceTemperature) + IceLatentHeat);

    /// <summary>Liters melted per second, averaged.</summary>
    public float MeltRate { get; private set; }

    /// <summary>How much of its full rate it's melting at, 0-1, averaged. Sets the power draw.</summary>
    public float Activity { get; private set; }

    /// <summary>0-100, for sounds and animations.</summary>
    public float CurrFlow => Activity * 100.0f;

    public bool IsRunning { get; private set; }

    /// <summary>Melted-away ice waiting to be removed, so it isn't melted again in the meantime.</summary>
    private readonly HashSet<Item> meltedAway = new();

    private double meltedThisFrame, possibleThisFrame;
    private float lastDeltaTime = 1.0f / 60.0f;

    public IceMelter(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        FluidNetwork.Register(this);
    }

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override void ReceiveSignal(Signal signal, Connection connection) => FluidNetwork.OnSignal(this, connection);

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        bool powered = PowerConsumption <= 0.0f || HasPower;
        IsRunning = powered && item.Condition > 0.0f;

        if (HullSim.IsAuthority)
        {
            float blend = Math.Min(1.0f, deltaTime * 2.0f);
            MeltRate = MathHelper.Lerp(MeltRate, (float)(meltedThisFrame / lastDeltaTime), blend);
            Activity = MathHelper.Lerp(Activity, possibleThisFrame > 0.0 ? (float)(meltedThisFrame / possibleThisFrame) : 0.0f, blend);
            if (MeltRate < 1e-4f) { MeltRate = 0.0f; }
            if (Activity < 1e-3f) { Activity = 0.0f; }
            meltedThisFrame = possibleThisFrame = 0.0;
            lastDeltaTime = Math.Max(deltaTime, 1e-4f);

            if (IsRunning) { Melt(deltaTime); }
        }

        if (Activity > 0.0f) { ApplyStatusEffects(ActionType.OnActive, deltaTime); }
        item.SendSignal((WaterFillRatio * 100.0).ToString("0.##", CultureInfo.InvariantCulture), "fill_out");
        UpdateNetworking(deltaTime);
    }

    private void Melt(float deltaTime)
    {
        if (WaterPerIce <= 0.0f || EnergyPerLiter <= 0.0) { return; }
        float voltageFactor = PowerConsumption <= 0.0f ? 1.0f : Math.Min(Voltage, 1.0f);
        float conditionFactor = MathHelper.Lerp(0.5f, 1.0f, item.Condition / item.MaxCondition);
        double possible = PowerConsumption * 1000.0 * voltageFactor * conditionFactor * deltaTime / EnergyPerLiter;
        possibleThisFrame = possible;

        double wanted = Math.Min(possible, Math.Max(0.0, WaterCapacity - Water.TotalLiquidVolume));
        if (wanted <= 1e-9 || item.GetComponent<ItemContainer>() is not ItemContainer container) { return; }

        meltedAway.RemoveWhere(i => i.Removed);
        double melted = 0.0;
        foreach (Item ice in container.Inventory.AllItems.ToList())
        {
            if (melted >= wanted) { break; }
            if (ice.Removed || meltedAway.Contains(ice) || ice.Prefab.Identifier != Ice || ice.MaxCondition <= 0.0f) { continue; }
            double left = ice.Condition / ice.MaxCondition * WaterPerIce;
            double taken = Math.Min(wanted - melted, left);
            melted += taken;
            if (left - taken <= WaterPerIce * 0.001)
            {
                if (Entity.Spawner == null) { continue; }
                meltedAway.Add(ice);
                Entity.Spawner.AddItemToRemoveQueue(ice);
            }
            else
            {
                ice.Condition = (float)((left - taken) / WaterPerIce * ice.MaxCondition);
            }
        }
        if (melted <= 0.0) { return; }

        Water.Add(FluidTypes.Water, melted * FluidTypes.Water.MolesPerLiter, MeltingPoint);
        meltedThisFrame = melted;
        sync.MarkDirty();
    }

    public override float GetCurrentPowerConsumption(Connection? connection = null)
    {
        if (connection != powerIn) { return 0.0f; }
        currPowerConsumption = PowerConsumption * Math.Max(Activity, 0.02f);
        item.GetComponent<Repairable>()?.AdjustPowerConsumption(ref currPowerConsumption);
        return currPowerConsumption;
    }

    /// <summary>Pressure at the drain: the room's at the melter, plus the water's weight.</summary>
    private double DrainPressure
        => FluidEnvironment.PressureAt(item.CurrentHull, item.WorldPosition.Y) +
            (Water.IsEmpty ? 0.0 : FluidTypes.Water.Density * 1000.0 * FluidEnvironment.Gravity * item.Rect.Height * Physics.DisplayToRealWorldRatio * WaterFillRatio);

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = conductance = 0.0;
        if (port.Name != WaterPort) { return false; }
        pressure = DrainPressure;
        conductance = DrainConductance * FluidNetwork.PerKilopascal;
        return !Water.IsEmpty;
    }

    public PhaseMask AcceptedPhases(Connection port) => PhaseMask.None;

    public double MaxInflow(Connection port, double targetPressure) => 0.0;

    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases)
        => port.Name == WaterPort && (phases & PhaseMask.Liquid) != 0 ? Water.TotalLiquidVolume : 0.0;

    public FluidPacket Extract(Connection port, double liters, PhaseMask phases)
    {
        if (port.Name != WaterPort || (phases & PhaseMask.Liquid) == 0) { return new FluidPacket(); }
        sync.MarkDirty();
        return FluidPacket.OfLiquid(Water.ExtractVolume(liters));
    }

    public void Insert(Connection port, FluidPacket fluid, double liters) { }

    public override XElement Save(XElement parentElement)
    {
        XElement componentElement = base.Save(parentElement);
        componentElement.Add(new XElement(WaterElementName,
            new XAttribute("temperature", Water.Temperature.ToString("R", CultureInfo.InvariantCulture)),
            new XAttribute("moles", Water.GetMoles(FluidTypes.Water).ToString("R", CultureInfo.InvariantCulture))));
        return componentElement;
    }

    public override void Load(ContentXElement componentElement, bool usePrefabValues, IdRemap idRemap, bool isItemSwap)
    {
        base.Load(componentElement, usePrefabValues, idRemap, isItemSwap);
        if (componentElement?.Element.Element(WaterElementName) is not XElement waterElement) { return; }
        Water.Clear();
        Water.Temperature = waterElement.GetAttributeFloat("temperature", MeltingPoint);
        Water.Add(FluidTypes.Water, waterElement.GetAttributeDouble("moles", 0.0));
    }

    private readonly SyncThrottle sync = new();
    private (float Rate, float Activity) sentReadouts;

    private bool ReadoutsChanged =>
        Math.Abs(MeltRate - sentReadouts.Rate) > Math.Max(0.001f, sentReadouts.Rate * 0.05f) ||
        Math.Abs(Activity - sentReadouts.Activity) > 0.02f;

    private void UpdateNetworking(float deltaTime) => sync.Update(this, deltaTime, ReadoutsChanged);

    private void WriteState(IWriteMessage msg)
    {
        sentReadouts = (MeltRate, Activity);
        msg.WriteSingle(MeltRate);
        msg.WriteSingle(Activity);
        msg.WriteSingle(Water.Temperature);
        msg.WriteDouble(Water.GetMoles(FluidTypes.Water));
    }

    private void ReadState(IReadMessage msg)
    {
        MeltRate = msg.ReadSingle();
        Activity = msg.ReadSingle();
        Water.Clear();
        Water.Temperature = msg.ReadSingle();
        Water.Add(FluidTypes.Water, msg.ReadDouble());
    }
}
