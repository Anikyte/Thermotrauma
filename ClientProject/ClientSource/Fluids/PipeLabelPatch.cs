using System.Reflection;
using System.Reflection.Emit;
using Barotrauma.Items.Components;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>Colors fluid port labels on connection panels green, the way power ports are red.</summary>
[HarmonyPatch(typeof(Connection), "DrawConnection")]
public static class PipeLabelPatch
{
    public static readonly Color FluidLabelColor = Color.SeaGreen;

    private static readonly MethodInfo SteelBlue = AccessTools.PropertyGetter(typeof(Color), nameof(Color.SteelBlue));

    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction instruction in instructions)
        {
            yield return instruction;
            // The label's background: IsPower ? GUIStyle.Red : Color.SteelBlue.
            if (instruction.Calls(SteelBlue))
            {
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return CodeInstruction.Call(typeof(PipeLabelPatch), nameof(Recolor));
            }
        }
    }

    public static Color Recolor(Color color, Connection connection)
        => FluidNetwork.IsFluidPort(connection) ? FluidLabelColor : color;
}
