/*
╔═ ColonyHUD.cs ════════════════════════════════════════════════════════════════════════
║  ui · colony screen
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      ColonyHUD   MonoBehaviour
║      Chip        class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      FullGame and MoneyLoopTest scenes  →  Colony tab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ ColonyHUD ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds the colony screen: top bar, goal, level, project, buildings
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy         ColonyEconomy       the Colony object
    ┃      canvas          RectTransform       the shell is built on it
    ┃      Suffixes        string[]            "", K, M, B … Dc
    ┃      ChipResources   ResourceType[]      Sunlight, Water, Harvest, Ore
    ┃      shell           UiShell             Shell
    ┃      rows            List<BuildingRow>   one per building
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GoalDisplay(string)                →  string
    ┃      CreditsLine(ColonyEconomyModel)    →  string
    ┃      ResourceLine(ColonyEconomyModel)   →  string
    ┃      LevelLine(ColonyEconomyModel)      →  string
    ┃      ProjectLine(ColonyEconomyModel)    →  string
    ┃      FormatNumber(double)               →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      any scene object, Colony and Canvas dragged in   lives for the scene
    */
    public class ColonyHUD : MonoBehaviour
    {
        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas to build the colony screen on.")]
        [SerializeField] private RectTransform canvas;

        // Short names for big numbers: K = thousand, M = million, and so on.
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };

        private static readonly ResourceType[] ChipResources =
            { ResourceType.Sunlight, ResourceType.Water, ResourceType.Harvest, ResourceType.Ore };

        private UiShell shell;
        private TextMeshProUGUI creditsText;
        private TextMeshProUGUI rateText;
        private TextMeshProUGUI crystalsText;
        private RectTransform crystalsPill;
        private RectTransform creditsIcon;
        private readonly List<Chip> chips = new List<Chip>();
        private TextMeshProUGUI goalText;
        private Image goalIcon;
        private TextMeshProUGUI levelName;
        private TextMeshProUGUI levelNext;
        private ProgressBar levelBar;
        private RectTransform projectCard;
        private Image projectIcon;
        private TextMeshProUGUI projectTitle;
        private TextMeshProUGUI projectStatus;
        private ProgressBar projectBar;
        private Button projectButton;
        private TextMeshProUGUI moreToDiscover;
        private RectTransform planetCard;
        private Image planetIcon;
        private TextMeshProUGUI planetName;
        private TextMeshProUGUI planetStatus;
        private readonly List<BuildingRow> rows = new List<BuildingRow>();

        private ColonyEconomyModel watchedModel;
        private string celebration;
        private float celebrationUntil;
        private float nextGoalUpdate;
        private int shownCrystals = -1;
        private double shownCredits = -1;
        private int builtFor = -1;

        public UiShell Shell => shell;

        private void Start()
        {
            if (canvas == null)
            {
                Canvas c = GetComponentInParent<Canvas>();
                canvas = c != null ? (RectTransform)c.transform : null;
            }

            if (canvas == null || economy == null)
            {
                enabled = false;
                return;
            }

            shell = UiShell.For(canvas);
            BuildTopBar();
            BuildGoal();
            BuildLevel();
            BuildPlanet();
            BuildProject();
            BuildRows();
            economy.ProgressReset += OnProgressReset;
            economy.Drifted += OnDrifted;
            economy.PlanetJumped += OnPlanetJumped;
            economy.Resumed += ShowWelcomeBack;
            ShowWelcomeBack();
        }

        private void OnDestroy()
        {
            if (economy != null)
            {
                economy.ProgressReset -= OnProgressReset;
                economy.Drifted -= OnDrifted;
                economy.PlanetJumped -= OnPlanetJumped;
                economy.Resumed -= ShowWelcomeBack;
            }

            Watch(null);
        }

        private void OnProgressReset() => BuildRows();

        private void OnDrifted()
        {
            BuildRows();
            if (economy.Drift != null)
            {
                shell.Celebrate($"Welcome to {economy.Drift.PlanetName}!", ArrivalLine(economy.Drift.Planet), Icon.Planet);
            }
        }

        private void OnPlanetJumped()
        {
            BuildRows();
            if (economy.Drift != null)
            {
                shell.Celebrate($"Playtest: {economy.Drift.PlanetName}", ArrivalLine(economy.Drift.Planet), Icon.Planet);
            }
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  sums up a planet's gift and hardship in one line
        ├─ example ───────────────────────────────────────
        │      no effects  →  "A fresh start, with your council…"
        */
        public static string ArrivalLine(PlanetRules planet)
        {
            if (planet == null || planet.effects == null || planet.effects.Count == 0)
            {
                return "A fresh start, with your council and lasting bonuses.";
            }

            List<string> parts = new List<string>();
            foreach (ColonyEffect e in planet.effects)
            {
                parts.Add(e.Describe());
            }

            return $"{ColonyGoals.Article(planet.displayName)} {planet.displayName} world: {string.Join(", ", parts)}. Tap the planet card to see its twist.";
        }

        // ─── planet card, over the colony view ───────────────────────────

        private void BuildPlanet()
        {
            RectTransform window = shell.Window;
            planetCard = UiKit.Pinned(window, "Planet", new Vector2(1, 0), new Vector2(370, 120), new Vector2(0, 0));
            Button tap = UiKit.Button(planetCard, null, 0, Theme.WithAlpha(Theme.NightDeep, 0.86f), ShowPlanetInfo);
            UiKit.Border(planetCard, Theme.WithAlpha(Theme.Sky, 0.45f), 34f);
            planetCard.GetComponent<Image>().pixelsPerUnitMultiplier = UiSprites.RadiusMultiplier(34f);
            planetIcon = UiKit.IconImage(UiKit.Pinned(planetCard, "Icon", new Vector2(0, 0.5f), new Vector2(76, 76), new Vector2(18, 0)), Icon.Planet);
            planetName = UiKit.Label(UiKit.Anchored(planetCard, "Name", new Vector2(0, 0.5f), new Vector2(1, 1), 104, 0, 16, 10), "", Theme.Body,
                Theme.Cream, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            planetStatus = UiKit.Label(UiKit.Anchored(planetCard, "Status", Vector2.zero, new Vector2(1, 0.5f), 104, 12, 16, 2), "", Theme.Small,
                Theme.SoftText, TextAlignmentOptions.TopLeft, wrap: false);
        }

        private void UpdatePlanet(ColonyEconomyModel m)
        {
            PlanetRules p = m.Planet;
            UiKit.Set(planetName, p.displayName);
            UiKit.Set(planetStatus, PlanetStatus(m));
            planetIcon.color = Color.Lerp(Color.white, p.planetColor, 0.6f);
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  says how the planet's twist stands right now
        ├─ example ───────────────────────────────────────
        │      Archipelago  →  "3/5 island plots"
        */
        public static string PlanetStatus(ColonyEconomyModel m)
        {
            PlanetRules p = m.Planet;
            if (p.HasNight)
            {
                string left = FormatDuration(System.TimeSpan.FromSeconds(System.Math.Ceiling(m.SecondsToDayChange)));
                return m.IsNight ? $"<color={Theme.Tag(Theme.Sky)}>Night</color> · sunrise in {left}" : $"<color={Theme.Tag(Theme.Sun)}>Day</color> · sunset in {left}";
            }

            if (m.HasPlotLimit)
            {
                return $"{m.PlotsUsed}/{m.PlotsTotal} {p.plotName}";
            }

            for (int i = 0; i < m.BuildingCount; i++)
            {
                int limit = m.GetLimit(i);
                if (limit >= 0)
                {
                    return $"{m.GetOwned(i)}/{limit} {m.GetLimitName(i)}";
                }
            }

            return "No twist";
        }

        private void ShowPlanetInfo()
        {
            ColonyEconomyModel m = economy.Model;
            PlanetRules p = m.Planet;
            (RectTransform root, RectTransform card) = shell.Popup("PlanetPopup", 940f);
            RectTransform head = UiKit.Child(card, "Head", 130);
            UiKit.IconImage(UiKit.Pinned(head, "Icon", new Vector2(0, 0.5f), new Vector2(120, 120), Vector2.zero), Icon.Planet).color =
                Color.Lerp(Color.white, p.planetColor, 0.6f);
            string where = economy.Drift != null ? economy.Drift.PlanetName : p.displayName;
            UiKit.Label(UiKit.Anchored(head, "Title", new Vector2(0, 0.5f), Vector2.one, 140, 0, 0, 0), where, Theme.Title, Theme.Cream,
                TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            UiKit.Label(UiKit.Anchored(head, "Kind", Vector2.zero, new Vector2(1, 0.5f), 140, 0, 0, 4), $"{p.displayName} world", Theme.Body,
                Theme.Sky, TextAlignmentOptions.TopLeft, heading: true, wrap: false);

            foreach (string line in PlanetLines(m))
            {
                // About 50 characters fit on a line of the popup.
                float height = 46f * Mathf.Ceil(line.Length / 50f) + 8f;
                UiKit.Label(UiKit.Child(card, "Line", height), line, Theme.Body, Theme.Cream, TextAlignmentOptions.TopLeft);
            }

            RectTransform ok = UiKit.Child(card, "Ok", Theme.ButtonHeight);
            UiKit.Primary(ok, "Got it", () => shell.ClosePopup(root), Theme.Body);
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  lists the twist, gift, hardship and signature building
        */
        public static List<string> PlanetLines(ColonyEconomyModel m)
        {
            PlanetRules p = m.Planet;
            List<string> lines = new List<string> { $"<b>Twist</b>  {p.twist}" };
            List<string> gifts = new List<string>();
            List<string> hardships = new List<string>();
            if (p.effects != null)
            {
                foreach (ColonyEffect e in p.effects)
                {
                    bool good = e.kind == EffectKind.BuildingCost ? e.amount < 0 : e.amount > 0;
                    (good ? gifts : hardships).Add(e.Describe());
                }
            }

            if (gifts.Count > 0)
            {
                lines.Add($"<color={Theme.Tag(Theme.Mint)}><b>Gift</b>  {string.Join(", ", gifts)}</color>");
            }

            if (hardships.Count > 0)
            {
                lines.Add($"<color={Theme.Tag(Theme.Rose)}><b>Hardship</b>  {string.Join(", ", hardships)}</color>");
            }

            for (int i = 0; i < m.BuildingCount; i++)
            {
                if (m.IsSignature(i) && m.IsAvailableHere(i))
                {
                    BuildingDefinition b = m.GetDefinition(i);
                    lines.Add($"<color={Theme.Tag(Theme.Sun)}><b>Only here</b>  {b.displayName}: {b.description}</color>");
                }
            }

            return lines;
        }

        // ─── top bar ─────────────────────────────────────────────────────

        private void BuildTopBar()
        {
            RectTransform bar = shell.TopBar;

            creditsIcon = UiKit.Pinned(bar, "CreditsIcon", new Vector2(0, 1), new Vector2(92, 92), new Vector2(28, -22));
            UiKit.IconImage(creditsIcon, Icon.Credits);
            creditsText = UiKit.Label(UiKit.Pinned(bar, "Credits", new Vector2(0, 1), new Vector2(560, 72), new Vector2(134, -14)), "0",
                Theme.Display, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            rateText = UiKit.Label(UiKit.Pinned(bar, "Rate", new Vector2(0, 1), new Vector2(600, 38), new Vector2(136, -84)), "",
                Theme.Small, Theme.SoftText, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);

            crystalsPill = UiKit.Pinned(bar, "Crystals", new Vector2(1, 1), new Vector2(230, 84), new Vector2(-26, -26));
            Button crystalButton = UiKit.Button(crystalsPill, null, 0, Theme.CardRaised, () =>
                shell.Toast($"Crystals: {economy.Model.Crystals}. Win them in minigames and daily missions.", Icon.Crystal));
            UiKit.Border(crystalsPill, Theme.WithAlpha(Theme.Sky, 0.6f), 42f);
            crystalsPill.GetComponent<Image>().pixelsPerUnitMultiplier = UiSprites.RadiusMultiplier(42f);
            UiKit.IconImage(UiKit.Pinned(crystalsPill, "Icon", new Vector2(0, 0.5f), new Vector2(60, 60), new Vector2(16, 0)), Icon.Crystal);
            crystalsText = UiKit.Label(UiKit.Anchored(crystalsPill, "Count", Vector2.zero, Vector2.one, 84, 6, 20, 6), "0", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineRight, heading: true, wrap: false);
            crystalButton.GetComponent<ButtonLook>().Refresh();

            RectTransform row = UiKit.Anchored(bar, "Chips", new Vector2(0, 0), new Vector2(1, 0), Theme.Margin, 18, Theme.Margin, -92);
            HorizontalLayoutGroup h = UiKit.Row(row, 10, null, TextAnchor.MiddleCenter);
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            foreach (ResourceType r in ChipResources)
            {
                chips.Add(new Chip(row, r.ToString(), Icons.For(r), Theme.ResourceColor(r), () => ResourceToast(r)));
            }

            chips.Add(new Chip(row, "Colonists", Icon.Colonists, Theme.ResourceColor(ResourceType.Colonists), PeopleToast));
            chips.Add(new Chip(row, "Happiness", Icon.Happiness, Theme.Coral, PeopleToast));
        }

        private void ResourceToast(ResourceType r)
        {
            ColonyEconomyModel m = economy.Model;
            double have = m.GetSupply(r), need = m.GetDemand(r);
            string text = need <= 0
                ? $"{r}: making {FormatNumber(have)}/sec. Nothing uses it yet."
                : m.GetSatisfaction(r) >= 0.999
                    ? $"{r}: making {FormatNumber(have)}/sec, using {FormatNumber(need)}. Enough to spare!"
                    : $"{r}: making {FormatNumber(have)}/sec but needs {FormatNumber(need)}. Build more!";
            shell.Toast(text, Icons.For(r));
        }

        private void PeopleToast()
        {
            ColonyEconomyModel m = economy.Model;
            shell.Toast($"{FormatNumber(m.Population)} colonists, {FormatNumber(m.CrewNeeded)} at work. " +
                        $"Happiness {m.Happiness * 100:0}% gives x{m.IncomeMultiplier.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} income.",
                Icon.Happiness);
        }

        private void UpdateTopBar(ColonyEconomyModel m)
        {
            double credits = m.Credits;
            UiKit.Set(creditsText, FormatNumber(credits));
            if (shownCredits >= 0 && (credits < shownCredits - 0.5 || credits > shownCredits * 1.05 + 10))
            {
                Juice.Pop(creditsText.transform, credits < shownCredits ? 0.06f : 0.12f);
                Juice.Pop(creditsIcon, 0.18f);
            }

            shownCredits = credits;
            string rate = $"+{FormatNumber(m.BoostedCreditsPerSecond)} credits / sec";
            if (m.IsSunny)
            {
                rate += $"   <color={Theme.Tag(Theme.Sun)}>Sunny x{m.EarningsMultiplier:0.#} · {FormatDuration(System.TimeSpan.FromSeconds(m.SunnySecondsLeft))}</color>";
            }

            UiKit.Set(rateText, rate);

            if (m.Crystals != shownCrystals)
            {
                if (shownCrystals >= 0)
                {
                    Juice.Pop(crystalsPill, 0.16f);
                    if (m.Crystals > shownCrystals)
                    {
                        shell.Float(crystalsPill.position, $"+{m.Crystals - shownCrystals}", Theme.Sky);
                    }
                }

                shownCrystals = m.Crystals;
                UiKit.Set(crystalsText, m.Crystals.ToString());
            }

            for (int i = 0; i < ChipResources.Length; i++)
            {
                ResourceType r = ChipResources[i];
                double need = m.GetDemand(r);
                chips[i].Show(FormatNumber(m.GetSupply(r)), need <= 0 ? (bool?)null : m.GetSatisfaction(r) >= 0.999);
            }

            chips[4].Show(FormatNumber(System.Math.Floor(m.Population + 1e-6)), m.CrewNeeded > 0 ? m.CrewNeeded <= m.Population + 1e-9 : (bool?)null);
            chips[5].Show($"{m.Happiness * 100:0}%", m.Happiness >= 0.6 ? true : m.Happiness < 0.4 ? false : (bool?)null);
        }

        // One resource in the top bar: icon, value and a dot that is mint
        // when there's enough and rose when short.
        /*
        ┏━ Chip ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  shows one top-bar count with an ok or short mark
        ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Show(string, bool?)   →  void
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      ColonyHUD   one per resource, Colonists, Happiness
        */
        private sealed class Chip
        {
            private readonly RectTransform rt;
            private readonly TextMeshProUGUI value;
            private readonly Image dot;
            private readonly RectTransform dotRt;
            private string last;
            private bool? lastOk;

            public Chip(RectTransform parent, string name, Icon icon, Color tint, System.Action onTap)
            {
                rt = UiKit.Child(parent, name);
                UiKit.Button(rt, null, 0, Theme.Card, onTap);
                rt.GetComponent<Image>().pixelsPerUnitMultiplier = UiSprites.RadiusMultiplier(30f);
                UiKit.Border(rt, Theme.WithAlpha(tint, 0.35f), 30f);
                UiKit.IconImage(UiKit.Pinned(rt, "Icon", new Vector2(0, 0.5f), new Vector2(46, 46), new Vector2(10, 0)), icon);
                value = UiKit.Label(UiKit.Anchored(rt, "Value", Vector2.zero, Vector2.one, 60, 6, 12, 6), "0", Theme.Body, Theme.Cream,
                    TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                dotRt = UiKit.Pinned(rt, "Dot", new Vector2(1, 1), new Vector2(14, 14), new Vector2(-14, -12));
                dot = UiKit.Dot(dotRt, Theme.Mint);
                rt.GetComponent<ButtonLook>().Refresh();
            }

            public void Show(string text, bool? ok)
            {
                if (UiKit.Set(value, text) && last != null && text.Length != last.Length)
                {
                    Juice.Pop(value.transform, 0.1f);
                }

                last = text;
                if (ok != lastOk)
                {
                    lastOk = ok;
                    dotRt.gameObject.SetActive(ok.HasValue);
                    dot.color = ok == true ? Theme.Mint : Theme.Rose;
                    if (ok.HasValue)
                    {
                        Juice.PopIn(dotRt, 0.3f);
                    }
                }
            }
        }

        // ─── goal banner ─────────────────────────────────────────────────

        private void BuildGoal()
        {
            RectTransform slot = shell.Slot("Goal");
            RectTransform card = UiKit.Fill(slot, "GoalBanner");
            UiKit.Card(card, Theme.Hex("#1b4a3f"), 48f, Theme.WithAlpha(Theme.Mint, 0.55f));
            RectTransform icon = UiKit.Pinned(card, "Icon", new Vector2(0, 0.5f), new Vector2(64, 64), new Vector2(20, 0));
            goalIcon = UiKit.IconImage(icon, Icon.Star);
            goalText = UiKit.Label(UiKit.Anchored(card, "Text", Vector2.zero, Vector2.one, 100, 10, 30, 10), "", Theme.Body, Theme.Cream,
                TextAlignmentOptions.MidlineLeft);
            goalText.fontStyle = FontStyles.Bold;
        }

        private void UpdateGoal(ColonyEconomyModel m)
        {
            if (Time.unscaledTime < nextGoalUpdate)
            {
                return;
            }

            nextGoalUpdate = Time.unscaledTime + 0.25f;
            bool celebrating = Time.unscaledTime < celebrationUntil;
            string goal = celebrating ? celebration : GoalDisplay(ColonyGoals.Next(m).Text);
            if (UiKit.Set(goalText, goal))
            {
                Juice.Pop(goalIcon.transform, 0.3f);
                goalIcon.sprite = Icons.Get(celebrating ? Icon.Sparkle : Icon.Star);
            }
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  drops "Goal: " and capitalizes the rest
        ├─ example ───────────────────────────────────────
        │      "Goal: build a Dome."  →  "Build a Dome."
        */
        public static string GoalDisplay(string goal)
        {
            if (string.IsNullOrEmpty(goal))
            {
                return "Your colony is humming along. Grow it as big as you like!";
            }

            return goal.StartsWith("Goal: ") ? char.ToUpperInvariant(goal[6]) + goal.Substring(7) : goal;
        }

        private void Celebrate(string title, string message, Icon icon)
        {
            celebration = message;
            celebrationUntil = Time.unscaledTime + 6f;
            nextGoalUpdate = 0;
            shell.Celebrate(title, message, icon);
        }

        private void OnLevelReached(int level)
        {
            string name = watchedModel.GetLevel(level).displayName;
            Celebrate("Level up!", $"Your colony is now {ColonyGoals.Article(name)} {name}!", Icon.Star);
        }

        private void OnProjectFinished(TerraformProjectDefinition project) =>
            Celebrate($"{project.displayName} is done!", BonusLine(project), Icon.Planet);

        private void Watch(ColonyEconomyModel model)
        {
            if (watchedModel == model)
            {
                return;
            }

            if (watchedModel != null)
            {
                watchedModel.LevelReached -= OnLevelReached;
                watchedModel.ProjectFinished -= OnProjectFinished;
            }

            watchedModel = model;
            if (watchedModel != null)
            {
                watchedModel.LevelReached += OnLevelReached;
                watchedModel.ProjectFinished += OnProjectFinished;
            }
        }

        // ─── level, over the colony view ─────────────────────────────────

        private void BuildLevel()
        {
            RectTransform window = shell.Window;
            RectTransform card = UiKit.Pinned(window, "Level", new Vector2(0, 0), new Vector2(640, 120), new Vector2(0, 0));
            UiKit.Card(card, Theme.WithAlpha(Theme.NightDeep, 0.86f), 34f, Theme.WithAlpha(Theme.Sun, 0.45f));
            levelName = UiKit.Label(UiKit.Anchored(card, "Name", new Vector2(0, 1), new Vector2(1, 1), 24, -54, 24, 8), "", Theme.Heading,
                Theme.Sun, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            levelNext = UiKit.Label(UiKit.Anchored(card, "Next", new Vector2(0, 0), new Vector2(1, 0), 24, 32, 24, -66), "", Theme.Small,
                Theme.SoftText, TextAlignmentOptions.MidlineLeft, wrap: false);
            RectTransform bar = UiKit.Anchored(card, "Bar", new Vector2(0, 0), new Vector2(1, 0), 24, 14, 24, -26);
            levelBar = UiKit.Bar(bar, Theme.Sun, null, 8f);
        }

        private void UpdateLevel(ColonyEconomyModel m)
        {
            UiKit.Set(levelName, m.LevelName);
            ColonyLevelDefinition next = m.NextLevel;
            if (next == null)
            {
                UiKit.Set(levelNext, "All grown up! The biggest colony there is.");
                levelBar.Value = 1;
                return;
            }

            List<string> needs = new List<string>();
            float fraction = 1f;
            if (next.population > 0)
            {
                needs.Add(Need(m.HasPopulationForNextLevel, $"{FormatNumber(System.Math.Floor(m.Population + 1e-6))}/{FormatNumber(next.population)} colonists"));
                fraction = Mathf.Min(fraction, (float)(m.Population / next.population));
            }

            if (next.happiness > 0)
            {
                needs.Add(Need(m.HasHappinessForNextLevel, $"{next.happiness * 100:0}% happy"));
                fraction = Mathf.Min(fraction, (float)(m.Happiness / next.happiness));
            }

            foreach (TerraformProjectDefinition project in m.ProjectsNeededForNextLevel)
            {
                needs.Add(Need(false, project.displayName));
            }

            UiKit.Set(levelNext, $"Next: {next.displayName}  {string.Join("  ", needs)}");
            levelBar.Value = fraction;
        }

        private static string Need(bool met, string text) =>
            $"<color={Theme.Tag(met ? Theme.Mint : Theme.Cream)}>{text}</color>";

        // ─── terraforming ────────────────────────────────────────────────

        private void BuildProject()
        {
            RectTransform slot = shell.Slot("Project");
            projectCard = UiKit.Child(slot.parent, "ProjectCard", 150);
            projectCard.SetSiblingIndex(slot.GetSiblingIndex());
            Object.Destroy(slot.gameObject);
            UiKit.Card(projectCard, Theme.Card, 34f, Theme.WithAlpha(Theme.Mint, 0.4f));
            RectTransform tile = UiKit.Pinned(projectCard, "Tile", new Vector2(0, 0.5f), new Vector2(96, 96), new Vector2(18, 0));
            projectIcon = UiKit.IconTile(tile, Icon.Planet, Theme.Mint, 24f, 14f);
            projectTitle = UiKit.Label(UiKit.Anchored(projectCard, "Title", new Vector2(0, 1), new Vector2(1, 1), 132, -66, 280, 18), "",
                Theme.Body, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            projectStatus = UiKit.Label(UiKit.Anchored(projectCard, "Status", new Vector2(0, 0), new Vector2(1, 0), 132, 46, 280, -84), "",
                Theme.Small, Theme.SoftText, TextAlignmentOptions.MidlineLeft);
            projectBar = UiKit.Bar(UiKit.Anchored(projectCard, "Bar", new Vector2(0, 0), new Vector2(1, 0), 132, 22, 28, -38), Theme.Mint, null, 8f);
            RectTransform button = UiKit.Pinned(projectCard, "Start", new Vector2(1, 0.5f), new Vector2(240, 96), new Vector2(-18, 0));
            projectButton = UiKit.Primary(button, "Start", StartProject, Theme.Body);
            projectButton.GetComponent<PressBounce>().OnRefused = () =>
                shell.Toast(economy.Model.IsProjectAvailable ? "Not enough credits to start yet." : "Grow your colony to start this one.", Icon.Planet);
        }

        private void StartProject()
        {
            if (economy.TryStartProject())
            {
                Juice.Pop(projectCard, 0.06f);
                shell.Float(projectButton.transform.position, "Terraforming!", Theme.Mint, Theme.Body);
            }
        }

        private void UpdateProject(ColonyEconomyModel m)
        {
            bool show = m.ProjectCount > 0;
            if (projectCard.gameObject.activeSelf != show)
            {
                projectCard.gameObject.SetActive(show);
            }

            if (!show)
            {
                return;
            }

            TerraformProjectDefinition p = m.CurrentProject;
            if (p == null)
            {
                UiKit.Set(projectTitle, "Terraforming complete!");
                UiKit.Set(projectStatus, "The planet is alive. Every project is done.");
                projectBar.Value = 1;
                projectButton.gameObject.SetActive(false);
                return;
            }

            bool running = m.IsProjectRunning;
            projectBar.gameObject.SetActive(running);
            projectButton.gameObject.SetActive(!running);
            // Without the button the text can use the card's full width.
            float right = running ? -28 : -280;
            projectTitle.rectTransform.offsetMax = new Vector2(right, projectTitle.rectTransform.offsetMax.y);
            projectStatus.rectTransform.offsetMax = new Vector2(right, projectStatus.rectTransform.offsetMax.y);
            if (running)
            {
                int percent = (int)System.Math.Floor(m.ProjectFraction * 100);
                UiKit.Set(projectTitle, $"{p.displayName}  <color={Theme.Tag(Theme.Mint)}>{percent}%</color>");
                double rate = m.ProjectRate;
                UiKit.Set(projectStatus, rate <= 0
                    ? $"Waiting for spare {FeedNames(p)}. Build more than you use."
                    : $"Spare {FeedNames(p)} +{FormatNumber(rate)}/sec · about {FormatDuration(System.TimeSpan.FromSeconds(m.ProjectSecondsLeft))} left");
                projectBar.Value = (float)m.ProjectFraction;
                return;
            }

            UiKit.Set(projectTitle, $"Terraform: {p.displayName}");
            if (m.Level < p.requiredLevel)
            {
                UiKit.Set(projectStatus, $"Opens at {m.GetLevel(p.requiredLevel).displayName}");
                projectButton.interactable = false;
                UiKit.SetLabel(projectButton, "Locked");
            }
            else
            {
                string bonus = BonusLine(p);
                UiKit.Set(projectStatus, string.IsNullOrEmpty(bonus) ? $"Fed by spare {FeedNames(p)}" : bonus);
                projectButton.interactable = m.CanStartProject;
                UiKit.SetLabel(projectButton, $"Start  {FormatNumber(p.startCost)}");
            }
        }

        // ─── building list ───────────────────────────────────────────────

        private void BuildRows()
        {
            if (shell == null || economy.Model == null)
            {
                return;
            }

            RectTransform list = shell.Slot("List");
            foreach (BuildingRow row in rows)
            {
                if (row != null)
                {
                    Destroy(row.gameObject);
                }
            }

            rows.Clear();
            if (moreToDiscover != null)
            {
                Destroy(moreToDiscover.transform.parent.gameObject);
            }

            for (int i = 0; i < economy.Model.BuildingCount; i++)
            {
                rows.Add(BuildingRow.Create(list, economy, shell, i));
            }

            RectTransform more = UiKit.Child(list, "MoreToDiscover", 70);
            moreToDiscover = UiKit.Label(UiKit.Fill(more, "Text"), "", Theme.Small, Theme.FaintText, TextAlignmentOptions.Center);
            builtFor = economy.Model.BuildingCount;
        }

        // Only the next locked building shows (as a mystery card); the rest are counted.
        private void UpdateRows(ColonyEconomyModel m)
        {
            if (builtFor != m.BuildingCount)
            {
                BuildRows();
            }

            bool shownLocked = false;
            int hidden = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                // Another planet's signature building never shows here.
                if (!m.IsAvailableHere(i))
                {
                    if (rows[i].gameObject.activeSelf)
                    {
                        rows[i].gameObject.SetActive(false);
                    }

                    continue;
                }

                bool unlocked = m.IsUnlocked(i);
                bool show = unlocked || !shownLocked;
                if (!unlocked)
                {
                    if (shownLocked)
                    {
                        hidden++;
                    }

                    shownLocked = true;
                }

                if (rows[i].gameObject.activeSelf != show)
                {
                    rows[i].gameObject.SetActive(show);
                    if (show)
                    {
                        Juice.PopIn(rows[i].transform);
                    }
                }
            }

            UiKit.Set(moreToDiscover, hidden > 0 ? $"+{hidden} more buildings to discover" : "You've found every building!");
        }

        // ─── welcome back ────────────────────────────────────────────────

        private RectTransform welcomeBack;

        private void ShowWelcomeBack()
        {
            // Only after at least a minute away, so a quick restart doesn't show "away 0s".
            bool earnedWhileAway = economy.LastOfflineEarnings >= 1 && economy.LastOfflineDuration.TotalSeconds >= 60;
            if (!earnedWhileAway)
            {
                return;
            }

            // Coming back twice before collecting shows only the latest amount.
            shell.ClosePopup(welcomeBack);
            (RectTransform root, RectTransform card) = shell.Popup("WelcomeBack", 900f);
            welcomeBack = root;
            RectTransform icon = UiKit.Child(card, "Icon", 150);
            UiKit.IconImage(UiKit.Box(icon, "Coin", new Vector2(150, 150), Vector2.zero), Icon.Credits);
            UiKit.Label(UiKit.Child(card, "Title", 70), "Welcome back!", Theme.Title, Theme.Cream, TextAlignmentOptions.Center, heading: true);
            UiKit.Label(UiKit.Child(card, "Away", 44), $"You were away {FormatDuration(economy.LastOfflineDuration)}. Your colony kept busy:",
                Theme.Body, Theme.SoftText, TextAlignmentOptions.Center);
            UiKit.Label(UiKit.Child(card, "Earned", 90), $"+{FormatNumber(economy.LastOfflineEarnings)} credits", Theme.Display, Theme.Sun,
                TextAlignmentOptions.Center, heading: true);
            RectTransform buttonRow = UiKit.Child(card, "Buttons", Theme.ButtonHeight);
            RectTransform collect = UiKit.Box(buttonRow, "Collect", new Vector2(520, Theme.ButtonHeight), Vector2.zero);
            UiKit.Primary(collect, "Collect", () =>
            {
                shell.Float(collect.position, $"+{FormatNumber(economy.LastOfflineEarnings)}", Theme.Sun, Theme.Title);
                Juice.Pop(creditsText.transform, 0.2f);
                shell.ClosePopup(root);
            });
        }

        // ─── every frame ─────────────────────────────────────────────────

        private void Update()
        {
            ColonyEconomyModel m = economy.Model;
            if (m == null || shell == null)
            {
                return;
            }

            Watch(m);
            UpdateTopBar(m);
            UpdateGoal(m);
            UpdateLevel(m);
            UpdatePlanet(m);
            UpdateProject(m);
            UpdateRows(m);
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  writes credits with Crystals beside them
        ├─ example ───────────────────────────────────────
        │      1234, 14  →  Credits: 1.23K, purple Crystals: 14
        */
        public static string CreditsLine(ColonyEconomyModel model) =>
            $"Credits: {FormatNumber(model.Credits)}   <color=#7359D9>Crystals: {model.Crystals}</color>";

        public static string ProductionLine(ColonyEconomyModel model)
        {
            string line = $"+{FormatNumber(model.BoostedCreditsPerSecond)} credits / sec";
            return model.IsSunny
                ? $"{line}   <color=#C77700>Sunny Spell x{model.EarningsMultiplier:0.#}, {FormatDuration(System.TimeSpan.FromSeconds(model.SunnySecondsLeft))} left</color>"
                : line;
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  writes the running project's progress, feed and time left
        ├─ example ───────────────────────────────────────
        │      Fresh Air at 42%  →  "Fresh Air 42%: spare Sunlight +18/sec, about 3m left"
        */
        public static string ProjectLine(ColonyEconomyModel model)
        {
            TerraformProjectDefinition p = model.CurrentProject;
            if (p == null)
            {
                return model.ProjectCount > 0 ? "Terraforming complete! The planet is alive." : "";
            }

            string feeds = FeedNames(p);
            if (!model.IsProjectRunning)
            {
                if (model.Level < p.requiredLevel)
                {
                    return $"Next project: {p.displayName}. Reach {model.GetLevel(p.requiredLevel).displayName} to start it.";
                }

                return $"Next project: {p.displayName}. Spare {feeds} will feed it. {BonusLine(p)}";
            }

            int percent = (int)System.Math.Floor(model.ProjectFraction * 100);
            double rate = model.ProjectRate;
            if (rate <= 0)
            {
                return $"<b>{p.displayName} {percent}%</b>: waiting for spare {feeds}. Build more than your colony uses.";
            }

            return $"<b>{p.displayName} {percent}%</b>: spare {feeds} +{FormatNumber(rate)}/sec, about {FormatDuration(System.TimeSpan.FromSeconds(model.ProjectSecondsLeft))} left";
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  says what a finished project gives
        ├─ example ───────────────────────────────────────
        │      happinessCapBonus 0.2  →  "Happiness can go 20% higher."
        */
        public static string BonusLine(TerraformProjectDefinition p)
        {
            List<string> parts = new System.Collections.Generic.List<string>();
            if (p.happinessCapBonus > 0)
            {
                parts.Add($"Happiness can go {p.happinessCapBonus * 100:0}% higher");
            }

            if (p.outputBonus != null && p.outputBonus.Count > 0)
            {
                bool same = p.outputBonus.TrueForAll(b => System.Math.Abs(b.amount - p.outputBonus[0].amount) < 1e-9);
                if (same && p.outputBonus.Count > 2)
                {
                    parts.Add($"everything grows {p.outputBonus[0].amount * 100:0}% faster");
                }
                else
                {
                    foreach (ResourceAmount b in p.outputBonus)
                    {
                        parts.Add($"+{b.amount * 100:0}% {b.resource}");
                    }
                }
            }

            if (p.creditsBonus > 0)
            {
                parts.Add($"+{p.creditsBonus * 100:0}% credits");
            }

            if (parts.Count == 0)
            {
                return "";
            }

            string text = string.Join(", ", parts) + ".";
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static string FeedNames(TerraformProjectDefinition p)
        {
            List<string> names = new System.Collections.Generic.List<string>();
            foreach (ResourceAmount feed in p.feeds)
            {
                names.Add(feed.resource.ToString());
            }

            if (names.Count <= 1)
            {
                return names.Count == 1 ? names[0] : "resources";
            }

            return string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1];
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  writes made / needed per resource, coloured green, red or grey
        ├─ example ───────────────────────────────────────
        │      Sunlight 12 of 8, Water 3 of 6  →  "Sunlight 12/8   Water 3/6"
        */
        public static string ResourceLine(ColonyEconomyModel model)
        {
            List<string> parts = new System.Collections.Generic.List<string>();
            foreach (ResourceType resource in (ResourceType[])System.Enum.GetValues(typeof(ResourceType)))
            {
                if (resource == ResourceType.Colonists)
                {
                    continue;
                }

                double have = model.GetSupply(resource);
                double need = model.GetDemand(resource);
                if (need <= 0)
                {
                    parts.Add($"<color=#666666>{resource} {FormatNumber(have)}</color>");
                    continue;
                }

                string color = model.GetSatisfaction(resource) >= 0.999 ? "#1E8A3E" : "#C62828";
                parts.Add($"<color={color}>{resource} {FormatNumber(have)}/{FormatNumber(need)}</color>");
            }

            return string.Join("   ", parts);
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  writes the level and the next one's needs, green or red each
        ├─ example ───────────────────────────────────────
        │      Outpost, 34 colonists  →  "Outpost   Next: Village needs 60 colonists (34), 60% Happiness"
        */
        public static string LevelLine(ColonyEconomyModel model)
        {
            string line = $"<b>{model.LevelName}</b>";
            ColonyLevelDefinition next = model.NextLevel;
            if (next == null)
            {
                return line + "   Your colony is all grown up!";
            }

            List<string> needs = new System.Collections.Generic.List<string>();
            if (next.population > 0)
            {
                string color = model.HasPopulationForNextLevel ? Green : Red;
                needs.Add($"<color={color}>{FormatNumber(next.population)} colonists ({FormatNumber(System.Math.Floor(model.Population + 1e-6))})</color>");
            }

            if (next.happiness > 0)
            {
                string color = model.HasHappinessForNextLevel ? Green : Red;
                needs.Add($"<color={color}>{next.happiness * 100:0}% Happiness</color>");
            }

            foreach (TerraformProjectDefinition project in model.ProjectsNeededForNextLevel)
            {
                needs.Add($"<color={Red}>{project.displayName}</color>");
            }

            return $"{line}   Next: {next.displayName} needs {string.Join(", ", needs)}";
        }

        private const string Green = "#1E8A3E";
        private const string Red = "#C62828";

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  writes population, crew and Happiness, coloured by thresholds
        ├─ example ───────────────────────────────────────
        │      24 colonists, 12 crew, 72%  →  "Population 24 (12 at work)   Happiness 72% (x1.22 income)"
        */
        public static string PopulationLine(ColonyEconomyModel model)
        {
            double population = model.Population;
            double crew = model.CrewNeeded;
            string people = $"Population {FormatNumber(population)}";
            if (crew > 0)
            {
                string crewColor = crew > population + 1e-9 ? "#C62828" : "#444444";
                people += $" <color={crewColor}>({FormatNumber(crew)} at work)</color>";
            }

            double h = model.Happiness;
            string color = h >= 0.6 ? "#1E8A3E" : h >= 0.4 ? "#B26A00" : "#C62828";
            string mood = $"<color={color}>Happiness {h * 100:0}% (x{model.IncomeMultiplier.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} income)</color>";
            return $"{people}   {mood}";
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  builds the welcome back popup's text
        ├─ example ───────────────────────────────────────
        │      7500, 2 h 5 m  →  "Welcome back!\nYou were away 2h 5m\nand earned 7.50K credits."
        */
        public static string WelcomeBackMessage(double earned, System.TimeSpan away)
        {
            return $"Welcome back!\nYou were away {FormatDuration(away)}\nand earned {FormatNumber(earned)} credits.";
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  writes a time span as short, friendly text
        ├─ example ───────────────────────────────────────
        │      2 h 5 m  →  "2h 5m"
        */
        public static string FormatDuration(System.TimeSpan time)
        {
            if (time.TotalMinutes < 1)
            {
                return $"{System.Math.Max(0, (int)time.TotalSeconds)}s";
            }

            if (time.TotalHours < 1)
            {
                return $"{(int)time.TotalMinutes}m";
            }

            int hours = (int)time.TotalHours;
            return time.Minutes == 0 ? $"{hours}h" : $"{hours}h {time.Minutes}m";
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  shortens a number with K, M, B suffixes, rounding down
        ├─ example ───────────────────────────────────────
        │      1234  →  "1.23K"
        */
        public static string FormatNumber(double value)
        {
            if (value < 1000)
            {
                // Show whole numbers only; nobody needs "12.374 credits".
                return System.Math.Floor(value).ToString("0");
            }

            int tier = 0;
            while (value >= 1000 && tier < Suffixes.Length - 1)
            {
                value /= 1000;
                tier++;
            }

            // Fewer decimals as the number gets longer: 1.23K, 12.3K, 123K.
            // Round down, so 999,999 shows as 999K rather than "1000K".
            int decimals = value < 10 ? 2 : value < 100 ? 1 : 0;
            double factor = System.Math.Pow(10, decimals);
            value = System.Math.Floor(value * factor + 1e-9) / factor;
            string format = decimals == 2 ? "0.00" : decimals == 1 ? "0.0" : "0";
            return value.ToString(format, System.Globalization.CultureInfo.InvariantCulture) + Suffixes[tier];
        }
    }
}
