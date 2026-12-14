using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

public abstract partial class CylinderStation
{
    public override bool RecreateGUIOnResolutionChange => true;

    public void ClientEventRead(IReadMessage msg, float sendingTime)
    {
        ReadState(msg);
        RefreshGUI();
    }

    /// <summary>A text block describing the cylinder in the station, or that there's none.</summary>
    protected static void AddCylinderReadout(GUILayoutGroup layout, float height, Func<Cylinder?> cylinder)
    {
        new GUITextBlock(new RectTransform(new Vector2(1.0f, height), layout.RectTransform), "", font: GUIStyle.SmallFont, wrap: true)
        {
            TextGetter = () => cylinder() is Cylinder t ? t.Describe() : "No cylinder"
        };
    }
}
