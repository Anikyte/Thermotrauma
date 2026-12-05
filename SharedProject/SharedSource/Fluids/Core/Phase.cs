namespace Thermotrauma.Fluids;

public enum Phase { Liquid, Gas }

[Flags]
public enum PhaseMask : byte
{
    None = 0,
    Liquid = 1,
    Gas = 2,
    Both = Liquid | Gas
}

public static class PhaseMasks
{
    /// <summary>Parses "liquid", "gas" or "both" (anything else).</summary>
    public static PhaseMask Parse(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "liquid" => PhaseMask.Liquid,
        "gas" => PhaseMask.Gas,
        _ => PhaseMask.Both
    };
}
