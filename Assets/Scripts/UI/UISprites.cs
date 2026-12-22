/*
╔═ UISprites.cs ════════════════════════════════════════════════════════════════════════
║  ui · sprites
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UIKit, UIShell, ColonyHUD, DriftPanel, MinigameLook, Shape
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ UISprites ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  draws the UI's base shapes once in code, no art files
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SpriteRadius   const float   64 px
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Rounded, Outline, Shadow                                  →  Sprite, sliced
    ┃      Circle, Ring                                              →  Sprite
    ┃      GetRadiusMultiplier(float)                                →  float
    ┃      GetRoundedBoxDistance(float, float, float, float, float)  →  float
    */
    public static class UISprites
    {
        public const float SpriteRadius = 64f;
        private const int CircleTextureSize = 256;

        private const float OutlineThickness = 7f;
        private const float ShadowBlur = 40f;
        private const float RingThickness = 14f;

        private const int EdgePadding = 2;
        private const int SidesPerAxis = 2;
        private const int SizeMargin = 4;
        private const int SliceBorderMargin = 2;
        private const float CenterDivisor = 2f;
        private const float PixelCenterOffset = 0.5f;
        private const float EdgeSoftness = 0.5f;
        private const float BlurInset = 0.25f;
        private const int ChannelMax = 255;
        private const float PivotCenter = 0.5f;
        private const float PixelsPerUnit = 100f;

        private static Sprite rounded;
        private static Sprite outline;
        private static Sprite shadow;
        private static Sprite circle;
        private static Sprite ring;

        public static Sprite Rounded => rounded != null ? rounded : rounded = MakeRounded(0f, 0f, "UiRounded");

        public static Sprite Outline => outline != null ? outline : outline = MakeRounded(OutlineThickness, 0f, "UiOutline");

        public static Sprite Shadow => shadow != null ? shadow : shadow = MakeRounded(0f, ShadowBlur, "UiShadow");

        public static Sprite Circle => circle != null ? circle : circle = MakeCircle(0f, "UiCircle");

        public static Sprite Ring => ring != null ? ring : ring = MakeCircle(RingThickness, "UiRing");

        /*
        ┌─ UISprites ─────────────────────────────────────
        │  gives the pixelsPerUnitMultiplier for a corner radius
        ├─ example ───────────────────────────────────────
        │      32  →  2
        */
        public static float GetRadiusMultiplier(float radius) => SpriteRadius / Mathf.Max(1f, radius);

        // thickness > 0 draws only a border that wide; blur > 0 softens the edge for shadows.
        private static Sprite MakeRounded(float thickness, float blur, string name)
        {
            int pad = Mathf.CeilToInt(blur) + EdgePadding;
            int size = (int)(SpriteRadius * SidesPerAxis) + SizeMargin + pad * SidesPerAxis;
            Texture2D tex = CreateTexture(size, name);
            Color32[] px = new Color32[size * size];
            float half = size / CenterDivisor;
            float inner = half - pad; // half-size of the rectangle itself
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = GetRoundedBoxDistance(x + PixelCenterOffset - half, y + PixelCenterOffset - half, inner, inner, SpriteRadius);
                    float alpha;
                    if (blur > 0)
                    {
                        alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distance + blur * BlurInset) / blur));
                        alpha *= alpha;
                    }
                    else if (thickness > 0)
                    {
                        alpha = Mathf.Clamp01(EdgeSoftness - distance) * Mathf.Clamp01(EdgeSoftness + distance + thickness);
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(EdgeSoftness - distance);
                    }

                    px[y * size + x] = new Color32(ChannelMax, ChannelMax, ChannelMax, (byte)(alpha * ChannelMax));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            float border = SpriteRadius + pad + SliceBorderMargin;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(PivotCenter, PivotCenter), PixelsPerUnit, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        private static Sprite MakeCircle(float thickness, string name)
        {
            Texture2D tex = CreateTexture(CircleTextureSize, name);
            Color32[] px = new Color32[CircleTextureSize * CircleTextureSize];
            float radius = CircleTextureSize / CenterDivisor - 1;
            for (int y = 0; y < CircleTextureSize; y++)
            {
                for (int x = 0; x < CircleTextureSize; x++)
                {
                    float distance = Mathf.Sqrt((x + PixelCenterOffset - CircleTextureSize / CenterDivisor) * (x + PixelCenterOffset - CircleTextureSize / CenterDivisor) + (y + PixelCenterOffset - CircleTextureSize / CenterDivisor) * (y + PixelCenterOffset - CircleTextureSize / CenterDivisor)) - radius;
                    float alpha = thickness > 0 ? Mathf.Clamp01(EdgeSoftness - distance) * Mathf.Clamp01(EdgeSoftness + distance + thickness) : Mathf.Clamp01(EdgeSoftness - distance);
                    px[y * CircleTextureSize + x] = new Color32(ChannelMax, ChannelMax, ChannelMax, (byte)(alpha * ChannelMax));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, CircleTextureSize, CircleTextureSize), new Vector2(PivotCenter, PivotCenter), PixelsPerUnit);
        }

        private static Texture2D CreateTexture(int size, string name) =>
            new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };

        public static float GetRoundedBoxDistance(float x, float y, float halfW, float halfH, float cornerRadius)
        {
            float qx = Mathf.Abs(x) - halfW + cornerRadius;
            float qy = Mathf.Abs(y) - halfH + cornerRadius;
            float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0) - cornerRadius;
        }
    }
}
