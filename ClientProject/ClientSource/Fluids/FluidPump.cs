using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class FluidPump
{
    private GUITickBox? powerLight;
    private GUIScrollBar? speedSlider;
    private GUINumberInput? headInput;

    public override bool RecreateGUIOnResolutionChange => true;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.8f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.03f
        };

        var header = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), isHorizontal: true) { Stretch = true };
        new GUITextBlock(new RectTransform(new Vector2(0.6f, 1.0f), header.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);
        powerLight = new GUITickBox(new RectTransform(new Vector2(0.4f, 1.0f), header.RectTransform),
            TextManager.Get("PowerLabel"), font: GUIStyle.SubHeadingFont, style: "IndicatorLightPower")
        {
            CanBeFocused = false
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), "", font: GUIStyle.SubHeadingFont)
        {
            TextGetter = () => $"Speed: {(int)Math.Round(Speed)} %"
        };
        speedSlider = new GUIScrollBar(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), barSize: 0.1f, style: "DeviceSlider")
        {
            Step = 0.05f,
            BarScroll = Speed / 100.0f,
            OnMoved = (_, barScroll) =>
            {
                float newSpeed = barScroll * 100.0f;
                if (Math.Abs(newSpeed - Speed) < 0.1f) { return false; }
                Speed = newSpeed;
                SendSettings();
                return true;
            }
        };

        var headRow = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), isHorizontal: true) { Stretch = true };
        new GUITextBlock(new RectTransform(new Vector2(0.5f, 1.0f), headRow.RectTransform), "Head pressure (kPa)", font: GUIStyle.SubHeadingFont);
        headInput = new GUINumberInput(new RectTransform(new Vector2(0.5f, 1.0f), headRow.RectTransform), NumberType.Float)
        {
            MinValueFloat = 0.0f,
            MaxValueFloat = MaxHeadPressure,
            ValueStep = 100.0f,
            DecimalsToDisplay = 0,
            FloatValue = HeadPressure
        };
        headInput.OnValueChanged = input =>
        {
            if (Math.Abs(input.FloatValue - HeadPressure) < 0.01f) { return; }
            HeadPressure = input.FloatValue;
            SendSettings();
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Inlet: {InletPressure / 1000.0:0.#} kPa    Outlet: {OutletPressure / 1000.0:0.#} kPa"
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Flow: {CurrFlow:0.#} L/s (max {MaxFlow * Speed / 100.0f:0.#} L/s)"
        };
    }

    public override void UpdateHUDComponentSpecific(Character character, float deltaTime, Camera cam)
    {
        if (powerLight != null) { powerLight.Selected = PowerConsumption <= 0.0f || HasPower; }
    }

    private void SendSettings()
    {
        if (GameMain.Client != null) { item.CreateClientEvent(this); }
    }

    partial void RefreshGUI()
    {
        if (headInput != null) { headInput.MaxValueFloat = MaxHeadPressure; }
        if (speedSlider != null && GUIScrollBar.DraggingBar != speedSlider) { speedSlider.BarScroll = Speed / 100.0f; }
        if (headInput != null && !headInput.TextBox.Selected && Math.Abs(headInput.FloatValue - HeadPressure) >= 0.01f)
        {
            headInput.FloatValue = HeadPressure;
        }
    }

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null)
    {
        WriteSettings(msg);
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime)
    {
        ReadSettings(msg);
        ReadReadouts(msg);
    }
}
