using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class FluidVent
{
    public override bool RecreateGUIOnResolutionChange => true;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.8f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.03f
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.25f), layout.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.2f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => phases switch
            {
                PhaseMask.Liquid => "Passes: liquid only",
                PhaseMask.Gas => "Passes: gas only",
                _ => "Passes: liquid and gas"
            }
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.2f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => (item.CurrentHull == null ? "Sea" : "Room") + $" pressure: {Pressure / 1000.0:0.#} kPa"
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.2f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => CurrFlow switch
            {
                > 0.0f => $"Flow: {CurrFlow:0.#} L/s in",
                < 0.0f => $"Flow: {-CurrFlow:0.#} L/s out",
                _ => "Flow: none"
            }
        };
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime)
    {
        CurrFlow = msg.ReadSingle();
    }
}
