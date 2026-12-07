using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class RoomHeater
{
    private GUITickBox? powerLight;
    private GUITickBox? onSwitch;
    private GUINumberInput? targetInput;

    public override bool RecreateGUIOnResolutionChange => true;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.8f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.03f
        };

        var header = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.2f), layout.RectTransform), isHorizontal: true) { Stretch = true };
        new GUITextBlock(new RectTransform(new Vector2(0.6f, 1.0f), header.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);
        powerLight = new GUITickBox(new RectTransform(new Vector2(0.4f, 1.0f), header.RectTransform),
            TextManager.Get("PowerLabel"), font: GUIStyle.SubHeadingFont, style: "IndicatorLightPower")
        {
            CanBeFocused = false
        };

        onSwitch = new GUITickBox(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "On", font: GUIStyle.SubHeadingFont)
        {
            Selected = IsOn,
            OnSelected = box =>
            {
                if (box.Selected == IsOn) { return true; }
                IsOn = box.Selected;
                if (GameMain.Client != null) { item.CreateClientEvent(this); }
                return true;
            }
        };

        var targetRow = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.2f), layout.RectTransform), isHorizontal: true) { Stretch = true };
        new GUITextBlock(new RectTransform(new Vector2(0.5f, 1.0f), targetRow.RectTransform), "Target (K)", font: GUIStyle.SubHeadingFont);
        targetInput = new GUINumberInput(new RectTransform(new Vector2(0.5f, 1.0f), targetRow.RectTransform), NumberType.Float)
        {
            MinValueFloat = 0.0f,
            MaxValueFloat = MaxTemperature,
            ValueStep = 5.0f,
            DecimalsToDisplay = 0,
            FloatValue = TargetTemperature
        };
        targetInput.OnValueChanged = input =>
        {
            if (Math.Abs(input.FloatValue - TargetTemperature) < 0.01f) { return; }
            TargetTemperature = input.FloatValue;
            if (GameMain.Client != null) { item.CreateClientEvent(this); }
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Room: {RoomTemperature:0.#} K"
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Heating: {HeatingPower:0.#} / {PowerConsumption:0} kW"
        };
    }

    public override void UpdateHUDComponentSpecific(Character character, float deltaTime, Camera cam)
    {
        if (powerLight != null) { powerLight.Selected = PowerConsumption <= 0.0f || HasPower; }
    }

    partial void RefreshGUI()
    {
        if (onSwitch != null && onSwitch.Selected != IsOn) { onSwitch.Selected = IsOn; }
        if (targetInput == null) { return; }
        targetInput.MaxValueFloat = MaxTemperature;
        if (!targetInput.TextBox.Selected && Math.Abs(targetInput.FloatValue - TargetTemperature) >= 0.01f)
        {
            targetInput.FloatValue = TargetTemperature;
        }
    }

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null)
    {
        msg.WriteBoolean(IsOn);
        msg.WriteSingle(TargetTemperature);
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime) => ReadState(msg);
}
