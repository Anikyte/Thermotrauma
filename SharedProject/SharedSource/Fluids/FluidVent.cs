using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Opens a pipe network to its surroundings: the hull it's in, or the sea if it's outside.
/// Its port sits at the surroundings' pressure at the vent's height. A valve sets how far open it is,
/// which scales its conductance. With a fluid_out port it's an intake: it draws the liquid above it, then the
/// hull's gas. With a fluid_in port it's an outlet: whatever arrives goes into the hull, or is lost to the sea.
/// </summary>
public partial class FluidVent : ItemComponent, IFluidDevice, IServerSerializable, IClientSerializable
{
    [Serialize(2.0f, IsPropertySaveable.No, description: "How easily fluid flows through the fully open vent, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    private float opening = 100.0f;

    [Serialize(100.0f, IsPropertySaveable.Yes, description: "How far open the valve is, 0-100%."), Editable(0.0f, 100.0f)]
    public float Opening
    {
        get => opening;
        set
        {
            float clamped = MathHelper.Clamp(value, 0.0f, 100.0f);
            if (clamped == opening) { return; }
            opening = clamped;
            settingsDirty = true;
            RefreshGUI();
        }
    }

    /// <summary>Liters per second moving through the vent, averaged. Positive is into the pipe.</summary>
    public float CurrFlow { get; private set; }

    /// <summary>Pressure of the surroundings at the vent, Pa.</summary>
    public double Pressure => FluidEnvironment.PressureAt(item.CurrentHull, Height);

    private double movedLastFrame;

    public FluidVent(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        FluidNetwork.Register(this);
#if CLIENT
        CreateGUI();
#endif
    }

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        FluidNetwork.OnSignal(this, connection);
        if (connection.Name == "set_flow" &&
            float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float newOpening))
        {
            Opening = newOpening;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        if (HullSim.IsAuthority)
        {
            CurrFlow = MathHelper.Lerp(CurrFlow, (float)(movedLastFrame / Math.Max(deltaTime, 1e-4f)), Math.Min(1.0f, deltaTime * 4.0f));
            if (Math.Abs(CurrFlow) < 0.01f) { CurrFlow = 0.0f; }
        }
        movedLastFrame = 0.0;
        UpdateNetworking(deltaTime);
    }

    private float Height => item.WorldPosition.Y;

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = Pressure;
        conductance = FlowConductance * FluidNetwork.PerKilopascal * opening / 100.0;
        return opening > 0.0f;
    }

    public double MaxOutflow(Connection port, double targetPressure)
        => FluidEnvironment.AvailableVolume(item.CurrentHull, Height, targetPressure);

    public double MaxInflow(Connection port, double targetPressure)
        => FluidEnvironment.FreeVolume(item.CurrentHull);

    public FluidPacket Extract(Connection port, double liters)
    {
        movedLastFrame += liters;
        return FluidEnvironment.Take(item.CurrentHull, Height, liters);
    }

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        movedLastFrame -= liters;
        FluidEnvironment.Add(item.CurrentHull, fluid);
    }

    private const float SyncInterval = 0.25f;
    private bool settingsDirty;
    private float syncTimer;
    private float sentFlow;

    private void UpdateNetworking(float deltaTime)
    {
        syncTimer -= deltaTime;
#if SERVER
        if (Math.Abs(CurrFlow - sentFlow) > Math.Max(1.0f, Math.Abs(sentFlow) * 0.02f)) { settingsDirty = true; }
#endif
        if (!settingsDirty || syncTimer > 0.0f) { return; }
        settingsDirty = false;
        syncTimer = SyncInterval;
#if SERVER
        item.CreateServerEvent(this);
#endif
    }

    partial void RefreshGUI();

    private void WriteState(IWriteMessage msg, bool includeReadouts)
    {
        msg.WriteSingle(opening);
        if (includeReadouts)
        {
            sentFlow = CurrFlow;
            msg.WriteSingle(CurrFlow);
        }
    }
}
