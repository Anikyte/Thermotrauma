using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class CylinderFiller
{
    private GUINumberInput? pressureInput;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.85f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.02f
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);

        var pressureRow = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), isHorizontal: true) { Stretch = true };
        new GUITextBlock(new RectTransform(new Vector2(0.5f, 1.0f), pressureRow.RectTransform), "Fill pressure (kPa)", font: GUIStyle.SubHeadingFont);
        pressureInput = new GUINumberInput(new RectTransform(new Vector2(0.5f, 1.0f), pressureRow.RectTransform), NumberType.Float)
        {
            MinValueFloat = 0.0f,
            MaxValueFloat = MaxFillPressure,
            ValueStep = 100.0f,
            DecimalsToDisplay = 0,
            FloatValue = FillPressure
        };
        pressureInput.OnValueChanged = input =>
        {
            if (Math.Abs(input.FloatValue - FillPressure) < 0.01f) { return; }
            FillPressure = input.FloatValue;
            if (GameMain.Client != null) { item.CreateClientEvent(this); }
        };

        var bar = new GUIProgressBar(new RectTransform(new Vector2(1.0f, 0.1f), layout.RectTransform), 0.0f)
        {
            ProgressGetter = () => Held is Cylinder t && TargetFor(t, FillPressure) > 0.0f
                ? (float)Math.Clamp(t.PressureKilopascals / TargetFor(t, FillPressure), 0.0, 1.0) : 0.0f
        };
        new GUITextBlock(new RectTransform(Vector2.One, bar.RectTransform), "", textAlignment: Alignment.Center, font: GUIStyle.SmallFont)
        {
            TextGetter = () => Held is Cylinder t
                ? t.PressureKilopascals >= TargetFor(t, FillPressure) * 0.99 ? "Full" : $"Filling to {TargetFor(t, FillPressure):0} kPa"
                : "No cylinder"
        };

        AddCylinderReadout(layout, 0.5f, () => Held);
    }

    protected override void RefreshGUI()
    {
        if (pressureInput == null) { return; }
        pressureInput.MaxValueFloat = MaxFillPressure;
        if (!pressureInput.TextBox.Selected && Math.Abs(pressureInput.FloatValue - FillPressure) >= 0.01f)
        {
            pressureInput.FloatValue = FillPressure;
        }
    }

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null) => msg.WriteSingle(FillPressure);
}
