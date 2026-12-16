using UnityEngine;

namespace Driftward.UI
{
    /// <summary>
    /// The few shapes the UI is made of, drawn once in code so the game needs
    /// no art files for them: a rounded rectangle (sliced, so one sprite fits
    /// every size and corner radius), its outline, a soft shadow and a circle.
    /// </summary>
    public static class UiSprites
    {
        /// <summary>Corner radius of the rounded sprites, in texture pixels.</summary>
        public const float SpriteRadius = 64f;

        private static Sprite rounded;
        private static Sprite outline;
        private static Sprite shadow;
        private static Sprite circle;
        private static Sprite ring;

        /// <summary>A white rounded rectangle; set Image.type to Sliced.</summary>
        public static Sprite Rounded => rounded != null ? rounded : rounded = MakeRounded(0f, 0f, "UiRounded");

        /// <summary>Just the border of the rounded rectangle.</summary>
        public static Sprite Outline => outline != null ? outline : outline = MakeRounded(7f, 0f, "UiOutline");

        /// <summary>A soft, blurred rounded rectangle for drop shadows.</summary>
        public static Sprite Shadow => shadow != null ? shadow : shadow = MakeRounded(0f, 40f, "UiShadow");

        /// <summary>A white disc.</summary>
        public static Sprite Circle => circle != null ? circle : circle = MakeCircle(0f, "UiCircle");

        /// <summary>A white ring.</summary>
        public static Sprite Ring => ring != null ? ring : ring = MakeCircle(14f, "UiRing");

        /// <summary>The Image.pixelsPerUnitMultiplier that gives the rounded sprites this corner radius.</summary>
        public static float RadiusMultiplier(float radius) => SpriteRadius / Mathf.Max(1f, radius);

        // thickness > 0 draws only a border that wide; blur > 0 softens the edge for shadows.
        private static Sprite MakeRounded(float thickness, float blur, string name)
        {
            int pad = Mathf.CeilToInt(blur) + 2;
            int size = (int)(SpriteRadius * 2) + 4 + pad * 2;
            var tex = NewTexture(size, name);
            var px = new Color32[size * size];
            float half = size / 2f;
            float inner = half - pad; // half-size of the rectangle itself
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedBoxDistance(x + 0.5f - half, y + 0.5f - half, inner, inner, SpriteRadius);
                    float a;
                    if (blur > 0)
                    {
                        a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d + blur * 0.25f) / blur));
                        a *= a;
                    }
                    else if (thickness > 0)
                    {
                        a = Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(0.5f + d + thickness);
                    }
                    else
                    {
                        a = Mathf.Clamp01(0.5f - d);
                    }

                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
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
            var tex = NewTexture(size, name);
            var px = new Color32[size * size];
            float r = size / 2f - 1;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - size / 2f) * (x + 0.5f - size / 2f) + (y + 0.5f - size / 2f) * (y + 0.5f - size / 2f)) - r;
                    float a = thickness > 0 ? Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(0.5f + d + thickness) : Mathf.Clamp01(0.5f - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Texture2D NewTexture(int size, string name) =>
            new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };

        /// <summary>Signed distance from a point to a rounded box centred on the origin.</summary>
        public static float RoundedBoxDistance(float x, float y, float halfW, float halfH, float r)
        {
            float qx = Mathf.Abs(x) - halfW + r;
            float qy = Mathf.Abs(y) - halfH + r;
            float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }
    }
}
