using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Splits whatever comes in through fluid_in by boiling point into three outlets: fluids boiling below the low cut
/// leave through fluid_light_out, those between the cuts through fluid_middle_out, and the rest through
/// fluid_heavy_out. Each fraction leaves in whatever phase and at whatever temperature it came in, and the feed's
/// pressure carries through to the outlets, so it acts like three passages sharing one inlet. If any fraction can't
/// get out, the tower backs up and stops taking feed. Only runs while powered; power draw follows the moles being
/// separated. set_low_cut and set_high_cut set the cuts (K).
/// </summary>
public partial class FractioningTower : Powered, IFluidDevice, IServerSerializable, IClientSerializable
{
    public enum Fraction { Light, Middle, Heavy }

    public const string InPort = "fluid_in";
    public static readonly string[] OutPorts = { "fluid_light_out", "fluid_middle_out", "fluid_heavy_out" };

    private readonly FluidPassage[] passages = OutPorts.Select(port => new FluidPassage(InPort, port)).ToArray();

    [Serialize(20.0f, IsPropertySaveable.No, description: "How easily fluid flows through, in L/s per kPa of pressure difference.")]
    public float FlowConductance { get; set; }

    [Serialize(5.0f, IsPropertySaveable.No, description: "Moles per second it separates at full power draw.")]
    public float RatedThroughput { get; set; }

    [Serialize(1000.0f, IsPropertySaveable.No, description: "Highest cut temperature, K.")]
    public float MaxCut { get; set; }

    private float lowCut = 100.0f, highCut = 250.0f;

    [Serialize(100.0f, IsPropertySaveable.Yes, description: "Fluids boiling below this leave through the light outlet, K."), Editable]
    public float LowCut
    {
        get => lowCut;
        set => SetCut(ref lowCut, value);
    }

    [Serialize(250.0f, IsPropertySaveable.Yes, description: "Fluids boiling above this leave through the heavy outlet, K."), Editable]
    public float HighCut
    {
        get => highCut;
        set => SetCut(ref highCut, value);
    }

    private void SetCut(ref float cut, float value)
    {
        float clamped = MathHelper.Clamp(value, 0.0f, MaxCut > 0.0f ? MaxCut : float.MaxValue);
        if (clamped == cut) { return; }
        cut = clamped;
        sync.MarkDirty();
        RefreshGUI();
    }

    public bool IsRunning { get; private set; }

    /// <summary>Moles per second being separated, averaged.</summary>
    public float Throughput { get; private set; }

    /// <summary>L/s through each outlet.</summary>
    public float FlowOf(Fraction fraction) => passages[(int)fraction].CurrFlow;

    /// <summary>L/s through all outlets together. Drives sounds and animations.</summary>
    public float CurrFlow => passages.Sum(p => p.CurrFlow);

    private double molesThisFrame;

    public FractioningTower(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        FluidNetwork.Register(this);
#if CLIENT
        CreateGUI();
#endif
    }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        LowCut = lowCut;
        HighCut = highCut;
        RefreshGUI();
    }

    protected override void RemoveComponentSpecific()
    {
        base.RemoveComponentSpecific();
        FluidNetwork.Unregister(this);
    }

    /// <summary>Which outlet a fluid goes to. The cuts work in either order.</summary>
    public Fraction FractionOf(FluidType type)
    {
        float low = Math.Min(lowCut, highCut), high = Math.Max(lowCut, highCut);
        return type.BoilingPoint < low ? Fraction.Light : type.BoilingPoint < high ? Fraction.Middle : Fraction.Heavy;
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        FluidNetwork.OnSignal(this, connection);
        if (!HullSim.IsAuthority || !float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float value)) { return; }
        switch (connection.Name)
        {
            case "set_low_cut": LowCut = value; break;
            case "set_high_cut": HighCut = value; break;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        bool powered = PowerConsumption <= 0.0f || HasPower;
        IsRunning = powered && item.Condition > 0.0f;

        float voltageFactor = PowerConsumption <= 0.0f ? 1.0f : Math.Min(Voltage, 1.0f);
        float conditionFactor = MathHelper.Lerp(0.5f, 1.0f, item.Condition / item.MaxCondition);
        foreach (FluidPassage passage in passages)
        {
            passage.Conductance = IsRunning ? FlowConductance * FluidNetwork.PerKilopascal * voltageFactor * conditionFactor : 0.0;
            passage.Update(deltaTime);
        }

        if (HullSim.IsAuthority)
        {
            Throughput = MathHelper.Lerp(Throughput, (float)(molesThisFrame / Math.Max(deltaTime, 1e-4f)), Math.Min(1.0f, deltaTime * 2.0f));
            if (Throughput < 1e-3f) { Throughput = 0.0f; }
            molesThisFrame = 0.0;
        }

        if (IsRunning && CurrFlow > 0.0f) { ApplyStatusEffects(ActionType.OnActive, deltaTime); }
        UpdateNetworking(deltaTime);
    }

    /// <summary>How hard it's working, 0-1. Sets the power draw.</summary>
    public float Activity => RatedThroughput <= 0.0f ? 0.0f : Math.Min(1.0f, Throughput / RatedThroughput);

    public override float GetCurrentPowerConsumption(Connection? connection = null)
    {
        if (connection != powerIn) { return 0.0f; }
        currPowerConsumption = PowerConsumption * Math.Max(Activity, 0.05f);
        item.GetComponent<Repairable>()?.AdjustPowerConsumption(ref currPowerConsumption);
        return currPowerConsumption;
    }

    private FluidPassage? OutletFor(Connection port)
    {
        int index = Array.IndexOf(OutPorts, port.Name);
        return index < 0 ? null : passages[index];
    }

    public bool TryGetPort(Connection port, out double pressure, out double conductance)
    {
        pressure = conductance = 0.0;
        if (port.Name != InPort)
        {
            return OutletFor(port) is FluidPassage outlet && outlet.TryGetPort(port, out pressure, out conductance);
        }
        // The feed has to push against the highest of the outlet lines.
        bool open = false;
        foreach (FluidPassage passage in passages)
        {
            if (!passage.TryGetPort(port, out double p, out double c)) { continue; }
            pressure = open ? Math.Max(pressure, p) : p;
            conductance = c;
            open = true;
        }
        return open;
    }

    public void OnNetworkPressure(Connection port, double pressure, double conductance)
    {
        if (port.Name == InPort)
        {
            foreach (FluidPassage passage in passages) { passage.OnNetworkPressure(port, pressure, conductance); }
        }
        else
        {
            OutletFor(port)?.OnNetworkPressure(port, pressure, conductance);
        }
    }

    public void OnNetworkPhases(Connection port, PhaseMask accepted) => OutletFor(port)?.OnNetworkPhases(port, accepted);

    public PhaseMask AcceptedPhases(Connection port)
    {
        if (port.Name != InPort) { return PhaseMask.None; }
        PhaseMask phases = PhaseMask.None;
        foreach (FluidPassage passage in passages) { phases |= passage.AcceptedPhases(port); }
        return phases;
    }

    public double MaxOutflow(Connection port, double targetPressure, PhaseMask phases) => OutletFor(port)?.MaxOutflow(port, phases) ?? 0.0;

    /// <summary>A fraction with nowhere to go backs the whole tower up.</summary>
    public double MaxInflow(Connection port, double targetPressure)
        => port.Name == InPort ? passages.Min(p => p.MaxInflow(port)) : 0.0;

    public FluidPacket Extract(Connection port, double liters, PhaseMask phases) => OutletFor(port)?.Extract(port, liters, phases) ?? new FluidPacket();

    private readonly FluidPacket[] split = { new(), new(), new() };

    public void Insert(Connection port, FluidPacket fluid, double liters)
    {
        if (port.Name != InPort || fluid.IsEmpty) { return; }
        foreach (FluidPacket part in split) { part.Clear(); }

        float liquidTemperature = fluid.Liquid.Temperature, gasTemperature = fluid.Gas.Temperature;
        foreach (var (type, moles) in fluid.Liquid.Moles) { split[(int)FractionOf(type)].Liquid.Add(type, moles, liquidTemperature); }
        foreach (var (type, moles) in fluid.Gas.Moles) { split[(int)FractionOf(type)].Gas.Add(type, moles, gasTemperature); }
        molesThisFrame += fluid.Liquid.TotalMoles + fluid.Gas.TotalMoles;

        // Share the drawn volume out: liquid by its own volume, the rest by moles of gas.
        double liquidLiters = Math.Min(liters, fluid.Liquid.TotalLiquidVolume);
        double gasLiters = liters - liquidLiters, gasMoles = fluid.Gas.TotalMoles;
        for (int i = 0; i < split.Length; i++)
        {
            FluidPacket part = split[i];
            if (part.IsEmpty) { continue; }
            double partLiters = Math.Min(part.Liquid.TotalLiquidVolume, liquidLiters) +
                (gasMoles > 0.0 ? gasLiters * part.Gas.TotalMoles / gasMoles : 0.0);
            passages[i].Insert(port, part.Copy(), partLiters);
        }
    }

    private readonly SyncThrottle sync = new();
    private (float Light, float Middle, float Heavy, float Throughput) sentReadouts;

    private static bool Differs(float a, float b) => Math.Abs(a - b) > Math.Max(1.0f, Math.Abs(b) * 0.02f);

    private bool ReadoutsChanged =>
        Differs(FlowOf(Fraction.Light), sentReadouts.Light) ||
        Differs(FlowOf(Fraction.Middle), sentReadouts.Middle) ||
        Differs(FlowOf(Fraction.Heavy), sentReadouts.Heavy) ||
        Math.Abs(Throughput - sentReadouts.Throughput) > Math.Max(0.01f, sentReadouts.Throughput * 0.05f);

    private void UpdateNetworking(float deltaTime) => sync.Update(this, deltaTime, ReadoutsChanged);

    partial void RefreshGUI();

    private void WriteState(IWriteMessage msg)
    {
        sentReadouts = (FlowOf(Fraction.Light), FlowOf(Fraction.Middle), FlowOf(Fraction.Heavy), Throughput);
        msg.WriteSingle(lowCut);
        msg.WriteSingle(highCut);
        foreach (FluidPassage passage in passages) { msg.WriteSingle(passage.CurrFlow); }
        msg.WriteSingle(Throughput);
    }

    private void ReadState(IReadMessage msg)
    {
        LowCut = msg.ReadSingle();
        HighCut = msg.ReadSingle();
        foreach (FluidPassage passage in passages) { passage.CurrFlow = msg.ReadSingle(); }
        Throughput = msg.ReadSingle();
    }
}
