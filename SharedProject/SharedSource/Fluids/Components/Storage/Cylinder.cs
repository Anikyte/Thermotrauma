using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

/// <summary>
/// A gas cylinder: a small tank you can carry, holding any mix of gas and liquid like a big tank does. It boils and
/// condenses, and swaps heat with wherever it is (the room, or the sea). It has no pipe ports; cylinder stations fill
/// and empty it. Its valve can be opened, from its interface while held: gas then flows in or out until it's at the
/// surroundings' pressure.
/// Starting contents come from &lt;Gas/Liquid identifier="..." moles="..."/&gt; children. A newly spawned cylinder starts
/// with them scaled by its condition, so vanilla's "empty" or partly used tanks (fabricated at 0%, spawned at some
/// percent) start empty or part full; its condition is then set back to full, since condition is only its health.
/// </summary>
public partial class Cylinder : ItemComponent, IServerSerializable, IClientSerializable
{
    private const string ContentsElementName = "Contents";

    /// <summary>Fraction of the gas imbalance with the surroundings evened out per second while the valve is open.</summary>
    private const double VentRate = 2.0;

    private readonly Reservoir contents = new(5.0);

    public Reservoir Contents => contents;

    [Serialize(5.0f, IsPropertySaveable.No, description: "Internal volume, L.")]
    public float Capacity
    {
        get => (float)contents.Capacity;
        set => contents.Capacity = Math.Max(value, 0.01f);
    }

    [Serialize(20000.0f, IsPropertySaveable.No, description: "Highest pressure it's rated for, kPa. Filling stations won't fill past it.")]
    public float MaxPressure { get; set; }

    [Serialize(293.15f, IsPropertySaveable.No, description: "Temperature of the starting contents, K.")]
    public float StartTemperature { get; set; }

    private bool open;

    [Serialize(false, IsPropertySaveable.Yes, description: "Is the valve open to the surroundings?"), Editable]
    public bool Open
    {
        get => open;
        set
        {
            if (value == open) { return; }
            open = value;
            sync.MarkDirty();
            RefreshGUI();
        }
    }

    /// <summary>Pressure in the cylinder, kPa.</summary>
    public double PressureKilopascals => contents.TopPressure / 1000.0;

    /// <summary>Whether the starting contents have been scaled by the spawn condition, or loaded from a save.</summary>
    private bool initialized;

    private readonly SyncThrottle sync = new();

    public Cylinder(Item item, ContentXElement element) : base(item, element)
    {
        contents.Temperature = StartTemperature;
        contents.ReadPools(element.Element);
        contents.Changed = () => sync.MarkDirty();
        IsActive = true;
#if CLIENT
        CreateGUI();
#endif
    }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        contents.Height = item.Rect.Height * Physics.DisplayToRealWorldRatio;
    }

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        if (HullSim.IsAuthority)
        {
            if (!initialized) { Initialize(); }
            if (open) { Vent(deltaTime); }
            HeatTransfer.ConductThroughShell(item, contents, deltaTime);
            contents.UpdatePhases(deltaTime);
        }
        sync.Update(this, deltaTime);
    }

    /// <summary>With the valve open, gas flows in or out until it's at the surroundings' pressure.</summary>
    private void Vent(float deltaTime)
    {
        double rate = Math.Min(1.0, deltaTime * VentRate);
        double target = contents.MolesAtPressure(FluidEnvironment.PressureAt(item.CurrentHull, item.WorldPosition.Y));
        double current = contents.Gases.TotalMoles;
        if (current > target && current > 0.0)
        {
            FluidEnvironment.AddGas(item.CurrentHull, contents.TakeGas((current - target) / current * rate));
        }
        else if (current < target && item.CurrentHull is Hull hull)
        {
            double available = HullFluids.Get(hull).Gases.TotalMoles;
            if (available <= 0.0) { return; }
            double fraction = Math.Min(1.0, (target - current) * rate / available);
            contents.AddToPool(contents.Gases, FluidEnvironment.TakeGas(hull, fraction));
        }
    }

    /// <summary>Scales the starting contents by the condition it spawned with, then restores its condition.</summary>
    private void Initialize()
    {
        initialized = true;
        float fill = item.MaxCondition > 0.0f ? Math.Clamp(item.Condition / item.MaxCondition, 0.0f, 1.0f) : 1.0f;
        if (fill < 1.0f)
        {
            contents.Liquids.ExtractFraction(1.0 - fill);
            contents.Gases.ExtractFraction(1.0 - fill);
            item.Condition = item.MaxCondition;
        }
        sync.MarkDirty();
    }

    public override XElement Save(XElement parentElement)
    {
        XElement componentElement = base.Save(parentElement);
        // Until it's initialized, its contents still depend on its condition, so leave them to be set up again on load.
        if (!initialized) { return componentElement; }
        var contentsElement = new XElement(ContentsElementName);
        contents.WriteTemperatures(contentsElement);
        contents.WritePools(contentsElement);
        componentElement.Add(contentsElement);
        return componentElement;
    }

    public override void Load(ContentXElement componentElement, bool usePrefabValues, IdRemap idRemap, bool isItemSwap)
    {
        base.Load(componentElement, usePrefabValues, idRemap, isItemSwap);
        if (componentElement?.Element.Element(ContentsElementName) is not XElement contentsElement) { return; }
        contents.Clear();
        contents.ReadTemperatures(contentsElement);
        contents.ReadPools(contentsElement);
        initialized = true;
    }

    private void WriteState(IWriteMessage msg)
    {
        msg.WriteBoolean(open);
        contents.Write(msg);
    }

    private void ReadState(IReadMessage msg)
    {
        Open = msg.ReadBoolean();
        contents.Read(msg);
    }

    partial void RefreshGUI();
}
