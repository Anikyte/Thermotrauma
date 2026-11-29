using Barotrauma;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public partial class FluidAnalyzer
{
    private const float RefreshInterval = 0.25f;

    private GUIListBox? lines;
    private float refreshTimer;

    public override bool RecreateGUIOnResolutionChange => true;

    protected override void CreateGUI()
    {
        if (GuiFrame == null) { return; }
        var layout = new GUILayoutGroup(new RectTransform(new Vector2(0.9f, 0.85f), GuiFrame.RectTransform, Anchor.Center))
        {
            Stretch = true,
            RelativeSpacing = 0.02f
        };
        new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.12f), layout.RectTransform), item.Name, font: GUIStyle.SubHeadingFont);
        lines = new GUIListBox(new RectTransform(new Vector2(1.0f, 0.88f), layout.RectTransform), style: null)
        {
            CanBeFocused = false
        };
        refreshTimer = 0.0f;
    }

    public override void UpdateHUDComponentSpecific(Character character, float deltaTime, Camera cam)
    {
        refreshTimer -= deltaTime;
        if (refreshTimer > 0.0f || lines == null) { return; }
        refreshTimer = RefreshInterval;

        lines.ClearChildren();
        // Read whatever the user is pointing at.
        Vector2 target = character.CursorWorldPosition;
        Hull? hull = Hull.FindHull(target, item.CurrentHull);
        foreach (var (text, color) in HullFluidsReadout.Describe(hull, target.Y))
        {
            new GUITextBlock(new RectTransform(new Vector2(1.0f, 0.0f), lines.Content.RectTransform) { MinSize = new Point(0, GUI.IntScale(20)) },
                text, textColor: color, font: GUIStyle.SmallFont)
            {
                CanBeFocused = false
            };
        }
    }
}
