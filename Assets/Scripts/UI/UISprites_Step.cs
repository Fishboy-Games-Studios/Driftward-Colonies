/*
╔═ UISprites.cs ════════════════════════════════════════════════════════════════════════
║  ui · sprites
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UIKit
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
    ┃      Rounded, Outline, Shadow    →  Sprite, sliced
    ┃      Circle, Ring                →  Sprite
    ┃      GetRadiusMultiplier(float)  →  float
    ┃      GetRoundedBoxDistance(…)    →  float
    */
    public static class UISprites
    {
        public const float SpriteRadius = 64f;

        private static Sprite rounded;
        private static Sprite outline;
        private static Sprite shadow;
        private static Sprite circle;
        private static Sprite ring;

        public static Sprite Rounded => rounded != null ? rounded : rounded = MakeRounded(0f, 0f, "UiRounded");

        public static Sprite Outline => outline != null ? outline : outline = MakeRounded(7f, 0f, "UiOutline");

        public static Sprite Shadow => shadow != null ? shadow : shadow = MakeRounded(0f, 40f, "UiShadow");

        public static Sprite Circle => circle != null ? circle : circle = MakeCircle(0f, "UiCircle");

        public static Sprite Ring => ring != null ? ring : ring = MakeCircle(14f, "UiRing");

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
            int pad = Mathf.CeilToInt(blur) + 2;
            int size = (int)(SpriteRadius * 2) + 4 + pad * 2;
            Texture2D tex = CreateTexture(size, name);
            Color32[] px = new Color32[size * size];
            float half = size / 2f;
            float inner = half - pad; // half-size of the rectangle itself
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = GetRoundedBoxDistance(x + 0.5f - half, y + 0.5f - half, inner, inner, SpriteRadius);
                    float alpha;
                    if (blur > 0)
                    {
                        alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distance + blur * 0.25f) / blur));
                        alpha *= alpha;
                    }
                    else if (thickness > 0)
                    {
                        alpha = Mathf.Clamp01(0.5f - distance) * Mathf.Clamp01(0.5f + distance + thickness);
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(0.5f - distance);
                    }

                    px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            float border = SpriteRadius + pad + 2;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        private static Sprite MakeCircle(float thickness, string name)
        {
            const int size = 256;
            Texture2D tex = CreateTexture(size, name);
            Color32[] px = new Color32[size * size];
            float radius = size / 2f - 1;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt((x + 0.5f - size / 2f) * (x + 0.5f - size / 2f) + (y + 0.5f - size / 2f) * (y + 0.5f - size / 2f)) - radius;
                    float alpha = thickness > 0 ? Mathf.Clamp01(0.5f - distance) * Mathf.Clamp01(0.5f + distance + thickness) : Mathf.Clamp01(0.5f - distance);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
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
