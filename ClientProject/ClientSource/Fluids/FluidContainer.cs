using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class FluidContainer
{
    private GUIProgressBar? fillBar;
    private GUIListBox? contentsList;
    private GUIDropDown? fluidDropDown;

    public override bool RecreateGUIOnResolutionChange => true;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }

        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.85f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.02f
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.1f), layout.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);

        fillBar = new GUIProgressBar(new RectTransform(new Vector2(1.0f, 0.1f), layout.RectTransform), 0.0f)
        {
            ProgressGetter = () => MathHelper.Clamp(FillRatio, 0.0f, 1.0f)
        };
        new GUITextBlock(new RectTransform(Vector2.One, fillBar.RectTransform), "", textAlignment: Alignment.Center, font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"{Contents.TotalLiquidVolume:0.#} / {Capacity:0.#} L"
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.08f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Temperature: {Contents.Temperature:0.#} K    Pressure: {Pressure / 1000.0:0.#} kPa    Mass: {Contents.TotalMass / 1000.0:0.##} kg"
        };

        contentsList = new GUIListBox(new RectTransform(new Vector2(1.0f, 0.5f), layout.RectTransform));

        var controls = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), isHorizontal: true)
        {
            Stretch = true,
            RelativeSpacing = 0.02f
        };
        fluidDropDown = new GUIDropDown(new RectTransform(new Vector2(0.4f, 1.0f), controls.RectTransform), elementCount: FluidTypes.All.Count);
        foreach (FluidType type in FluidTypes.All)
        {
            fluidDropDown.AddItem(type.Name, type);
        }
        fluidDropDown.Select(0);

        AddDebugButton(controls, "Add", DebugAction.Add);
        AddDebugButton(controls, "Drain", DebugAction.Drain);
        AddDebugButton(controls, "Empty", DebugAction.Empty);

        RefreshGUI();
    }

    private void AddDebugButton(GUILayoutGroup parent, string text, DebugAction action)
    {
        new GUIButton(new RectTransform(new Vector2(0.2f, 1.0f), parent.RectTransform), text)
        {
            OnClicked = (_, _) =>
            {
                RequestDebugAction(action, fluidDropDown?.SelectedData as FluidType);
                return true;
            }
        };
    }

    private void RequestDebugAction(DebugAction action, FluidType? type)
    {
        if (GameMain.Client != null)
        {
            item.CreateClientEvent(this, new DebugActionEventData(action, type?.Identifier ?? Identifier.Empty));
        }
        else
        {
            ApplyDebugAction(action, type);
        }
    }

    partial void RefreshGUI()
    {
        if (fillBar != null)
        {
            Color color = Contents.Color;
            fillBar.Color = new Color(color.R, color.G, color.B, (byte)255);
        }

        if (contentsList == null) { return; }
        contentsList.ClearChildren();
        int rowHeight = GUI.IntScale(24);
        foreach (var (type, moles) in Contents.Moles.OrderBy(kvp => kvp.Key.Name))
        {
            var row = new GUILayoutGroup(new RectTransform(new Point(contentsList.Content.Rect.Width, rowHeight), contentsList.Content.RectTransform), isHorizontal: true)
            {
                CanBeFocused = false
            };
            new GUITextBlock(new RectTransform(new Vector2(0.35f, 1.0f), row.RectTransform), type.Name,
                textColor: new Color(type.Color.R, type.Color.G, type.Color.B, (byte)255), font: GUIStyle.SmallFont);
            new GUITextBlock(new RectTransform(new Vector2(0.65f, 1.0f), row.RectTransform),
                $"{moles:0.#} mol   {Contents.GetMass(type) / 1000.0:0.##} kg   {Contents.GetLiquidVolume(type):0.##} L",
                textAlignment: Alignment.CenterRight, font: GUIStyle.SmallFont);
        }
    }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        RefreshGUI();
    }

    public override bool ValidateEventData(NetEntityEvent.IData data)
        => TryExtractEventData<DebugActionEventData>(data, out _);

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null)
    {
        if (!TryExtractEventData(extraData, out DebugActionEventData data))
        {
            // No-op on the server: Add without a fluid type does nothing.
            data = new DebugActionEventData(DebugAction.Add, Identifier.Empty);
        }
        msg.WriteByte((byte)data.Action);
        msg.WriteIdentifier(data.Fluid);
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime)
    {
        ReadState(msg);
        RefreshGUI();
    }
}
