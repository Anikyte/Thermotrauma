using Barotrauma;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class CylinderEvacuator
{
    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.85f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.02f
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.1f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => Held is not Cylinder t ? "No cylinder"
                : t.Contents.IsEmpty ? "Evacuated"
                : !IsRunning ? "No power"
                : Activity > 0.0f ? "Evacuating" : "Waiting: discharge line is full"
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.1f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Receiver: {receiver.TopPressure / 1000.0:0.#} / {DischargePressure:0} kPa"
        };

        AddCylinderReadout(layout, 0.55f, () => Held);
    }
}
