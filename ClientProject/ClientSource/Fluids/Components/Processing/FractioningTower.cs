using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class FractioningTower
{
    private GUITickBox? powerLight;
    private GUINumberInput? lowInput, highInput;

    public override bool RecreateGUIOnResolutionChange => true;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.85f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.02f
        };

        var header = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), isHorizontal: true) { Stretch = true };
        new GUITextBlock(new RectTransform(new Vector2(0.6f, 1.0f), header.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);
        powerLight = new GUITickBox(new RectTransform(new Vector2(0.4f, 1.0f), header.RectTransform),
            TextManager.Get("PowerLabel"), font: GUIStyle.SubHeadingFont, style: "IndicatorLightPower")
        {
            CanBeFocused = false
        };

        lowInput = CutInput("Low cut (K)", () => LowCut, value => LowCut = value);
        highInput = CutInput("High cut (K)", () => HighCut, value => HighCut = value);

        OutletLine(Fraction.Light, "Light");
        OutletLine(Fraction.Middle, "Middle");
        OutletLine(Fraction.Heavy, "Heavy");

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.1f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Separating: {Throughput:0.##} mol/s    Power: {PowerConsumption * Math.Max(Activity, 0.05f):0} kW"
        };

        GUINumberInput CutInput(string label, Func<float> get, Action<float> set)
        {
            var row = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), isHorizontal: true) { Stretch = true };
            new GUITextBlock(new RectTransform(new Vector2(0.5f, 1.0f), row.RectTransform), label, font: GUIStyle.SubHeadingFont);
            var input = new GUINumberInput(new RectTransform(new Vector2(0.5f, 1.0f), row.RectTransform), NumberType.Float)
            {
                MinValueFloat = 0.0f,
                MaxValueFloat = MaxCut,
                ValueStep = 5.0f,
                DecimalsToDisplay = 1,
                FloatValue = get()
            };
            input.OnValueChanged = numberInput =>
            {
                if (Math.Abs(numberInput.FloatValue - get()) < 0.01f) { return; }
                set(numberInput.FloatValue);
                if (GameMain.Client != null) { item.CreateClientEvent(this); }
            };
            return input;
        }

        void OutletLine(Fraction fraction, string label)
        {
            new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.1f), layout.RectTransform), "", font: GUIStyle.SmallFont, wrap: true)
            {
                TextGetter = () => $"{label} ({FlowOf(fraction):0.#} L/s): {FluidsIn(fraction)}"
            };
        }
    }

    /// <summary>Names of the known fluids that go to an outlet with the current cuts.</summary>
    private string FluidsIn(Fraction fraction)
    {
        var names = FluidTypes.All.Where(t => FractionOf(t) == fraction).OrderBy(t => t.BoilingPoint).Select(t => t.Name).ToList();
        return names.Count == 0 ? "nothing" : string.Join(", ", names);
    }

    public override void UpdateHUDComponentSpecific(Character character, float deltaTime, Camera cam)
    {
        if (powerLight != null) { powerLight.Selected = PowerConsumption <= 0.0f || HasPower; }
    }

    partial void RefreshGUI()
    {
        Refresh(lowInput, LowCut);
        Refresh(highInput, HighCut);

        void Refresh(GUINumberInput? input, float value)
        {
            if (input == null) { return; }
            input.MaxValueFloat = MaxCut;
            if (!input.TextBox.Selected && Math.Abs(input.FloatValue - value) >= 0.01f) { input.FloatValue = value; }
        }
    }

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null)
    {
        msg.WriteSingle(LowCut);
        msg.WriteSingle(HighCut);
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime) => ReadState(msg);
}
