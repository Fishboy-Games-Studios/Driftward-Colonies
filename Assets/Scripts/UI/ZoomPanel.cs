/*
╔═ ZoomPanel.cs ════════════════════════════════════════════════════════════════════════
║  ui · zoom
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      FullGame, MoneyLoopTest scenes  →  Look around card on the Drift tab
║      CameraZoomOut  →  pinch out to the planet view
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using System.Text;
using Driftward.Drift;
using Driftward.Economy;
using Driftward.Research;
using Driftward.Zoom;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ ZoomPanel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds the planet and galaxy overlays the player zooms out to
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy   ColonyEconomy
    ┃      canvas    RectTransform   the overlay is built on it
    ┃      Level     ZoomLevel       Colony = overlay closed
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Show(ZoomLevel)                        →  void
    ┃      FormatProjectList(ColonyEconomyModel)  →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class ZoomPanel : MonoBehaviour
    {
        private const int CircleTextureSize = 128;

        private const float AnchorMiddle = 0.5f;
        private const int PercentScale = 100;

        private const int LookAroundSectionOrder = 10;
        private const int LookAroundCardHeight = 250;
        private const float CardCornerRadius = 36f;
        private const float CardFillAlpha = 0.92f;
        private const int CardPadding = 30;
        private const int CardTitleTop = 24;
        private const int LookAroundTitleBottom = 76;

        private const int ViewIconSize = 60;
        private const int ViewIconInset = 22;
        private const int ViewLabelLeft = 94;
        private const int ViewLabelRight = 16;
        private const int ViewLabelPaddingY = 8;

        private const int PlanetCenterY = 320;
        private const int PlanetGlowSize = 700;
        private const float PlanetGlowAlpha = 0.18f;
        private const int PlanetSize = 620;

        private const int PatchSeed = 11;
        private const int PatchCount = 9;
        private const int PatchSpreadRadius = 210;
        private const float PatchMinSize = 70f;
        private const float PatchMaxSize = 150f;
        private const int WaterPatchEvery = 3;
        private const int WaterPatchSlot = 2;
        private const float WaterRed = 0.27f;
        private const float WaterGreen = 0.56f;
        private const float WaterBlue = 0.8f;
        private const float WaterAlpha = 0.85f;
        private const float LandRed = 0.3f;
        private const float LandGreen = 0.6f;
        private const float LandBlue = 0.3f;
        private const float LandAlpha = 0.8f;
        private const float CraterSizeScale = 0.45f;
        private const float CraterAlpha = 0.12f;

        private const int ColonyDotSize = 46;
        private const int ColonyOffsetX = -40;
        private const int ColonyOffsetY = 60;
        private const int ColonyLabelWidth = 300;
        private const int ColonyLabelHeight = 50;
        private const int ColonyLabelY = 115;

        private const int ProjectsCardWidth = 960;
        private const int ProjectsCardHeight = 600;
        private const int ProjectsCardY = -330;
        private const int ProjectsTitleBottom = 86;
        private const int ProjectsListBottom = 24;
        private const int ProjectsListTop = 100;

        private const int GalaxyLayoutWidth = 760;
        private const int GalaxyLayoutHeight = 1000;
        private const int GalaxyOffsetX = -60;
        private const int GalaxyOffsetY = 80;
        private const int AheadPathWidth = 4;
        private const int PathWidth = 8;

        private const int CurrentStopSize = 130;
        private const int StopSize = 96;
        private const int HereRingExtra = 34;
        private const float AheadKnownShade = 0.8f;
        private const int LabelRightThreshold = 120;
        private const int RadiusDivisor = 2;
        private const int StopLabelGap = 24;
        private const int StopLabelHalfWidth = 190;
        private const int StopLabelWidth = 380;
        private const int StopLabelHeight = 90;

        private const int EarlierWidth = 900;
        private const int EarlierHeight = 40;
        private const int EarlierY = -540;

        private const int DetailsWidth = 980;
        private const int DetailsHeight = 150;
        private const int DetailsY = -650;
        private const float DetailsCornerRadius = 32f;
        private const int DetailsPadding = 22;

        private const int TitleWidth = 860;
        private const int TitleHeight = 90;
        private const int TitleY = 820;
        private const int StageWidth = 960;
        private const int StageHeight = 56;
        private const int StageY = 750;
        private const int CloseX = 460;
        private const int CloseY = 840;
        private const int CloseIconPadding = 30;

        private const int NavButtonWidth = 470;
        private const int NavButtonExtraHeight = 8;
        private const int NavButtonX = 250;
        private const int NavButtonY = -810;

        private const int StarSeed = 3;
        private const int StarCount = 70;
        private const float StarMaxX = 530f;
        private const float StarMaxY = 950f;
        private const float StarMinSize = 3f;
        private const float StarMaxSize = 8f;
        private const float StarMinAlpha = 0.25f;
        private const float StarMaxAlpha = 0.8f;

        private const int MidpointDivisor = 2;
        private const float CircleRadiusDivisor = 2f;
        private const float PixelCenterOffset = 0.5f;
        private const int MaxChannel = 255;
        private const int CircleSpritePixelsPerUnit = 100;

        private static readonly Color Space = new Color(0.03f, 0.1f, 0.13f, 1f);
        private static readonly Color Starlight = Theme.Cream;
        private static readonly Color Faint = Theme.SoftText;
        private static readonly Color PathColor = Theme.WithAlpha(Theme.Sky, 0.45f);
        private static readonly Color Unknown = Theme.Disabled;

        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas the game's UI is built on.")]
        [SerializeField] private RectTransform canvas;

        private static Sprite circle;

        private RectTransform view;
        private TextMeshProUGUI details;
        private string shownState = "";

        public ZoomLevel Level { get; private set; } = ZoomLevel.Colony;

        private void Start()
        {
            if (canvas == null || economy == null)
            {
                enabled = false;
                return;
            }

            // A "Look around" card on the Drift tab, with a button for each view.
            UIShell shell = UIShell.GetOrCreate(canvas);
            RectTransform section = shell.AddSection(UITab.Drift, LookAroundSectionOrder, "LookAround");
            RectTransform card = UIKit.Child(section, "LookAround", LookAroundCardHeight);
            UIKit.Card(card, Theme.Card, CardCornerRadius);
            UIKit.Label(UIKit.Anchored(card, "Title", new Vector2(0, 1), new Vector2(1, 1), CardPadding, -LookAroundTitleBottom, CardPadding, CardTitleTop), "Look around", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            RectTransform buttons = UIKit.Anchored(card, "Buttons", Vector2.zero, new Vector2(1, 0), CardPadding, CardPadding, CardPadding, -(CardPadding + Theme.ButtonHeight));
            HorizontalLayoutGroup row = UIKit.Row(buttons, Theme.Gap);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            BuildViewButton(buttons, "PlanetButton", "The planet", Icon.Planet, () => Show(ZoomLevel.Planet));
            BuildViewButton(buttons, "GalaxyButton", "Galaxy map", Icon.Star, () => Show(ZoomLevel.Galaxy));
        }

        private static void BuildViewButton(RectTransform parent, string name, string label, Icon icon, System.Action onClick)
        {
            RectTransform buttonRect = UIKit.Child(parent, name);
            UIKit.Secondary(buttonRect, null, onClick);
            UIKit.IconImage(UIKit.Pinned(buttonRect, "Icon", new Vector2(0, AnchorMiddle), new Vector2(ViewIconSize, ViewIconSize), new Vector2(ViewIconInset, 0)), icon);
            UIKit.Label(UIKit.Anchored(buttonRect, "Label", Vector2.zero, Vector2.one, ViewLabelLeft, ViewLabelPaddingY, ViewLabelRight, ViewLabelPaddingY), label, Theme.Body, Theme.Cream,
                TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            buttonRect.GetComponent<ButtonLook>().Refresh();
        }

        private void Update()
        {
            if (view != null && GetState() != shownState)
            {
                Show(Level);
            }
        }

        public void ShowOuterLevel() => Show(GalaxyMap.GetOuterLevel(Level));

        public void ShowInnerLevel() => Show(GalaxyMap.GetInnerLevel(Level));

        public void Show(ZoomLevel level)
        {
            Level = level;
            if (view != null)
            {
                Destroy(view.gameObject);
                view = null;
                details = null;
            }

            if (level == ZoomLevel.Colony || economy == null || economy.Model == null)
            {
                Level = ZoomLevel.Colony;
                shownState = "";
                return;
            }

            view = UIKit.Fill(canvas, "ZoomView");
            UIKit.Panel(view, Space);
            view.gameObject.AddComponent<SafeAreaFit>();
            DrawStars(view);
            if (level == ZoomLevel.Planet)
            {
                BuildPlanet(view);
            }
            else
            {
                BuildGalaxy(view);
            }

            shownState = GetState();
        }

        // Update shows the view again when this key changes while it is open.
        private string GetState()
        {
            ColonyEconomyModel model = economy.Model;
            if (model == null)
            {
                return "";
            }

            int percent = model.IsProjectRunning ? (int)(model.ProjectFraction * PercentScale) : -1;
            int past = economy.Drift != null ? economy.Drift.PastColonies.Count : 0;
            return $"{Level}|{model.Level}|{model.ProjectsDone}|{percent}|{past}|{HasCharts()}";
        }

        private bool HasCharts() => economy.Research != null && economy.Research.HasUnlock(GalaxyMap.ChartsUnlock);

        // ─── planet ──────────────────────────────────────────────────────

        private void BuildPlanet(RectTransform root)
        {
            ColonyEconomyModel model = economy.Model;
            string planet = economy.Drift != null ? economy.Drift.PlanetName : "Your planet";
            float terraformed = model.ProjectCount <= 0 ? 0 : (float)model.ProjectsDone / model.ProjectCount;

            BuildTitle(root, planet, $"{model.LevelName}  ·  {GalaxyMap.GetStageName(model.ProjectsDone, model.ProjectCount)}");

            // The planet, with patches of green and water that grow as terraforming goes on.
            Vector2 center = new Vector2(0, PlanetCenterY);
            DrawCircle(root, "Glow", PlanetGlowSize, center, GalaxyMap.GetPlanetColor(terraformed) * new Color(1, 1, 1, PlanetGlowAlpha));
            DrawCircle(root, "Planet", PlanetSize, center, GalaxyMap.GetPlanetColor(terraformed));
            Random.State saved = Random.state;
            Random.InitState(PatchSeed);
            int patches = Mathf.RoundToInt(terraformed * PatchCount);
            for (int i = 0; i < PatchCount; i++)
            {
                Vector2 at = center + Random.insideUnitCircle * PatchSpreadRadius;
                float size = Random.Range(PatchMinSize, PatchMaxSize);
                if (i < patches)
                {
                    Color patchColor = i % WaterPatchEvery == WaterPatchSlot ? new Color(WaterRed, WaterGreen, WaterBlue, WaterAlpha) : new Color(LandRed, LandGreen, LandBlue, LandAlpha);
                    DrawCircle(root, $"Patch{i}", size, at, patchColor);
                }
                else
                {
                    DrawCircle(root, $"Crater{i}", size * CraterSizeScale, at, new Color(0f, 0f, 0f, CraterAlpha));
                }
            }

            Random.state = saved;
            DrawCircle(root, "Colony", ColonyDotSize, center + new Vector2(ColonyOffsetX, ColonyOffsetY), Theme.Sun);
            UIKit.Label(UIKit.Box(root, "ColonyLabel", new Vector2(ColonyLabelWidth, ColonyLabelHeight), center + new Vector2(ColonyOffsetX, ColonyLabelY)), "Your colony", Theme.Small, Theme.Cream,
                TextAlignmentOptions.Center, heading: true, wrap: false);

            RectTransform list = UIKit.Box(root, "ProjectsCard", new Vector2(ProjectsCardWidth, ProjectsCardHeight), new Vector2(0, ProjectsCardY));
            UIKit.Card(list, Theme.WithAlpha(Theme.Card, CardFillAlpha), CardCornerRadius);
            UIKit.Label(UIKit.Anchored(list, "ProjectsTitle", new Vector2(0, 1), new Vector2(1, 1), CardPadding, -ProjectsTitleBottom, CardPadding, CardTitleTop), "Terraforming", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            UIKit.Label(UIKit.Anchored(list, "Projects", Vector2.zero, Vector2.one, CardPadding, ProjectsListBottom, CardPadding, ProjectsListTop), FormatProjectList(model), Theme.Body, Starlight,
                TextAlignmentOptions.TopLeft);

            BuildButtons(root, "Back to colony", ShowInnerLevel, "Galaxy map", ShowOuterLevel);
        }

        /*
        ┌─ ZoomPanel ─────────────────────────────────────
        │  lists every terraform project, one line each, with its state
        ├─ example ───────────────────────────────────────
        │      Fresh Air done, none running  →  "Done: Fresh Air\nNext: First Rain\n…"
        */
        public static string FormatProjectList(ColonyEconomyModel model)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < model.ProjectCount; i++)
            {
                TerraformProjectDefinition project = model.GetProject(i);
                if (i < model.ProjectsDone)
                {
                    sb.Append($"<color=#7FDCB5>Done: {project.displayName}</color>");
                }
                else if (i == model.ProjectsDone && model.IsProjectRunning)
                {
                    sb.Append($"<color=#FFD27A>Under way: {project.displayName} {(int)(model.ProjectFraction * PercentScale)}%</color>");
                }
                else if (i == model.ProjectsDone)
                {
                    sb.Append($"Next: {project.displayName}");
                }
                else
                {
                    sb.Append($"<color=#7FA0A3>Later: {project.displayName}</color>");
                }

                sb.Append('\n');
            }

            return sb.ToString().TrimEnd();
        }

        // ─── galaxy ──────────────────────────────────────────────────────

        private void BuildGalaxy(RectTransform root)
        {
            DriftProgress drift = economy.Drift;
            ColonyEconomyModel model = economy.Model;
            int colony = drift != null ? drift.ColonyNumber : 1;
            BuildTitle(root, "The Drift", $"Colony {colony}. The path of planets goes on forever.");

            List<GalaxyStop> stops = GalaxyMap.Build(drift, model, HasCharts());
            List<Vector2> points = GalaxyMap.BuildLayout(stops.Count, new Vector2(GalaxyLayoutWidth, GalaxyLayoutHeight));
            Vector2 offset = new Vector2(GalaxyOffsetX, GalaxyOffsetY);

            DrawPaths(root, stops, points, offset);
            for (int i = 0; i < stops.Count; i++)
            {
                DrawStop(root, stops[i], i, points[i] + offset, offset);
            }

            ShowHiddenPastCount(root, drift);
            BuildDetailsCard(root);
            BuildButtons(root, "The planet", ShowInnerLevel, "Back to colony", () => Show(ZoomLevel.Colony));
        }

        private void DrawPaths(RectTransform root, List<GalaxyStop> stops, List<Vector2> points, Vector2 offset)
        {
            for (int i = 1; i < points.Count; i++)
            {
                DrawLine(root, $"Path{i}", points[i - 1] + offset, points[i] + offset, stops[i].Kind == StopKind.Ahead ? AheadPathWidth : PathWidth);
            }
        }

        /*
        ┌─ ZoomPanel ─────────────────────────────────────
        │  draws one tappable planet with its label beside it
        ├─ in ────────────────────────────────────────────
        │      root     RectTransform
        │      stop     GalaxyStop
        │      index    int             names the pieces
        │      at       Vector2         planet centre
        │      offset   Vector2         shift of the whole path
        */
        private void DrawStop(RectTransform root, GalaxyStop stop, int index, Vector2 at, Vector2 offset)
        {
            float size = stop.Kind == StopKind.Current ? CurrentStopSize : StopSize;
            if (stop.Kind == StopKind.Current)
            {
                DrawCircle(root, "Here", size + HereRingExtra, at, Theme.Sun);
            }

            Color color = stop.Kind == StopKind.Ahead ? (stop.IsKnown ? GalaxyMap.GetPlanetColor(0) * AheadKnownShade : Unknown) : GalaxyMap.GetPlanetColor(stop.Terraformed);
            color.a = 1;
            Image planet = DrawCircle(root, $"Stop{index}", size, at, color);
            planet.raycastTarget = true;
            Button tap = planet.gameObject.AddComponent<Button>();
            tap.targetGraphic = planet;
            tap.onClick.AddListener(() => ShowDetails(stop));

            bool labelRight = at.x <= offset.x + LabelRightThreshold;
            float gap = (stop.Kind == StopKind.Current ? size + HereRingExtra : size) / RadiusDivisor + StopLabelGap + StopLabelHalfWidth;
            UIKit.Label(UIKit.Box(root, $"Label{index}", new Vector2(StopLabelWidth, StopLabelHeight), at + new Vector2(labelRight ? gap : -gap, 0)),
                GalaxyMap.StopLabel(stop), Theme.Small, stop.Kind == StopKind.Ahead && !stop.IsKnown ? Faint : Starlight,
                labelRight ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);
        }

        private static void ShowHiddenPastCount(RectTransform root, DriftProgress drift)
        {
            int hidden = GalaxyMap.GetHiddenPastCount(drift);
            if (hidden > 0)
            {
                UIKit.Label(UIKit.Box(root, "Earlier", new Vector2(EarlierWidth, EarlierHeight), new Vector2(0, EarlierY)), $"+{hidden} earlier colonies further back", Theme.Small,
                    Faint, TextAlignmentOptions.Center, wrap: false);
            }
        }

        private void BuildDetailsCard(RectTransform root)
        {
            RectTransform card = UIKit.Box(root, "Details", new Vector2(DetailsWidth, DetailsHeight), new Vector2(0, DetailsY));
            UIKit.Card(card, Theme.WithAlpha(Theme.Card, CardFillAlpha), DetailsCornerRadius);
            details = UIKit.Label(UIKit.Fill(card, "Text", DetailsPadding), "Tap a planet to see its story.", Theme.Body, Starlight, TextAlignmentOptions.Center);
        }

        private void ShowDetails(GalaxyStop stop)
        {
            if (details == null)
            {
                return;
            }

            PastColony past = null;
            if (stop.Kind == StopKind.Past && economy.Drift != null)
            {
                foreach (PastColony pastColony in economy.Drift.PastColonies)
                {
                    if (pastColony.PlanetIndex == stop.PlanetIndex)
                    {
                        past = pastColony;
                    }
                }
            }

            details.text = GalaxyMap.StopDetails(stop, past);
        }

        // ─── pieces ──────────────────────────────────────────────────────

        private void BuildTitle(RectTransform root, string title, string subtitle)
        {
            UIKit.Label(UIKit.Box(root, "Title", new Vector2(TitleWidth, TitleHeight), new Vector2(0, TitleY)), title, Theme.Display, Theme.Cream,
                TextAlignmentOptions.Center, heading: true, wrap: false);
            UIKit.Label(UIKit.Box(root, "Stage", new Vector2(StageWidth, StageHeight), new Vector2(0, StageY)), subtitle, Theme.Body, Faint,
                TextAlignmentOptions.Center, wrap: false);
            RectTransform close = UIKit.Box(root, "Close", new Vector2(Theme.ButtonHeight, Theme.ButtonHeight), new Vector2(CloseX, CloseY));
            UIKit.Secondary(close, null, () => Show(ZoomLevel.Colony));
            UIKit.IconImage(UIKit.Fill(close, "Icon", CloseIconPadding), Icon.Close, true, Theme.Cream);
        }

        private static void BuildButtons(RectTransform root, string left, System.Action onLeft, string right, System.Action onRight)
        {
            UIKit.Secondary(UIKit.Box(root, "Left", new Vector2(NavButtonWidth, Theme.ButtonHeight + NavButtonExtraHeight), new Vector2(-NavButtonX, NavButtonY)), left, onLeft, Theme.Heading);
            UIKit.Primary(UIKit.Box(root, "Right", new Vector2(NavButtonWidth, Theme.ButtonHeight + NavButtonExtraHeight), new Vector2(NavButtonX, NavButtonY)), right, onRight);
        }

        // ─── shapes ──────────────────────────────────────────────────────

        private static void DrawStars(RectTransform root)
        {
            Random.State saved = Random.state;
            Random.InitState(StarSeed);
            for (int i = 0; i < StarCount; i++)
            {
                Vector2 at = new Vector2(Random.Range(-StarMaxX, StarMaxX), Random.Range(-StarMaxY, StarMaxY));
                DrawCircle(root, $"Star{i}", Random.Range(StarMinSize, StarMaxSize), at, new Color(1, 1, 1, Random.Range(StarMinAlpha, StarMaxAlpha)));
            }

            Random.state = saved;
        }

        private static Image DrawCircle(RectTransform parent, string name, float size, Vector2 at, Color color)
        {
            Image image = UIKit.Panel(UIKit.Box(parent, name, new Vector2(size, size), at), color, false);
            image.sprite = GetCircleSprite();
            return image;
        }

        private static void DrawLine(RectTransform parent, string name, Vector2 from, Vector2 to, float width)
        {
            Vector2 delta = to - from;
            RectTransform lineRect = UIKit.Box(parent, name, new Vector2(delta.magnitude, width), (from + to) / MidpointDivisor);
            lineRect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            UIKit.Panel(lineRect, PathColor, false);
        }

        // A soft-edged white disc, made once in code so no art asset is needed.
        private static Sprite GetCircleSprite()
        {
            if (circle != null)
            {
                return circle;
            }

            Texture2D tex = new Texture2D(CircleTextureSize, CircleTextureSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ZoomCircle" };
            Color32[] pixels = new Color32[CircleTextureSize * CircleTextureSize];
            float radius = CircleTextureSize / CircleRadiusDivisor;
            for (int y = 0; y < CircleTextureSize; y++)
            {
                for (int x = 0; x < CircleTextureSize; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + PixelCenterOffset, y + PixelCenterOffset), new Vector2(radius, radius));
                    byte alpha = (byte)(Mathf.Clamp01(radius - distance) * MaxChannel);
                    pixels[y * CircleTextureSize + x] = new Color32(MaxChannel, MaxChannel, MaxChannel, alpha);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, CircleTextureSize, CircleTextureSize), new Vector2(AnchorMiddle, AnchorMiddle), CircleSpritePixelsPerUnit);
            return circle;
        }
    }
}
