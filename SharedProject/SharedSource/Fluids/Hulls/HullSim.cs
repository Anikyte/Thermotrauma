using Barotrauma;

namespace Thermotrauma.Fluids;

internal static class HullSim
{
    /// <summary>Hull state is simulated on the server and in singleplayer; clients only receive it.</summary>
    public static bool IsAuthority => GameMain.NetworkMember is not { IsClient: true };
}
