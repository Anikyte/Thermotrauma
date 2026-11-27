using Barotrauma;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Thermotrauma.Fluids;

/// <summary>
/// Draws each liquid in a hull as a translucent colored layer over vanilla's water, densest at the bottom.
/// Layers are drawn in columns that follow vanilla's waves.
/// </summary>
[HarmonyPatch(typeof(WaterRenderer), nameof(WaterRenderer.RenderWater))]
public static class HullFluidRenderer
{
    /// <summary>Opacity of a layer whose fluid color is fully opaque.</summary>
    public const float LayerOpacity = 0.35f;

    private static readonly List<(float Fraction, Color Color)> layers = new();

    public static void Postfix(SpriteBatch spriteBatch, Camera cam)
    {
        if (cam == null) { return; }

        Rectangle view = cam.WorldView;
        bool begun = false;
        foreach (Hull hull in Hull.HullList)
        {
            if (hull.WaterVolume < 1.0f || !HullFluids.TryGet(hull, out HullFluids fluids)) { continue; }

            Rectangle rect = hull.WorldRect;
            if (rect.Right < view.X || rect.X > view.Right || rect.Y < view.Y - view.Height || rect.Y - rect.Height > view.Y) { continue; }
            if (!BuildLayers(fluids.Liquids)) { continue; }

            if (!begun)
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, depthStencilState: DepthStencilState.None, transformMatrix: cam.Transform);
                begun = true;
            }
            DrawHull(spriteBatch, hull, rect);
        }
        if (begun) { spriteBatch.End(); }
    }

    private static bool BuildLayers(FluidMixture liquids)
    {
        layers.Clear();
        double total = liquids.TotalLiquidVolume;
        if (total <= 0.0) { return false; }
        foreach (FluidType type in liquids.Moles.Keys.OrderByDescending(t => t.Density))
        {
            float alpha = type.Color.A / 255.0f * LayerOpacity;
            layers.Add(((float)(liquids.GetLiquidVolume(type) / total), new Color(type.Color.R, type.Color.G, type.Color.B, (byte)(alpha * 255))));
        }
        return true;
    }

    private static void DrawHull(SpriteBatch spriteBatch, Hull hull, Rectangle rect)
    {
        float bottom = rect.Y - rect.Height;
        float surface = hull.WorldSurface;
        float[] waveY = hull.WaveY;

        for (int i = 0; i < waveY.Length; i++)
        {
            float x = rect.X + i * Hull.WaveWidth;
            float width = Math.Min(Hull.WaveWidth, rect.Right - x);
            if (width <= 0.0f) { break; }

            float top = Math.Clamp(surface + waveY[i], bottom, rect.Y);
            float height = top - bottom;
            if (height < 1.0f) { continue; }

            float layerBottom = bottom;
            foreach (var (fraction, color) in layers)
            {
                float layerHeight = height * fraction;
                if (layerHeight >= 0.5f)
                {
                    // World Y points up; draw coordinates point down.
                    GUI.DrawRectangle(spriteBatch, new Vector2(x, -(layerBottom + layerHeight)), new Vector2(width, layerHeight), color, isFilled: true);
                }
                layerBottom += layerHeight;
            }
        }
    }
}
