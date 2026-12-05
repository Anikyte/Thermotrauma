using System.Collections.Immutable;
using Barotrauma;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Thermotrauma.Fluids;

/// <summary>
/// Debug panel for any item with fluid parts: the one you have selected, are hovering over, or have the cursor on.
/// For every fluid port it shows the device's own pressure there, the pressure of the line beyond, the flow, and the
/// temperature and makeup of what last went through the port and through the pipe. Below that, the room the item is
/// in. In multiplayer the server records the port readings and sends those of the inspected item.
/// </summary>
public static class FluidInspector
{
    /// <summary>Toggled with the "fluidinspector" console command.</summary>
    public static bool Enabled = true;

    private const float RewatchInterval = 2.0f;

    private static ushort watchedId;
    private static float rewatchTimer;
    private static FluidPortsMessage? latest;

    public static void OnPortsReceived(FluidPortsMessage message) => latest = message;

    public static void Toggle(string[] args)
    {
        Enabled = !Enabled;
        Plugin.DebugConsole.NewMessage($"Fluid inspector {(Enabled ? "on" : "off")}", Color.White);
    }

    private static Item? FindTarget(Character character)
    {
        if (character.SelectedItem is Item selected && PortReadings.IsFluidItem(selected)) { return selected; }
        if (character.FocusedItem is Item focused && PortReadings.IsFluidItem(focused)) { return focused; }
        Vector2 cursor = character.CursorWorldPosition;
        foreach (Item item in Item.ItemList)
        {
            if (!item.HiddenInGame && item.IsMouseOn(cursor) && PortReadings.IsFluidItem(item)) { return item; }
        }
        return null;
    }

    /// <summary>Tells the server which item to send readings for, when it changes and every so often in case it forgot.</summary>
    private static void Watch(Item? target, float deltaTime)
    {
        if (GameMain.Client == null) { return; }
        ushort id = target?.ID ?? Entity.NullEntityID;
        rewatchTimer -= deltaTime;
        if (id == watchedId && (id == Entity.NullEntityID || rewatchTimer > 0.0f)) { return; }
        watchedId = id;
        rewatchTimer = RewatchInterval;
        Plugin.GameNetwork.Send(ThermoNetHeader.FluidWatch, new FluidWatchMessage(id));
    }

    public static void Draw(SpriteBatch spriteBatch, Character character)
    {
        Item? target = Enabled && character == Character.Controlled ? FindTarget(character) : null;
        Watch(target, (float)Timing.Step);
        if (target == null) { return; }

        var lines = new List<(string Text, Color Color)> { (target.Name, Color.White) };

        ImmutableArray<FluidPortData>? ports = null;
        if (HullSim.IsAuthority) { ports = PortReadings.Collect(target); }
        else if (latest is { } message && message.ItemId == target.ID) { ports = message.Ports; }

        if (ports == null)
        {
            lines.Add(("Waiting for port readings...", Color.Orange));
        }
        else
        {
            foreach (FluidPortData port in ports)
            {
                lines.Add(($"{port.Name} ({(port.IsOutput ? "out" : "in")})", Color.Yellow));
                if (!port.Connected)
                {
                    lines.Add(("   No pipe", Color.Gray));
                }
                else
                {
                    string own = float.IsNaN(port.PortPressure) ? "closed" : $"{port.PortPressure / 1000.0f:0.0} kPa";
                    lines.Add(($"   Port {own} | Line {port.LinePressure / 1000.0f:0.0} kPa | Flow {port.Flow:0.##} L/s", Color.White));
                }
                AddSample(lines, "   Through port", port.Port);
                if (port.Connected) { AddSample(lines, $"   Pipe ({port.PipeFlow:0.##} L/s)", port.Pipe); }
            }
        }

        lines.Add(("Room", Color.Yellow));
        foreach (var (text, color) in HullFluidsReadout.Describe(target.CurrentHull, target.WorldPosition.Y))
        {
            lines.Add(("   " + text, color));
        }

        DrawPanel(spriteBatch, lines);
    }

    private static void AddSample(List<(string, Color)> lines, string label, FluidSample sample)
    {
        if (sample.IsEmpty)
        {
            lines.Add(($"{label}: nothing yet", Color.Gray));
            return;
        }
        lines.Add(($"{label}: {sample.Temperature:0.0} K", Color.LightGray));
        if (!sample.Liquids.IsDefaultOrEmpty) { lines.Add(($"      Liquid: {Composition(sample.Liquids)}", Color.LightBlue)); }
        if (!sample.Gases.IsDefaultOrEmpty) { lines.Add(($"      Gas: {Composition(sample.Gases)}", Color.LightGreen)); }
    }

    /// <summary>Mole percentages, largest first.</summary>
    private static string Composition(ImmutableArray<FluidAmount> amounts)
    {
        double total = amounts.Sum(a => (double)a.Moles);
        if (total <= 0.0) { return "none"; }
        return string.Join(", ", amounts
            .OrderByDescending(a => a.Moles)
            .Select(a => $"{FluidTypes.Get(a.Fluid)?.Name ?? a.Fluid.Value} {a.Moles / total * 100.0:0.#}%"));
    }

    private static void DrawPanel(SpriteBatch spriteBatch, List<(string Text, Color Color)> lines)
    {
        GUIFont font = GUIStyle.SmallFont;
        float lineHeight = font.MeasureString("Ay").Y;
        float width = lines.Max(l => font.MeasureString(l.Text).X);
        const float padding = 8.0f;
        var position = new Vector2(20.0f * GUI.Scale, GameMain.GraphicsHeight * 0.12f);
        GUI.DrawRectangle(spriteBatch, position - new Vector2(padding),
            new Vector2(width, lineHeight * lines.Count) + new Vector2(padding * 2.0f), Color.Black * 0.75f, isFilled: true);
        for (int i = 0; i < lines.Count; i++)
        {
            GUI.DrawString(spriteBatch, position + new Vector2(0.0f, lineHeight * i), lines[i].Text, lines[i].Color, font: font);
        }
    }
}

[HarmonyPatch(typeof(CharacterHUD), nameof(CharacterHUD.Draw))]
public static class FluidInspectorPatch
{
    public static void Postfix(SpriteBatch spriteBatch, Character character)
    {
        if (GUI.DisableHUD) { return; }
        FluidInspector.Draw(spriteBatch, character);
    }
}
