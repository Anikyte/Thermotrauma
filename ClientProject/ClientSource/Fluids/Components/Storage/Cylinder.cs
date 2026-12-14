using System.Text;
using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class Cylinder
{
    private GUIButton? valveButton;

    public override bool RecreateGUIOnResolutionChange => true;

    public void ClientEventRead(IReadMessage msg, float sendingTime) => ReadState(msg);

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null) => msg.WriteBoolean(Open);

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.85f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.03f
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.15f), layout.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.55f), layout.RectTransform), "", font: GUIStyle.SmallFont, wrap: true)
        {
            TextGetter = () => Describe()
        };
        valveButton = new GUIButton(new RectTransform(new Vector2(1.0f, 0.2f), layout.RectTransform), ValveText)
        {
            OnClicked = (_, _) =>
            {
                Open = !Open;
                if (GameMain.Client != null) { item.CreateClientEvent(this); }
                return true;
            }
        };
    }

    private string ValveText => Open ? "Close valve" : "Open valve";

    partial void RefreshGUI()
    {
        if (valveButton != null) { valveButton.Text = ValveText; }
    }

    public override void AddTooltipInfo(ref LocalizedString name, ref LocalizedString description)
    {
        description += "\n" + Describe();
    }

    /// <summary>Pressure, temperature and contents, one fluid per line.</summary>
    public string Describe()
    {
        var text = new StringBuilder();
        text.Append($"{PressureKilopascals:0.#} / {MaxPressure:0} kPa    {contents.Temperature:0.#} K");
        if (Open) { text.Append("    Valve open"); }
        if (contents.IsEmpty)
        {
            text.Append("\nEmpty");
            return text.ToString();
        }
        foreach (FluidType type in contents.Liquids.Moles.Keys.Union(contents.Gases.Moles.Keys).OrderBy(t => t.Name))
        {
            double liquid = contents.Liquids.GetMoles(type), gas = contents.Gases.GetMoles(type);
            string phase = liquid > 0.0 && gas > 0.0 ? "gas + liquid" : liquid > 0.0 ? "liquid" : "gas";
            text.Append($"\n  {type.Name}: {liquid + gas:0.##} mol ({phase})");
        }
        return text.ToString();
    }
}
