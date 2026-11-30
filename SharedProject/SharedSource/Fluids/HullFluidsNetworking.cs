using System.Collections.Immutable;
using Barotrauma;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public enum ThermoNetHeader
{
    HullFluids
}

[NetworkSerialize]
public readonly record struct FluidAmount(Identifier Fluid, float Moles) : INetSerializableStruct;

[NetworkSerialize]
public readonly record struct HullFluidsMessage(
    ushort HullId,
    float LiquidTemperature,
    float GasTemperature,
    ImmutableArray<FluidAmount> Liquids,
    ImmutableArray<FluidAmount> Gases) : INetSerializableStruct;

public sealed partial class HullFluids
{
    public HullFluidsMessage ToMessage() => new(
        Hull.ID,
        LiquidTemperature,
        GasTemperature,
        ToAmounts(Liquids),
        ToAmounts(Gases));

    private static ImmutableArray<FluidAmount> ToAmounts(FluidMixture pool)
        => pool.Moles.Select(kvp => new FluidAmount(kvp.Key.Identifier, (float)kvp.Value)).ToImmutableArray();
}
