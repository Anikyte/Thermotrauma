using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class GasLiquidSeparator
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

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);

        var pressureRow = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.18f), layout.RectTransform), isHorizontal: true) { Stretch = true };
        new GUITextBlock(new RectTransform(new Vector2(0.5f, 1.0f), pressureRow.RectTransform), "Flash pressure (kPa)", font: GUIStyle.SubHeadingFont);
        pressureInput = new GUINumberInput(new RectTransform(new Vector2(0.5f, 1.0f), pressureRow.RectTransform), NumberType.Float)
        {
            MinValueFloat = 0.0f,
            MaxValueFloat = MaxFlashPressure,
            ValueStep = 10.0f,
            DecimalsToDisplay = 0,
            FloatValue = FlashPressure
        };
        pressureInput.OnValueChanged = input =>
        {
            if (Math.Abs(input.FloatValue - FlashPressure) < 0.01f) { return; }
            FlashPressure = input.FloatValue;
            if (GameMain.Client != null) { item.CreateClientEvent(this); }
        };

        var bar = new GUIProgressBar(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), 0.0f)
        {
            ProgressGetter = () => (float)drum.FillRatio
        };
        new GUITextBlock(new RectTransform(Vector2.One, bar.RectTransform), "", textAlignment: Alignment.Center, font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Liquid: {drum.LiquidVolume:0.#} / {Capacity:0} L"
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Drum: {drum.Pressure / 1000.0:0.#} kPa    {drum.Temperature:0.#} K"
        };
    }

    partial void RefreshGUI()
    {
        if (pressureInput == null) { return; }
        pressureInput.MaxValueFloat = MaxFlashPressure;
        if (!pressureInput.TextBox.Selected && Math.Abs(pressureInput.FloatValue - FlashPressure) >= 0.01f)
        {
            pressureInput.FloatValue = FlashPressure;
        }
    }

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null) => msg.WriteSingle(FlashPressure);

    public void ClientEventRead(IReadMessage msg, float sendingTime) => ReadState(msg);
}
