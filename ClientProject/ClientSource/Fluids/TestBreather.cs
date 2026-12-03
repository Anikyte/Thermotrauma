using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class TestBreather
{
    private GUINumberInput? peopleInput;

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

        var row = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.2f), layout.RectTransform), isHorizontal: true) { Stretch = true };
        new GUITextBlock(new RectTransform(new Vector2(0.5f, 1.0f), row.RectTransform), "People", font: GUIStyle.SubHeadingFont);
        peopleInput = new GUINumberInput(new RectTransform(new Vector2(0.5f, 1.0f), row.RectTransform), NumberType.Int)
        {
            MinValueInt = 0,
            MaxValueInt = MaxPeople,
            IntValue = People
        };
        peopleInput.OnValueChanged = input =>
        {
            if (input.IntValue == People) { return; }
            People = input.IntValue;
            if (GameMain.Client != null) { item.CreateClientEvent(this); }
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Demand: {People * OxygenPerPerson:0.##} mol/s O₂"
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () =>
            {
                if (item.CurrentHull is not Hull hull) { return "Not in a room"; }
                HullFluids room = HullFluids.Get(hull);
                double co2 = room.PartialPressure(room.Gases.GetMoles(FluidTypes.CarbonDioxide));
                return $"Room O₂: {hull.OxygenPercentage:0.#} %    CO₂: {co2 / 1000.0:0.##} kPa";
            }
        };
    }

    partial void RefreshGUI()
    {
        if (peopleInput != null && !peopleInput.TextBox.Selected && peopleInput.IntValue != People) { peopleInput.IntValue = People; }
    }

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null)
    {
        msg.WriteVariableUInt32((uint)people);
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime)
    {
        People = (int)msg.ReadVariableUInt32();
    }
}
