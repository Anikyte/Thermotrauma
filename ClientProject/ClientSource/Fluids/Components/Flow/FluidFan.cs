using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class FluidFan
{
    private GUITickBox? powerLight;
    private GUIScrollBar? speedSlider;

    public override bool RecreateGUIOnResolutionChange => true;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.8f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.03f
        };

        var header = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.18f), layout.RectTransform), isHorizontal: true) { Stretch = true };
        new GUITextBlock(new RectTransform(new Vector2(0.6f, 1.0f), header.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);
        powerLight = new GUITickBox(new RectTransform(new Vector2(0.4f, 1.0f), header.RectTransform),
            TextManager.Get("PowerLabel"), font: GUIStyle.SubHeadingFont, style: "IndicatorLightPower")
        {
            CanBeFocused = false
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "", font: GUIStyle.SubHeadingFont)
        {
            TextGetter = () => $"Speed: {(int)Math.Round(FanSpeed)} %"
        };
        speedSlider = new GUIScrollBar(new RectTransform(new Vector2(1.0f, 0.18f), layout.RectTransform), barSize: 0.1f, style: "DeviceSlider")
        {
            Step = 0.05f,
            BarScroll = FanSpeed / 100.0f,
            OnMoved = (_, barScroll) =>
            {
                float newSpeed = barScroll * 100.0f;
                if (Math.Abs(newSpeed - FanSpeed) < 0.1f) { return false; }
                FanSpeed = newSpeed;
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
            TextGetter = () => $"Flow: {CurrFlow:0.#} L/s    Gas: {GasShare * 100.0f:0} %"
        };
    }

    public override void UpdateHUDComponentSpecific(Character character, float deltaTime, Camera cam)
    {
        if (powerLight != null) { powerLight.Selected = PowerConsumption <= 0.0f || HasPower; }
    }

    partial void RefreshGUI()
    {
        if (speedSlider != null && GUIScrollBar.DraggingBar != speedSlider) { speedSlider.BarScroll = FanSpeed / 100.0f; }
    }

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null)
    {
        msg.WriteSingle(speed);
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime)
    {
        FanSpeed = msg.ReadSingle();
        ReadReadouts(msg);
    }
}
