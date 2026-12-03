using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class Electrolyser
{
    private GUITickBox? powerLight;

    public override bool RecreateGUIOnResolutionChange => true;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.85f), GuiFrame.RectTransform, Anchor.Center))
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

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.1f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => Status
        };

        Bar(() => (float)WaterFillRatio, () => $"Water: {Water.TotalLiquidVolume:0.#} / {WaterCapacity:0} L");
        Bar(() => BufferRatio(oxygen), () => $"Oxygen: {oxygen.Pressure / 1000.0:0} / {OutputPressure:0} kPa");
        Bar(() => BufferRatio(hydrogen), () => $"Hydrogen: {hydrogen.Pressure / 1000.0:0} / {OutputPressure:0} kPa");

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.1f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Splitting: {SplitRate * FluidTypes.Water.MolarMass / 1000.0f * 60.0f:0.##} L water/min    Power: {PowerConsumption * Math.Max(Activity, 0.02f):0} kW"
        };

        void Bar(Func<float> progress, Func<string> text)
        {
            var bar = new GUIProgressBar(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), 0.0f)
            {
                ProgressGetter = () => progress()
            };
            new GUITextBlock(new RectTransform(Vector2.One, bar.RectTransform), "", textAlignment: Alignment.Center, font: GUIStyle.SmallFont)
            {
                TextGetter = () => text()
            };
        }
    }

    private float BufferRatio(FluidVessel buffer)
        => OutputPressure <= 0.0f ? 0.0f : (float)Math.Clamp(buffer.Pressure / (OutputPressure * 1000.0), 0.0, 1.0);

    private string Status
    {
        get
        {
            if (item.Condition <= 0.0f) { return "Broken"; }
            if (PowerConsumption > 0.0f && !HasPower) { return "No power"; }
            if (Activity > 0.01f) { return "Splitting water"; }
            if (Water.GetMoles(FluidTypes.Water) <= 0.0) { return "No water"; }
            if (BufferRatio(oxygen) >= 0.99f || BufferRatio(hydrogen) >= 0.99f) { return "Outputs full"; }
            return "Idle";
        }
    }

    public override void UpdateHUDComponentSpecific(Character character, float deltaTime, Camera cam)
    {
        if (powerLight != null) { powerLight.Selected = PowerConsumption <= 0.0f || HasPower; }
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime) => ReadState(msg);
}
