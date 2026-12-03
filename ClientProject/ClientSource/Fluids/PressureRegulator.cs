using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class PressureRegulator
{
    private GUINumberInput? pressureInput;

    public override bool RecreateGUIOnResolutionChange => true;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.8f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.03f
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.2f), layout.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);

        var setRow = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.2f), layout.RectTransform), isHorizontal: true) { Stretch = true };
        new GUITextBlock(new RectTransform(new Vector2(0.5f, 1.0f), setRow.RectTransform), "Outlet (kPa)", font: GUIStyle.SubHeadingFont);
        pressureInput = new GUINumberInput(new RectTransform(new Vector2(0.5f, 1.0f), setRow.RectTransform), NumberType.Float)
        {
            MinValueFloat = 0.0f,
            MaxValueFloat = MaxSetPressure,
            ValueStep = 10.0f,
            DecimalsToDisplay = 1,
            FloatValue = SetPressure
        };
        pressureInput.OnValueChanged = input =>
        {
            if (Math.Abs(input.FloatValue - SetPressure) < 0.01f) { return; }
            SetPressure = input.FloatValue;
            if (GameMain.Client != null) { item.CreateClientEvent(this); }
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"In: {DisplayInletPressure / 1000.0:0.#} kPa    Out: {DisplayOutletPressure / 1000.0:0.#} kPa"
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => CurrFlow > 0.0f ? $"Flow: {CurrFlow:0.#} L/s" : "Flow: none"
        };
    }

    partial void RefreshGUI()
    {
        if (pressureInput == null) { return; }
        pressureInput.MaxValueFloat = MaxSetPressure;
        if (!pressureInput.TextBox.Selected && Math.Abs(pressureInput.FloatValue - SetPressure) >= 0.01f)
        {
            pressureInput.FloatValue = SetPressure;
        }
    }

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null)
    {
        msg.WriteSingle(setPressure);
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime)
    {
        SetPressure = msg.ReadSingle();
        ReadReadouts(msg);
    }
}
