using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class FluidContainer
{
    private GUIProgressBar? fillBar;
    private GUIListBox? contentsList;
    private GUIDropDown? fluidDropDown;
    private GUINumberInput? amountInput, temperatureInput;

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
            TextGetter = () => $"Liquid: {Contents.LiquidVolume:0.#} / {Capacity:0.#} L"
        };

        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.08f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Liquid: {PoolTemperature(Contents.Liquids)}    Gas: {PoolTemperature(Contents.Gases)}    Mass: {(Contents.Liquids.TotalMass + Contents.Gases.TotalMass) / 1000.0:0.##} kg"
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.08f), layout.RectTransform), "", font: GUIStyle.SmallFont)
        {
            TextGetter = () => $"Gas: {HeadspacePressure / 1000.0:0.#} kPa    Bottom: {Pressure / 1000.0:0.#} kPa"
        };

        if (CanToggleOpen)
        {
            var modeRow = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.1f), layout.RectTransform), isHorizontal: true)
            {
                Stretch = true,
                RelativeSpacing = 0.02f
            };
            new GUITextBlock(new RectTransform(new Vector2(0.6f, 1.0f), modeRow.RectTransform), "", font: GUIStyle.SubHeadingFont)
            {
                TextGetter = () => Open ? "Mode: Open" : "Mode: Closed"
            };
            new GUIButton(new RectTransform(new Vector2(0.4f, 1.0f), modeRow.RectTransform), "Open / Close")
            {
                OnClicked = (_, _) =>
                {
                    RequestAction(Open ? ContainerAction.Close : ContainerAction.Open, null);
                    return true;
                }
            };
        }

        contentsList = new GUIListBox(new RectTransform(new Vector2(1.0f, 0.5f), layout.RectTransform));

        if (DebugControls)
        {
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

            AddDebugButton(controls, "Add", ContainerAction.Add);
            AddDebugButton(controls, "Drain", ContainerAction.Drain);
            AddDebugButton(controls, "Empty", ContainerAction.Empty);

            var settings = new GUILayoutGroup(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), isHorizontal: true)
            {
                Stretch = true,
                RelativeSpacing = 0.02f
            };
            new GUITextBlock(new RectTransform(new Vector2(0.2f, 1.0f), settings.RectTransform), "Amount (L)", font: GUIStyle.SmallFont);
            amountInput = new GUINumberInput(new RectTransform(new Vector2(0.3f, 1.0f), settings.RectTransform), NumberType.Float)
            {
                MinValueFloat = 0.0f,
                MaxValueFloat = Capacity,
                ValueStep = Math.Max(1.0f, Capacity * 0.01f),
                DecimalsToDisplay = 1,
                FloatValue = Capacity * 0.1f
            };
            new GUITextBlock(new RectTransform(new Vector2(0.2f, 1.0f), settings.RectTransform), "Temp (K)", font: GUIStyle.SmallFont);
            temperatureInput = new GUINumberInput(new RectTransform(new Vector2(0.3f, 1.0f), settings.RectTransform), NumberType.Float)
            {
                MinValueFloat = 1.0f,
                MaxValueFloat = MaxDebugTemperature,
                ValueStep = 10.0f,
                DecimalsToDisplay = 1,
                FloatValue = FluidNetwork.AmbientTemperature
            };
        }

        RefreshGUI();
    }

    private void AddDebugButton(GUILayoutGroup parent, string text, ContainerAction action)
    {
        new GUIButton(new RectTransform(new Vector2(0.2f, 1.0f), parent.RectTransform), text)
        {
            OnClicked = (_, _) =>
            {
                RequestAction(action, fluidDropDown?.SelectedData as FluidType);
                return true;
            }
        };
    }

    private void RequestAction(ContainerAction action, FluidType? type)
    {
        float liters = amountInput?.FloatValue ?? 0.0f;
        float temperature = temperatureInput?.FloatValue ?? FluidNetwork.AmbientTemperature;
        if (GameMain.Client != null)
        {
            item.CreateClientEvent(this, new ContainerActionEventData(action, type?.Identifier ?? Identifier.Empty, liters, temperature));
        }
        else
        {
            ApplyAction(action, type, liters, temperature);
        }
    }

    partial void RefreshGUI()
    {
        if (fillBar != null)
        {
            Color color = Contents.Liquids.Color;
            fillBar.Color = new Color(color.R, color.G, color.B, (byte)255);
        }

        if (contentsList == null) { return; }
        contentsList.ClearChildren();
        int rowHeight = GUI.IntScale(24);
        AddRows(contentsList, Contents.Liquids, "liquid", rowHeight);
        AddRows(contentsList, Contents.Gases, "gas", rowHeight);
    }

    private void AddRows(GUIListBox list, FluidMixture pool, string phase, int rowHeight)
    {
        bool gas = pool == Contents.Gases;
        foreach (var (type, moles) in pool.Moles.OrderBy(kvp => kvp.Key.Name))
        {
            var row = new GUILayoutGroup(new RectTransform(new Point(list.Content.Rect.Width, rowHeight), list.Content.RectTransform), isHorizontal: true)
            {
                CanBeFocused = false
            };
            new GUITextBlock(new RectTransform(new Vector2(0.4f, 1.0f), row.RectTransform), $"{type.Name} ({phase})",
                textColor: new Color(type.Color.R, type.Color.G, type.Color.B, (byte)255), font: GUIStyle.SmallFont);
            string amount = gas
                ? $"{moles:0.#} mol   {pool.GetMass(type) / 1000.0:0.##} kg   {Contents.PartialPressure(moles) / 1000.0:0.#} kPa"
                : $"{moles:0.#} mol   {pool.GetMass(type) / 1000.0:0.##} kg   {pool.GetLiquidVolume(type):0.##} L";
            new GUITextBlock(new RectTransform(new Vector2(0.6f, 1.0f), row.RectTransform), amount,
                textAlignment: Alignment.CenterRight, font: GUIStyle.SmallFont);
        }
    }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        RefreshGUI();
    }

    public override bool ValidateEventData(NetEntityEvent.IData data)
        => TryExtractEventData<ContainerActionEventData>(data, out _);

    public void ClientEventWrite(IWriteMessage msg, NetEntityEvent.IData? extraData = null)
    {
        if (!TryExtractEventData(extraData, out ContainerActionEventData data))
        {
            // No-op on the server: Add without a fluid type does nothing.
            data = new ContainerActionEventData(ContainerAction.Add, Identifier.Empty, 0.0f, FluidNetwork.AmbientTemperature);
        }
        msg.WriteByte((byte)data.Action);
        msg.WriteIdentifier(data.Fluid);
        msg.WriteSingle(data.Liters);
        msg.WriteSingle(data.Temperature);
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime)
    {
        ReadState(msg);
        RefreshGUI();
    }

    private static string PoolTemperature(FluidMixture pool) => pool.IsEmpty ? "-" : $"{pool.Temperature:0.#} K";
}
