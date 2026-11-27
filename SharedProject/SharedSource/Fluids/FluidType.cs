using Barotrauma;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <param name="Density">Liquid density in g/mL.</param>
/// <param name="MeltingPoint">K</param>
/// <param name="BoilingPoint">K at 1 atm.</param>
/// <param name="CriticalTemperature">K</param>
/// <param name="CriticalPressure">Pa</param>
/// <param name="LatentHeat">Latent heat of vaporization in J/mol.</param>
/// <param name="SpecificHeat">J/(g·K)</param>
/// <param name="MolarMass">g/mol</param>
public sealed record FluidType(
    Identifier Identifier,
    string Name,
    float Density,
    float MeltingPoint,
    float BoilingPoint,
    float CriticalTemperature,
    float CriticalPressure,
    float LatentHeat,
    float SpecificHeat,
    float MolarMass,
    Color Color)
{
    /// <summary>Moles of this fluid that occupy the given liquid volume.</summary>
    public double MolesPerLiter => Density * 1000.0 / MolarMass;
}

/// <summary>
/// Registry of fluid types. Hardcoded for now; mirrors ContentPackageBuilder/Content/Fluids.xml.
/// </summary>
public static class FluidTypes
{
    private static readonly Dictionary<Identifier, FluidType> types = new();
    private static readonly List<FluidType> ordered = new();

    public static IReadOnlyList<FluidType> All => ordered;

    public static readonly FluidType Oxygen = Register(new FluidType(
        "oxygen".ToIdentifier(), "Oxygen",
        Density: 1.141f, MeltingPoint: 54.36f, BoilingPoint: 90.18f,
        CriticalTemperature: 154.58f, CriticalPressure: 5043000f,
        LatentHeat: 6816f, SpecificHeat: 0.918f, MolarMass: 32f,
        Color: new Color(0x00, 0x00, 0x19, 0x50)));

    public static readonly FluidType Nitrogen = Register(new FluidType(
        "nitrogen".ToIdentifier(), "Nitrogen",
        Density: 0.807f, MeltingPoint: 63.15f, BoilingPoint: 77.36f,
        CriticalTemperature: 126.2f, CriticalPressure: 3396000f,
        LatentHeat: 5560f, SpecificHeat: 1.04f, MolarMass: 28f,
        Color: new Color(0xC8, 0xD2, 0xFF, 0x30)));

    public static readonly FluidType Water = Register(new FluidType(
        "water".ToIdentifier(), "Water",
        Density: 1.000f, MeltingPoint: 273.15f, BoilingPoint: 373.15f,
        CriticalTemperature: 647f, CriticalPressure: 22060000f,
        LatentHeat: 40802f, SpecificHeat: 4.186f, MolarMass: 18f,
        Color: new Color(0x00, 0xFF, 0xFF, 0x50)));

    public static readonly FluidType Methane = Register(new FluidType(
        "methane".ToIdentifier(), "Methane",
        Density: 0.422f, MeltingPoint: 90.7f, BoilingPoint: 111.7f,
        CriticalTemperature: 190.8f, CriticalPressure: 4640000f,
        LatentHeat: 8200f, SpecificHeat: 2.2f, MolarMass: 16f,
        Color: new Color(0x00, 0xFF, 0x19, 0xFF)));

    public static readonly FluidType CarbonDioxide = Register(new FluidType(
        "carbondioxide".ToIdentifier(), "Carbon Dioxide",
        Density: 1.18f, MeltingPoint: 216.6f, BoilingPoint: 194.7f,
        CriticalTemperature: 304.19f, CriticalPressure: 7380000f,
        LatentHeat: 25257f, SpecificHeat: 0.846f, MolarMass: 44f,
        Color: new Color(0x14, 0x14, 0x14, 0x50)));

    public static readonly FluidType Blood = Register(new FluidType(
        "blood".ToIdentifier(), "Blood",
        Density: 1.060f, MeltingPoint: 273.15f, BoilingPoint: 353.15f,
        CriticalTemperature: 647f, CriticalPressure: 22060000f,
        LatentHeat: 40000f, SpecificHeat: 3.5f, MolarMass: 65f,
        Color: new Color(0xFF, 0x0F, 0x0F, 0xFF)));

    private static FluidType Register(FluidType type)
    {
        types[type.Identifier] = type;
        ordered.Add(type);
        return type;
    }

    public static bool TryGet(Identifier identifier, out FluidType type)
        => types.TryGetValue(identifier, out type!);

    public static FluidType? Get(Identifier identifier)
        => types.TryGetValue(identifier, out var type) ? type : null;
}
