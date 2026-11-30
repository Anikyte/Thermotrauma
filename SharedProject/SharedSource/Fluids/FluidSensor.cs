using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

/// <summary>
/// An inline gauge, fluid_in to fluid_out, that lets fluid through freely. A thermostat sends the temperature of the
/// fluid passing through on temperature_out (K), holding the last reading while nothing flows; a barostat sends the
/// inlet pressure on pressure_out (kPa). The server measures and syncs the reading, so clients send it too.
/// </summary>
public class FluidSensor : ItemComponent, IFluidDevice, IServerSerializable
{
    private readonly FluidPassage passage = new();

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily fluid flows through, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    [Serialize(false, IsPropertySaveable.No, description: "Read pressure (kPa) instead of temperature (K).")]
    public bool ReadsPressure { get; set; }

    /// <summary>K or kPa.</summary>
    public float Reading { get; private set; }

    public FluidSensor(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        Reading = FluidNetwork.AmbientTemperature;
        passage.OnEnter = fluid =>
        {
            if (!ReadsPressure && fluid.HeatCapacity > 0.0) { Reading = fluid.Temperature; }
        };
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
        passage.Conductance = FlowConductance * FluidNetwork.PerKilopascal;
        passage.Update(deltaTime);
        if (HullSim.IsAuthority)
        {
            if (ReadsPressure) { Reading = (float)(passage.InLinePressure / 1000.0); }
            UpdateNetworking(deltaTime);
        }
        item.SendSignal(Reading.ToString("0.##", CultureInfo.InvariantCulture), ReadsPressure ? "pressure_out" : "temperature_out");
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

    private const float SyncInterval = 0.25f;
    private float syncTimer;
    private float sentReading;

    private void UpdateNetworking(float deltaTime)
    {
#if SERVER
        syncTimer -= deltaTime;
        if (syncTimer > 0.0f || Math.Abs(Reading - sentReading) < 0.01f) { return; }
        syncTimer = SyncInterval;
        item.CreateServerEvent(this);
#endif
    }

#if SERVER
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null)
    {
        sentReading = Reading;
        msg.WriteSingle(Reading);
    }
#else
    public void ClientEventRead(IReadMessage msg, float sendingTime) => Reading = msg.ReadSingle();
#endif
}
