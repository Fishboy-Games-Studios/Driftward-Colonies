/*
╔═ ZoomPanel.cs ════════════════════════════════════════════════════════════════════════
║  ui · zoom
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MoneyLoopTest scene  →  zoom button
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
    ┃      ShowOuterLevel()                       →  void
    ┃      ShowInnerLevel()                       →  void
    ┃      Show(ZoomLevel)                        →  void
    ┃      FormatProjectList(ColonyEconomyModel)  →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class ZoomPanel : MonoBehaviour
    {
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
            RectTransform section = shell.AddSection(UITab.Drift, 10, "LookAround");
            RectTransform card = UIKit.Child(section, "LookAround", 250);
            UIKit.Card(card, Theme.Card, 36f);
            UIKit.Label(UIKit.Anchored(card, "Title", new Vector2(0, 1), new Vector2(1, 1), 30, -76, 30, 24), "Look around", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            RectTransform buttons = UIKit.Anchored(card, "Buttons", Vector2.zero, new Vector2(1, 0), 30, 30, 30, -(30 + Theme.ButtonHeight));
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
            UIKit.IconImage(UIKit.Pinned(buttonRect, "Icon", new Vector2(0, 0.5f), new Vector2(60, 60), new Vector2(22, 0)), icon);
            UIKit.Label(UIKit.Anchored(buttonRect, "Label", Vector2.zero, Vector2.one, 94, 8, 16, 8), label, Theme.Body, Theme.Cream,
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

        // Rebuild when the colony moves on while the view is open.
        private string GetState()
        {
            ColonyEconomyModel model = economy.Model;
            if (model == null)
            {
                return "";
            }

            int percent = model.IsProjectRunning ? (int)(model.ProjectFraction * 100) : -1;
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
            Vector2 center = new Vector2(0, 320);
            DrawCircle(root, "Glow", 700, center, GalaxyMap.GetPlanetColor(terraformed) * new Color(1, 1, 1, 0.18f));
            DrawCircle(root, "Planet", 620, center, GalaxyMap.GetPlanetColor(terraformed));
            Random.State saved = Random.state;
            Random.InitState(11);
            int patches = Mathf.RoundToInt(terraformed * 9);
            for (int i = 0; i < 9; i++)
            {
                Vector2 at = center + Random.insideUnitCircle * 210;
                float size = Random.Range(70f, 150f);
                if (i < patches)
                {
                    Color patchColor = i % 3 == 2 ? new Color(0.27f, 0.56f, 0.8f, 0.85f) : new Color(0.3f, 0.6f, 0.3f, 0.8f);
                    DrawCircle(root, $"Patch{i}", size, at, patchColor);
                }
                else
                {
                    DrawCircle(root, $"Crater{i}", size * 0.45f, at, new Color(0f, 0f, 0f, 0.12f));
                }
            }

            Random.state = saved;
            DrawCircle(root, "Colony", 46, center + new Vector2(-40, 60), Theme.Sun);
            UIKit.Label(UIKit.Box(root, "ColonyLabel", new Vector2(300, 50), center + new Vector2(-40, 115)), "Your colony", Theme.Small, Theme.Cream,
                TextAlignmentOptions.Center, heading: true, wrap: false);

            RectTransform list = UIKit.Box(root, "ProjectsCard", new Vector2(960, 600), new Vector2(0, -330));
            UIKit.Card(list, Theme.WithAlpha(Theme.Card, 0.92f), 36f);
            UIKit.Label(UIKit.Anchored(list, "ProjectsTitle", new Vector2(0, 1), new Vector2(1, 1), 30, -86, 30, 24), "Terraforming", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            UIKit.Label(UIKit.Anchored(list, "Projects", Vector2.zero, Vector2.one, 30, 24, 30, 100), FormatProjectList(model), Theme.Body, Starlight,
                TextAlignmentOptions.TopLeft);

            BuildButtons(root, "Back to colony", ShowInnerLevel, "Galaxy map", ShowOuterLevel);
        }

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
                    sb.Append($"<color=#FFD27A>Under way: {project.displayName} {(int)(model.ProjectFraction * 100)}%</color>");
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
            List<Vector2> points = GalaxyMap.BuildLayout(stops.Count, new Vector2(760, 1000));
            Vector2 offset = new Vector2(-60, 80);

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
                DrawLine(root, $"Path{i}", points[i - 1] + offset, points[i] + offset, stops[i].Kind == StopKind.Ahead ? 4 : 8);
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
            float size = stop.Kind == StopKind.Current ? 130 : 96;
            if (stop.Kind == StopKind.Current)
            {
                DrawCircle(root, "Here", size + 34, at, Theme.Sun);
            }

            Color color = stop.Kind == StopKind.Ahead ? (stop.IsKnown ? GalaxyMap.GetPlanetColor(0) * 0.8f : Unknown) : GalaxyMap.GetPlanetColor(stop.Terraformed);
            color.a = 1;
            Image planet = DrawCircle(root, $"Stop{index}", size, at, color);
            planet.raycastTarget = true;
            Button tap = planet.gameObject.AddComponent<Button>();
            tap.targetGraphic = planet;
            tap.onClick.AddListener(() => ShowDetails(stop));

            bool labelRight = at.x <= offset.x + 120;
            float gap = (stop.Kind == StopKind.Current ? size + 34 : size) / 2 + 24 + 190;
            UIKit.Label(UIKit.Box(root, $"Label{index}", new Vector2(380, 90), at + new Vector2(labelRight ? gap : -gap, 0)),
                GalaxyMap.StopLabel(stop), Theme.Small, stop.Kind == StopKind.Ahead && !stop.IsKnown ? Faint : Starlight,
                labelRight ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);
        }

        private static void ShowHiddenPastCount(RectTransform root, DriftProgress drift)
        {
            int hidden = GalaxyMap.GetHiddenPastCount(drift);
            if (hidden > 0)
            {
                UIKit.Label(UIKit.Box(root, "Earlier", new Vector2(900, 40), new Vector2(0, -540)), $"+{hidden} earlier colonies further back", Theme.Small,
                    Faint, TextAlignmentOptions.Center, wrap: false);
            }
        }

        private void BuildDetailsCard(RectTransform root)
        {
            RectTransform card = UIKit.Box(root, "Details", new Vector2(980, 150), new Vector2(0, -650));
            UIKit.Card(card, Theme.WithAlpha(Theme.Card, 0.92f), 32f);
            details = UIKit.Label(UIKit.Fill(card, "Text", 22), "Tap a planet to see its story.", Theme.Body, Starlight, TextAlignmentOptions.Center);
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
            UIKit.Label(UIKit.Box(root, "Title", new Vector2(860, 90), new Vector2(0, 820)), title, Theme.Display, Theme.Cream,
                TextAlignmentOptions.Center, heading: true, wrap: false);
            UIKit.Label(UIKit.Box(root, "Stage", new Vector2(960, 56), new Vector2(0, 750)), subtitle, Theme.Body, Faint,
                TextAlignmentOptions.Center, wrap: false);
            RectTransform close = UIKit.Box(root, "Close", new Vector2(Theme.ButtonHeight, Theme.ButtonHeight), new Vector2(460, 840));
            UIKit.Secondary(close, null, () => Show(ZoomLevel.Colony));
            UIKit.IconImage(UIKit.Fill(close, "Icon", 30), Icon.Close, true, Theme.Cream);
        }

        private static void BuildButtons(RectTransform root, string left, System.Action onLeft, string right, System.Action onRight)
        {
            UIKit.Secondary(UIKit.Box(root, "Left", new Vector2(470, Theme.ButtonHeight + 8), new Vector2(-250, -810)), left, onLeft, Theme.Heading);
            UIKit.Primary(UIKit.Box(root, "Right", new Vector2(470, Theme.ButtonHeight + 8), new Vector2(250, -810)), right, onRight);
        }

        // ─── shapes ──────────────────────────────────────────────────────

        private static void DrawStars(RectTransform root)
        {
            Random.State saved = Random.state;
            Random.InitState(3);
            for (int i = 0; i < 70; i++)
            {
                Vector2 at = new Vector2(Random.Range(-530f, 530f), Random.Range(-950f, 950f));
                DrawCircle(root, $"Star{i}", Random.Range(3f, 8f), at, new Color(1, 1, 1, Random.Range(0.25f, 0.8f)));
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
            RectTransform lineRect = UIKit.Box(parent, name, new Vector2(delta.magnitude, width), (from + to) / 2);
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

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ZoomCircle" };
            Color32[] pixels = new Color32[size * size];
            float radius = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                    byte alpha = (byte)(Mathf.Clamp01(radius - distance) * 255);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
            return circle;
        }
    }
}
