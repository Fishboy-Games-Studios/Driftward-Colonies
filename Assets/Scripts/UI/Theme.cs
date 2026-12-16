using TMPro;
using UnityEngine;

namespace Driftward.UI
{
    /// <summary>
    /// The one place for the game's look: the cozy night-sky palette, the
    /// two fonts, the type scale and the spacing grid. Every panel takes its
    /// colors, fonts and sizes from here, so the whole game matches.
    /// </summary>
    public static class Theme
    {
        // ---------- Palette ----------

        /// <summary>Deep teal night sky behind everything.</summary>
        public static readonly Color Night = Hex("#0f2f38");
        /// <summary>A step darker, for the top bar and tab bar.</summary>
        public static readonly Color NightDeep = Hex("#0b252d");
        /// <summary>Cards.</summary>
        public static readonly Color Card = Hex("#163f4a");
        /// <summary>Cards that sit on cards, such as a building's stat strip.</summary>
        public static readonly Color CardRaised = Hex("#1d4d59");
        /// <summary>Card borders and dividers.</summary>
        public static readonly Color Line = Hex("#2a5a66");
        /// <summary>Main text.</summary>
        public static readonly Color Cream = Hex("#f6f1e7");
        /// <summary>Secondary text.</summary>
        public static readonly Color SoftText = Hex("#bcd3d3");
        /// <summary>Hints and switched-off text.</summary>
        public static readonly Color FaintText = Hex("#7fa0a3");

        /// <summary>The one accent for main actions: Buy, Study, Claim, Drift.</summary>
        public static readonly Color Coral = Hex("#ff8d6e");
        public static readonly Color CoralDark = Hex("#d9694d");
        /// <summary>Good: enough, surplus, done.</summary>
        public static readonly Color Mint = Hex("#7fdcb5");
        /// <summary>Sunlight and Credits.</summary>
        public static readonly Color Sun = Hex("#ffd27a");
        /// <summary>Water and Crystals.</summary>
        public static readonly Color Sky = Hex("#8fd0ee");
        /// <summary>Special: legendary leaders, research.</summary>
        public static readonly Color Violet = Hex("#c3b5ff");
        /// <summary>Short of something; never the only signal.</summary>
        public static readonly Color Rose = Hex("#ff7a8a");
        /// <summary>Ore, rocks.</summary>
        public static readonly Color Clay = Hex("#d6b597");

        /// <summary>Behind popups.</summary>
        public static readonly Color Scrim = new Color(0.02f, 0.08f, 0.1f, 0.72f);
        /// <summary>A switched-off button.</summary>
        public static readonly Color Disabled = Hex("#2f5761");

        // ---------- Type ----------

        /// <summary>The five text sizes. Nothing uses any other size.</summary>
        public const float Display = 64f;
        public const float Title = 46f;
        public const float Heading = 36f;
        public const float Body = 29f;
        public const float Small = 23f;

        /// <summary>The smallest a label may shrink to when it has to fit.</summary>
        public const float MinSize = 18f;

        // ---------- Spacing (8-point grid) ----------

        public const float Gap = 16f;
        public const float Margin = 24f;
        public const float Pad = 24f;
        public const float Radius = 28f;
        public const float ButtonHeight = 104f;

        /// <summary>Resources path of the heading font asset, used if it exists.</summary>
        public const string HeadingFontPath = "Fonts/Fredoka SDF";
        /// <summary>Resources path of the body font asset, used if it exists.</summary>
        public const string BodyFontPath = "Fonts/Nunito SDF";

        private static TMP_FontAsset headingFont;
        private static TMP_FontAsset bodyFont;

        /// <summary>Rounded font for headings, numbers and buttons.</summary>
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

        /// <summary>Friendly font for body text.</summary>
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

        /// <summary>The fonts the game is allowed to use.</summary>
        public static bool IsThemeFont(TMP_FontAsset font) => font != null && (font == HeadingFont || font == BodyFont);

        /// <summary>A color as #rrggbb for TMP rich text.</summary>
        public static string Tag(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        /// <summary>The color a resource is drawn in.</summary>
        public static Color ResourceColor(Economy.ResourceType r)
        {
            switch (r)
            {
                case Economy.ResourceType.Sunlight: return Sun;
                case Economy.ResourceType.Water: return Sky;
                case Economy.ResourceType.Harvest: return Mint;
                case Economy.ResourceType.Ore: return Clay;
                default: return Hex("#ffb89e");
            }
        }

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
