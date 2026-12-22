/*
╔═ Theme.cs ════════════════════════════════════════════════════════════════════════════
║  ui · theme
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UIKit, Icons, every panel and minigame  →  colors, fonts, sizes
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using TMPro;
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ Theme ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds the game's palette, fonts, type scale and spacing
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Night, NightDeep                Color          #0f2f38, #0b252d, background and bars
    ┃      Card, CardRaised, Line          Color          #163f4a, #1d4d59, #2a5a66
    ┃      Cream, SoftText, FaintText      Color          #f6f1e7, #bcd3d3, #7fa0a3
    ┃      Coral, CoralDark                Color          #ff8d6e, #d9694d, main actions only
    ┃      Mint, Sun, Sky, Violet, Clay    Color          #7fdcb5, #ffd27a, #8fd0ee, #c3b5ff, #d6b597
    ┃      Rose                            Color          #ff7a8a, never alone
    ┃      Scrim, Disabled                 Color          72% dark teal, #2f5761
    ┃      Display … Small                 const float    64, 46, 36, 29, 23, no other sizes
    ┃      MinSize                         const float    18, smallest a label shrinks to
    ┃      Gap, Margin, Pad, Radius        const float    16, 24, 24, 28
    ┃      ButtonHeight                    const float    104
    ┃      HeadingFontPath, BodyFontPath   const string   Fonts/Fredoka SDF, Fonts/Nunito SDF
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Hex(string)                   →  Color
    ┃      Tag(Color)                    →  string, #rrggbb for rich text
    ┃      ResourceColor(ResourceType)   →  Color
    ┃      WithAlpha(Color, float)       →  Color
    ┃      IsThemeFont(TMP_FontAsset)    →  bool
    */
    public static class Theme
    {
        // ─── palette ─────────────────────────────────────────────────────

        public static readonly Color Night = Hex("#0f2f38");
        public static readonly Color NightDeep = Hex("#0b252d");
        public static readonly Color Card = Hex("#163f4a");
        public static readonly Color CardRaised = Hex("#1d4d59");
        public static readonly Color Line = Hex("#2a5a66");
        public static readonly Color Cream = Hex("#f6f1e7");
        public static readonly Color SoftText = Hex("#bcd3d3");
        public static readonly Color FaintText = Hex("#7fa0a3");

        public static readonly Color Coral = Hex("#ff8d6e");
        public static readonly Color CoralDark = Hex("#d9694d");
        public static readonly Color Mint = Hex("#7fdcb5");
        public static readonly Color Sun = Hex("#ffd27a");
        public static readonly Color Sky = Hex("#8fd0ee");
        public static readonly Color Violet = Hex("#c3b5ff");
        public static readonly Color Rose = Hex("#ff7a8a");
        public static readonly Color Clay = Hex("#d6b597");

        public static readonly Color Scrim = new Color(0.02f, 0.08f, 0.1f, 0.72f);
        public static readonly Color Disabled = Hex("#2f5761");

        // ─── type ────────────────────────────────────────────────────────

        public const float Display = 64f;
        public const float Title = 46f;
        public const float Heading = 36f;
        public const float Body = 29f;
        public const float Small = 23f;

        public const float MinSize = 18f;

        // ─── spacing, 8-point grid ───────────────────────────────────────

        public const float Gap = 16f;
        public const float Margin = 24f;
        public const float Pad = 24f;
        public const float Radius = 28f;
        public const float ButtonHeight = 104f;

        public const string HeadingFontPath = "Fonts/Fredoka SDF";
        public const string BodyFontPath = "Fonts/Nunito SDF";

        private static TMP_FontAsset headingFont;
        private static TMP_FontAsset bodyFont;

        public static TMP_FontAsset HeadingFont
        {
            get
            {
                if (headingFont == null)
                {
                    headingFont = Resources.Load<TMP_FontAsset>(HeadingFontPath);
                    if (headingFont == null)
                    {
                        headingFont = BodyFont;
                    }
                }

                return headingFont;
            }
        }

        public static TMP_FontAsset BodyFont
        {
            get
            {
                if (bodyFont == null)
                {
                    bodyFont = Resources.Load<TMP_FontAsset>(BodyFontPath);
                    if (bodyFont == null)
                    {
                        bodyFont = TMP_Settings.defaultFontAsset;
                    }
                }

                return bodyFont;
            }
        }

        public static bool IsThemeFont(TMP_FontAsset font) => font != null && (font == HeadingFont || font == BodyFont);

        public static string Tag(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }

        public static Color ResourceColor(Economy.ResourceType resource)
        {
            switch (resource)
            {
                case Economy.ResourceType.Sunlight: return Sun;
                case Economy.ResourceType.Water: return Sky;
                case Economy.ResourceType.Harvest: return Mint;
                case Economy.ResourceType.Ore: return Clay;
                default: return Hex("#ffb89e");
            }
        }

        public static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
