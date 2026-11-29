using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class FluidValve
{
    private GUIScrollBar? openingSlider;

    public override bool RecreateGUIOnResolutionChange => true;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.8f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.03f
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.18f), layout.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "", font: GUIStyle.SubHeadingFont)
        {
            TextGetter = () => $"Valve: {(int)Math.Round(Opening)} % open"
        };
        openingSlider = new GUIScrollBar(new RectTransform(new Vector2(1.0f, 0.18f), layout.RectTransform), barSize: 0.1f, style: "DeviceSlider")
        {
            Step = 0.05f,
            BarScroll = Opening / 100.0f,
            OnMoved = (_, barScroll) =>
            {
                float newOpening = barScroll * 100.0f;
                if (Math.Abs(newOpening - Opening) < 0.1f) { return false; }
                Opening = newOpening;
                if (GameMain.Client != null) { item.CreateClientEvent(this); }
                return true;
            }
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"In: {DisplayInletPressure / 1000.0:0.#} kPa    Out: {DisplayOutletPressure / 1000.0:0.#} kPa"
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => CurrFlow switch
            {
                > 0.0f => $"Flow: {CurrFlow:0.#} L/s forward",
                < 0.0f => $"Flow: {-CurrFlow:0.#} L/s backward",
                _ => "Flow: none"
            }
        };
    }

    partial void RefreshGUI()
    {
        if (openingSlider != null && GUIScrollBar.DraggingBar != openingSlider) { openingSlider.BarScroll = Opening / 100.0f; }
    }

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null)
    {
        msg.WriteSingle(opening);
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime)
    {
        Opening = msg.ReadSingle();
        ReadReadouts(msg);
    }
}
