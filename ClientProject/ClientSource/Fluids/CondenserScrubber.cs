using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class CondenserScrubber
{
    public override bool RecreateGUIOnResolutionChange => true;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.85f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.03f
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);

        var fillBar = new GUIProgressBar(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), 0.0f)
        {
            ProgressGetter = () => (float)FillRatio
        };
        new GUITextBlock(new RectTransform(Vector2.One, fillBar.RectTransform), "", textAlignment: Alignment.Center, font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Condensate: {Condensate.TotalLiquidVolume:0.##} / {Capacity:0} L"
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => CoolantFlow > 0.0f ? $"Coils: {CoilTemperature:0.#} K    Coolant: {CoolantFlow:0.#} L/s" : "Coils: no coolant flow"
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => AirFlow > 0.0f ? $"Air: {AirFlow:0.#} L/s, out at {AirOutletTemperature:0.#} K" : "Air: no flow"
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Condensing: {CondensingRate:0.###} L/min"
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.3f), layout.RectTransform), "", font: GUIStyle.SmallFont, wrap: true)
        {
            TextGetter = () => Condensate.IsEmpty
                ? "Tank empty"
                : string.Join("\n", Condensate.Moles.Keys.Select(type => $"{type.Name}: {Condensate.GetLiquidVolume(type):0.##} L"))
        };
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime) => ReadState(msg);
}
