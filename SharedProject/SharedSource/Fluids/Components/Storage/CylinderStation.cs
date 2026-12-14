using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

/// <summary>
/// A machine that holds one cylinder in its item container and works on it through a pipe port.
/// pressure_out sends the cylinder's pressure (kPa), or 0 with none in.
/// </summary>
public abstract partial class CylinderStation : Powered, IFluidDevice, IServerSerializable
{
    protected readonly SyncThrottle sync = new();

    protected CylinderStation(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        FluidNetwork.Register(this);
#if CLIENT
        CreateGUI();
#endif
    }

    /// <summary>The cylinder in the station, if any.</summary>
    public Cylinder? Held
        => item.OwnInventory?.AllItems.FirstOrDefault(i => !i.Removed)?.GetComponent<Cylinder>();

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        UpdateStation(deltaTime);
        item.SendSignal((Held?.PressureKilopascals ?? 0.0).ToString("0.##", CultureInfo.InvariantCulture), "pressure_out");
        sync.Update(this, deltaTime);
    }

    protected virtual void UpdateStation(float deltaTime) { }

    public abstract bool TryGetPort(Connection port, out double pressure, out double conductance);
    public abstract double MaxOutflow(Connection port, double targetPressure, PhaseMask phases);
    public abstract double MaxInflow(Connection port, double targetPressure);
    public abstract FluidPacket Extract(Connection port, double liters, PhaseMask phases);
    public abstract void Insert(Connection port, FluidPacket fluid, double liters);
    public abstract PhaseMask AcceptedPhases(Connection port);

    protected abstract void WriteState(IWriteMessage msg);
    protected abstract void ReadState(IReadMessage msg);

    /// <summary>Updates the GUI's controls to match the state, on clients.</summary>
    protected virtual void RefreshGUI() { }
}
