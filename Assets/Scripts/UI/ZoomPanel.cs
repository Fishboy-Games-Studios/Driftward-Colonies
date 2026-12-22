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
    ┃      ZoomOut()                         →  void
    ┃      ZoomIn()                          →  void
    ┃      Show(ZoomLevel)                   →  void
    ┃      ProjectList(ColonyEconomyModel)   →  string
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
            UiShell shell = UiShell.For(canvas);
            RectTransform section = shell.Section(UiTab.Drift, 10, "LookAround");
            RectTransform card = UiKit.Child(section, "LookAround", 250);
            UiKit.Card(card, Theme.Card, 36f);
            UiKit.Label(UiKit.Anchored(card, "Title", new Vector2(0, 1), new Vector2(1, 1), 30, -76, 30, 24), "Look around", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            RectTransform buttons = UiKit.Anchored(card, "Buttons", Vector2.zero, new Vector2(1, 0), 30, 30, 30, -(30 + Theme.ButtonHeight));
            HorizontalLayoutGroup row = UiKit.Row(buttons, Theme.Gap);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            ViewButton(buttons, "PlanetButton", "The planet", Icon.Planet, () => Show(ZoomLevel.Planet));
            ViewButton(buttons, "GalaxyButton", "Galaxy map", Icon.Star, () => Show(ZoomLevel.Galaxy));
        }

        private static void ViewButton(RectTransform parent, string name, string label, Icon icon, System.Action onClick)
        {
            RectTransform rt = UiKit.Child(parent, name);
            UiKit.Secondary(rt, null, onClick);
            UiKit.IconImage(UiKit.Pinned(rt, "Icon", new Vector2(0, 0.5f), new Vector2(60, 60), new Vector2(22, 0)), icon);
            UiKit.Label(UiKit.Anchored(rt, "Label", Vector2.zero, Vector2.one, 94, 8, 16, 8), label, Theme.Body, Theme.Cream,
                TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            rt.GetComponent<ButtonLook>().Refresh();
        }

        private void Update()
        {
            if (view != null && State() != shownState)
            {
                Show(Level);
            }
        }

        public void ZoomOut() => Show(GalaxyMap.Out(Level));

        public void ZoomIn() => Show(GalaxyMap.In(Level));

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

            view = UiKit.Fill(canvas, "ZoomView");
            UiKit.Panel(view, Space);
            view.gameObject.AddComponent<SafeAreaFit>();
            Stars(view);
            if (level == ZoomLevel.Planet)
            {
                BuildPlanet(view);
            }
            else
            {
                BuildGalaxy(view);
            }

            shownState = State();
        }

        // Rebuild when the colony moves on while the view is open.
        private string State()
        {
            ColonyEconomyModel m = economy.Model;
            if (m == null)
            {
                return "";
            }

            int percent = m.IsProjectRunning ? (int)(m.ProjectFraction * 100) : -1;
            int past = economy.Drift != null ? economy.Drift.PastColonies.Count : 0;
            return $"{Level}|{m.Level}|{m.ProjectsDone}|{percent}|{past}|{HasCharts()}";
        }

        private bool HasCharts() => economy.Research != null && economy.Research.HasUnlock(GalaxyMap.ChartsUnlock);

        // ─── planet ──────────────────────────────────────────────────────

        private void BuildPlanet(RectTransform root)
        {
            ColonyEconomyModel m = economy.Model;
            string planet = economy.Drift != null ? economy.Drift.PlanetName : "Your planet";
            float terraformed = m.ProjectCount <= 0 ? 0 : (float)m.ProjectsDone / m.ProjectCount;

            Title(root, planet, $"{m.LevelName}  ·  {GalaxyMap.StageName(m.ProjectsDone, m.ProjectCount)}");

            // The planet, with patches of green and water that grow as terraforming goes on.
            Vector2 center = new Vector2(0, 320);
            Circle(root, "Glow", 700, center, GalaxyMap.PlanetColor(terraformed) * new Color(1, 1, 1, 0.18f));
            Circle(root, "Planet", 620, center, GalaxyMap.PlanetColor(terraformed));
            Random.State saved = Random.state;
            Random.InitState(11);
            int patches = Mathf.RoundToInt(terraformed * 9);
            for (int i = 0; i < 9; i++)
            {
                Vector2 at = center + Random.insideUnitCircle * 210;
                float size = Random.Range(70f, 150f);
                if (i < patches)
                {
                    Color c = i % 3 == 2 ? new Color(0.27f, 0.56f, 0.8f, 0.85f) : new Color(0.3f, 0.6f, 0.3f, 0.8f);
                    Circle(root, $"Patch{i}", size, at, c);
                }
                else
                {
                    Circle(root, $"Crater{i}", size * 0.45f, at, new Color(0f, 0f, 0f, 0.12f));
                }
            }

            Random.state = saved;
            Circle(root, "Colony", 46, center + new Vector2(-40, 60), Theme.Sun);
            UiKit.Label(UiKit.Box(root, "ColonyLabel", new Vector2(300, 50), center + new Vector2(-40, 115)), "Your colony", Theme.Small, Theme.Cream,
                TextAlignmentOptions.Center, heading: true, wrap: false);

            RectTransform list = UiKit.Box(root, "ProjectsCard", new Vector2(960, 600), new Vector2(0, -330));
            UiKit.Card(list, Theme.WithAlpha(Theme.Card, 0.92f), 36f);
            UiKit.Label(UiKit.Anchored(list, "ProjectsTitle", new Vector2(0, 1), new Vector2(1, 1), 30, -86, 30, 24), "Terraforming", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            UiKit.Label(UiKit.Anchored(list, "Projects", Vector2.zero, Vector2.one, 30, 24, 30, 100), ProjectList(m), Theme.Body, Starlight,
                TextAlignmentOptions.TopLeft);

            Buttons(root, "Back to colony", ZoomIn, "Galaxy map", ZoomOut);
        }

        public static string ProjectList(ColonyEconomyModel m)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < m.ProjectCount; i++)
            {
                TerraformProjectDefinition p = m.GetProject(i);
                if (i < m.ProjectsDone)
                {
                    sb.Append($"<color=#7FDCB5>Done: {p.displayName}</color>");
                }
                else if (i == m.ProjectsDone && m.IsProjectRunning)
                {
                    sb.Append($"<color=#FFD27A>Under way: {p.displayName} {(int)(m.ProjectFraction * 100)}%</color>");
                }
                else if (i == m.ProjectsDone)
                {
                    sb.Append($"Next: {p.displayName}");
                }
                else
                {
                    sb.Append($"<color=#7FA0A3>Later: {p.displayName}</color>");
                }

                sb.Append('\n');
            }

            return sb.ToString().TrimEnd();
        }

        // ─── galaxy ──────────────────────────────────────────────────────

        private void BuildGalaxy(RectTransform root)
        {
            DriftProgress drift = economy.Drift;
            ColonyEconomyModel m = economy.Model;
            int colony = drift != null ? drift.ColonyNumber : 1;
            Title(root, "The Drift", $"Colony {colony}. The path of planets goes on forever.");

            List<GalaxyStop> stops = GalaxyMap.Build(drift, m, HasCharts());
            List<Vector2> points = GalaxyMap.Layout(stops.Count, new Vector2(760, 1000));
            Vector2 offset = new Vector2(-60, 80);

            for (int i = 1; i < points.Count; i++)
            {
                Line(root, $"Path{i}", points[i - 1] + offset, points[i] + offset, stops[i].Kind == StopKind.Ahead ? 4 : 8);
            }

            for (int i = 0; i < stops.Count; i++)
            {
                GalaxyStop stop = stops[i];
                Vector2 at = points[i] + offset;
                float size = stop.Kind == StopKind.Current ? 130 : 96;
                if (stop.Kind == StopKind.Current)
                {
                    Circle(root, "Here", size + 34, at, Theme.Sun);
                }

                Color color = stop.Kind == StopKind.Ahead ? (stop.Known ? GalaxyMap.PlanetColor(0) * 0.8f : Unknown) : GalaxyMap.PlanetColor(stop.Terraformed);
                color.a = 1;
                Image planet = Circle(root, $"Stop{i}", size, at, color);
                planet.raycastTarget = true;
                Button tap = planet.gameObject.AddComponent<Button>();
                tap.targetGraphic = planet;
                tap.onClick.AddListener(() => ShowDetails(stop));

                bool labelRight = at.x <= offset.x + 120;
                float gap = (stop.Kind == StopKind.Current ? size + 34 : size) / 2 + 24 + 190;
                UiKit.Label(UiKit.Box(root, $"Label{i}", new Vector2(380, 90), at + new Vector2(labelRight ? gap : -gap, 0)),
                    GalaxyMap.StopLabel(stop), Theme.Small, stop.Kind == StopKind.Ahead && !stop.Known ? Faint : Starlight,
                    labelRight ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);
            }

            int hidden = GalaxyMap.HiddenPast(drift);
            if (hidden > 0)
            {
                UiKit.Label(UiKit.Box(root, "Earlier", new Vector2(900, 40), new Vector2(0, -540)), $"+{hidden} earlier colonies further back", Theme.Small,
                    Faint, TextAlignmentOptions.Center, wrap: false);
            }

            RectTransform card = UiKit.Box(root, "Details", new Vector2(980, 150), new Vector2(0, -650));
            UiKit.Card(card, Theme.WithAlpha(Theme.Card, 0.92f), 32f);
            details = UiKit.Label(UiKit.Fill(card, "Text", 22), "Tap a planet to see its story.", Theme.Body, Starlight, TextAlignmentOptions.Center);

            Buttons(root, "The planet", ZoomIn, "Back to colony", () => Show(ZoomLevel.Colony));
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
                foreach (PastColony p in economy.Drift.PastColonies)
                {
                    if (p.PlanetIndex == stop.PlanetIndex)
                    {
                        past = p;
                    }
                }
            }

            details.text = GalaxyMap.StopDetails(stop, past);
        }

        // ─── pieces ──────────────────────────────────────────────────────

        private void Title(RectTransform root, string title, string subtitle)
        {
            UiKit.Label(UiKit.Box(root, "Title", new Vector2(860, 90), new Vector2(0, 820)), title, Theme.Display, Theme.Cream,
                TextAlignmentOptions.Center, heading: true, wrap: false);
            UiKit.Label(UiKit.Box(root, "Stage", new Vector2(960, 56), new Vector2(0, 750)), subtitle, Theme.Body, Faint,
                TextAlignmentOptions.Center, wrap: false);
            RectTransform close = UiKit.Box(root, "Close", new Vector2(Theme.ButtonHeight, Theme.ButtonHeight), new Vector2(460, 840));
            UiKit.Secondary(close, null, () => Show(ZoomLevel.Colony));
            UiKit.IconImage(UiKit.Fill(close, "Icon", 30), Icon.Close, true, Theme.Cream);
        }

        private static void Buttons(RectTransform root, string left, System.Action onLeft, string right, System.Action onRight)
        {
            UiKit.Secondary(UiKit.Box(root, "Left", new Vector2(470, Theme.ButtonHeight + 8), new Vector2(-250, -810)), left, onLeft, Theme.Heading);
            UiKit.Primary(UiKit.Box(root, "Right", new Vector2(470, Theme.ButtonHeight + 8), new Vector2(250, -810)), right, onRight);
        }

        // ─── shapes ──────────────────────────────────────────────────────

        private static void Stars(RectTransform root)
        {
            Random.State saved = Random.state;
            Random.InitState(3);
            for (int i = 0; i < 70; i++)
            {
                Vector2 at = new Vector2(Random.Range(-530f, 530f), Random.Range(-950f, 950f));
                Circle(root, $"Star{i}", Random.Range(3f, 8f), at, new Color(1, 1, 1, Random.Range(0.25f, 0.8f)));
            }

            Random.state = saved;
        }

        private static Image Circle(RectTransform parent, string name, float size, Vector2 at, Color color)
        {
            Image image = UiKit.Panel(UiKit.Box(parent, name, new Vector2(size, size), at), color, false);
            image.sprite = CircleSprite();
            return image;
        }

        private static void Line(RectTransform parent, string name, Vector2 from, Vector2 to, float width)
        {
            Vector2 d = to - from;
            RectTransform rt = UiKit.Box(parent, name, new Vector2(d.magnitude, width), (from + to) / 2);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            UiKit.Panel(rt, PathColor, false);
        }

        // A soft-edged white disc, made once in code so no art asset is needed.
        private static Sprite CircleSprite()
        {
            if (circle != null)
            {
                return circle;
            }

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ZoomCircle" };
            Color32[] pixels = new Color32[size * size];
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    byte a = (byte)(Mathf.Clamp01(r - d) * 255);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
            return circle;
        }
    }
}
