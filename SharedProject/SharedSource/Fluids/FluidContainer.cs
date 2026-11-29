using System.Globalization;
using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

/// <summary>
/// Holds a mixture of fluids at a single temperature, up to a fixed liquid volume.
/// Closed, it's sealed. Open, its top is vented to the surroundings: their pressure acts on the fluid, and anything
/// pushed in beyond capacity spills out.
/// </summary>
public partial class FluidContainer : ItemComponent, IServerSerializable, IClientSerializable, IFluidDevice
{
    public enum ContainerAction : byte { Add, Drain, Empty, Open, Close }

    public readonly record struct ContainerActionEventData(ContainerAction Action, Identifier Fluid) : IEventData;

    /// <summary>Fraction of capacity added or drained by the debug controls.</summary>
    private const double DebugStep = 0.1;

    private const string ContentsElementName = "Contents";
    private const string FluidElementName = "Fluid";

    public FluidMixture Contents { get; } = new();

    [Serialize(100.0f, IsPropertySaveable.No, description: "Internal volume in liters.")]
    public float Capacity { get; set; }

    [Serialize(94.0f, IsPropertySaveable.Yes, description: "Temperature of the contents in kelvins.")]
    public float Temperature
    {
        get => Contents.Temperature;
        set => Contents.Temperature = value;
    }

    [Serialize(10.0f, IsPropertySaveable.No, description: "How easily fluid flows through each fluid port, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    [Serialize(false, IsPropertySaveable.No, description: "Show the add/drain/empty test controls.")]
    public bool DebugControls { get; set; }

    [Serialize(false, IsPropertySaveable.No, description: "Can players switch the container between open and closed?")]
    public bool CanToggleOpen { get; set; }

    private bool open;

    [Serialize(false, IsPropertySaveable.Yes, description: "Is the top vented to the surroundings?"), Editable]
    public bool Open
    {
        get => open;
        set
        {
            if (value == open) { return; }
            open = value;
            if (open && HullSim.IsAuthority) { Overflow(); }
            OnContentsChanged();
        }
    }

    /// <summary>Liquid volume of the contents relative to capacity. Treats every fluid as condensed until phase changes are modelled.</summary>
    public float FillRatio => Capacity <= 0.0f ? 0.0f : (float)(Contents.TotalLiquidVolume / Capacity);

    public double FreeVolume => Math.Max(0.0, Capacity - Contents.TotalLiquidVolume);

    public FluidContainer(Item item, ContentXElement element) : base(item, element)
    {
        ReadFluids(element, Contents);
        FluidNetwork.Register(this);
#if CLIENT
        CreateGUI();
#endif
    }

    /// <param name="temperature">Temperature of the incoming fluid. Null means the container's own temperature.</param>
    /// <returns>Moles actually added.</returns>
    public double TryAdd(FluidType type, double moles, float? temperature = null)
    {
        if (GameMain.NetworkMember is { IsClient: true }) { return 0.0; }
        double added = Math.Min(moles, FreeVolume * type.MolesPerLiter);
        if (added <= 0.0) { return 0.0; }
        Contents.Add(type, added, temperature ?? Contents.Temperature);
        OnContentsChanged();
        return added;
    }

    /// <summary>Answers probe signals on fluid ports so pipe networks can find this container.</summary>
    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        FluidNetwork.OnSignal(this, connection);
        if (connection.Name == "set_open" && CanToggleOpen && !(GameMain.NetworkMember is { IsClient: true }))
        {
            Open = signal.value != "0";
        }
    }

    /// <returns>Moles actually removed.</returns>
    public double Remove(FluidType type, double moles)
    {
        if (GameMain.NetworkMember is { IsClient: true }) { return 0.0; }
        double removed = Contents.Remove(type, moles);
        if (removed > 0.0) { OnContentsChanged(); }
        return removed;
    }

    public void Empty()
    {
        if (GameMain.NetworkMember is { IsClient: true }) { return; }
        Contents.Clear();
        OnContentsChanged();
    }

    public void ApplyAction(ContainerAction action, FluidType? type)
    {
        double step = Capacity * DebugStep;
        switch (action)
        {
            case ContainerAction.Add when type != null && DebugControls:
                TryAdd(type, step * type.MolesPerLiter);
                break;
            case ContainerAction.Drain when type != null && DebugControls:
                Remove(type, step * type.MolesPerLiter);
                break;
            case ContainerAction.Empty when DebugControls:
                Empty();
                break;
            case ContainerAction.Open when CanToggleOpen:
                Open = true;
                break;
            case ContainerAction.Close when CanToggleOpen:
                Open = false;
                break;
        }
    }

    /// <summary>Changes are batched: fluid can move every frame, so sync and GUI refresh are throttled.</summary>
    private const float SyncInterval = 0.25f;
    private bool contentsDirty;
    private float syncTimer;

    private void OnContentsChanged()
    {
        contentsDirty = true;
        IsActive = true;
    }

    public override void Update(float deltaTime, Camera cam)
    {
        syncTimer -= deltaTime;
        if (!contentsDirty)
        {
            IsActive = false;
            return;
        }
        if (syncTimer > 0.0f) { return; }

        syncTimer = SyncInterval;
        contentsDirty = false;
#if SERVER
        item.CreateServerEvent(this);
#endif
        RefreshGUI();
    }

    partial void RefreshGUI();

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override XElement Save(XElement parentElement)
    {
        XElement componentElement = base.Save(parentElement);
        XElement contentsElement = new XElement(ContentsElementName);
        foreach (var (type, moles) in Contents.Moles)
        {
            contentsElement.Add(new XElement(FluidElementName,
                new XAttribute("identifier", type.Identifier.Value),
                new XAttribute("moles", moles.ToString("R", CultureInfo.InvariantCulture))));
        }
        componentElement.Add(contentsElement);
        return componentElement;
    }

    public override void Load(ContentXElement componentElement, bool usePrefabValues, IdRemap idRemap, bool isItemSwap)
    {
        base.Load(componentElement, usePrefabValues, idRemap, isItemSwap);
        var contentsElement = componentElement?.GetChildElement(ContentsElementName);
        if (contentsElement == null) { return; }
        float temperature = Contents.Temperature;
        Contents.Clear();
        Contents.Temperature = temperature;
        ReadFluids(contentsElement, Contents);
        RefreshGUI();
    }

    /// <summary>Reads &lt;Fluid identifier="..." moles="..."/&gt; children into the mixture.</summary>
    private void ReadFluids(ContentXElement element, FluidMixture target)
    {
        foreach (var fluidElement in element.GetChildElements(FluidElementName))
        {
            Identifier identifier = fluidElement.GetAttributeIdentifier("identifier", Identifier.Empty);
            if (!FluidTypes.TryGet(identifier, out FluidType type))
            {
                Plugin.DebugConsole.ThrowError($"FluidContainer in \"{item.Prefab.Identifier}\": unknown fluid type \"{identifier}\".");
                continue;
            }
            target.Add(type, fluidElement.Element.GetAttributeDouble("moles", 0.0));
        }
    }

    private void WriteState(IWriteMessage msg)
    {
        msg.WriteBoolean(open);
        msg.WriteSingle(Contents.Temperature);
        msg.WriteVariableUInt32((uint)Contents.Moles.Count);
        foreach (var (type, moles) in Contents.Moles)
        {
            msg.WriteIdentifier(type.Identifier);
            msg.WriteDouble(moles);
        }
    }

    private void ReadState(IReadMessage msg)
    {
        open = msg.ReadBoolean();
        Contents.Clear();
        Contents.Temperature = msg.ReadSingle();
        uint count = msg.ReadVariableUInt32();
        for (int i = 0; i < count; i++)
        {
            Identifier identifier = msg.ReadIdentifier();
            double moles = msg.ReadDouble();
            if (FluidTypes.TryGet(identifier, out FluidType type)) { Contents.Set(type, moles); }
        }
    }
}
