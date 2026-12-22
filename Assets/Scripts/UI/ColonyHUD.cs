/*
╔═ ColonyHUD.cs ════════════════════════════════════════════════════════════════════════
║  ui · colony screen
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
    ┃  builds the colony screen: top bar, goal, level, planet, project, buildings
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy         ColonyEconomy       the Colony object
    ┃      canvas          RectTransform       the shell is built on it
    ┃      Suffixes        string[]            "", K, M, B … Dc
    ┃      ChipResources   ResourceType[]      Sunlight, Water, Harvest, Ore
    ┃      shell           UIShell             Shell
    ┃      rows            List<BuildingRow>   one per building
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      FormatNumber(double)                      →  string
    ┃      FormatDuration(TimeSpan)                  →  string
    ┃      FormatLevelLine(ColonyEconomyModel)       →  string
    ┃      FormatProjectLine(ColonyEconomyModel)     →  string
    ┃      FormatProductionLine(ColonyEconomyModel)  →  string
    ┃      FormatCreditsLine(ColonyEconomyModel)     →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      any scene object, Colony and Canvas dragged in   lives for the scene
    */
    public class ColonyHUD : MonoBehaviour
    {
        private const string Green = "#1E8A3E";
        private const string Red = "#C62828";

        private const float MiddleAnchor = 0.5f;
        private const float CardRadius = 34f;
        private const float BarRadius = 8f;
        private const float OverlayCardAlpha = 0.86f;
        private const float OverlayBorderAlpha = 0.45f;

        private const int PlanetCardWidth = 370;
        private const int PlanetCardHeight = 120;
        private const int PlanetIconSize = 76;
        private const int PlanetIconOffsetX = 18;
        private const int PlanetTextLeft = 104;
        private const int PlanetTextRight = 16;
        private const int PlanetNameTopInset = 10;
        private const int PlanetStatusBottomInset = 12;
        private const int PlanetStatusTopInset = 2;
        private const float PlanetTintAmount = 0.6f;

        private const float PlanetPopupWidth = 940f;
        private const int PlanetHeadHeight = 130;
        private const int PlanetPopupIconSize = 120;
        private const int PlanetPopupTextLeft = 140;
        private const int PlanetKindTopInset = 4;
        private const float PopupLineHeight = 46f;
        private const float PopupCharactersPerLine = 50f;
        private const float PopupLinePadding = 8f;

        private const int CreditsIconSize = 92;
        private const int CreditsIconOffsetX = 28;
        private const int CreditsIconOffsetY = -22;
        private const int CreditsTextWidth = 560;
        private const int CreditsTextHeight = 72;
        private const int CreditsTextOffsetX = 134;
        private const int CreditsTextOffsetY = -14;
        private const int RateTextWidth = 600;
        private const int RateTextHeight = 38;
        private const int RateTextOffsetX = 136;
        private const int RateTextOffsetY = -84;

        private const int CrystalsPillWidth = 230;
        private const int CrystalsPillHeight = 84;
        private const int CrystalsPillInset = 26;
        private const float CrystalsBorderAlpha = 0.6f;
        private const float CrystalsPillRadius = 42f;
        private const int CrystalsIconSize = 60;
        private const int CrystalsIconOffsetX = 16;
        private const int CrystalsCountLeft = 84;
        private const int CrystalsCountVerticalInset = 6;
        private const int CrystalsCountRight = 20;

        private const int ChipRowBottom = 18;
        private const int ChipRowTop = 92;
        private const int ChipSpacing = 10;
        private const int ColonistsChipIndex = 4;
        private const int HappinessChipIndex = 5;

        private const double CreditsDropSlack = 0.5;
        private const double CreditsJumpRatio = 1.05;
        private const int CreditsJumpSlack = 10;
        private const float CreditsDropPop = 0.06f;
        private const float CreditsGainPop = 0.12f;
        private const float CreditsIconPop = 0.18f;
        private const float CrystalsPop = 0.16f;

        private const float GoalCardRadius = 48f;
        private const float GoalBorderAlpha = 0.55f;
        private const int GoalIconSize = 64;
        private const int GoalIconOffsetX = 20;
        private const int GoalTextLeft = 100;
        private const int GoalTextVerticalInset = 10;
        private const int GoalTextRight = 30;
        private const float GoalRefreshSeconds = 0.25f;
        private const float GoalIconPop = 0.3f;
        private const int GoalPrefixLength = 6;
        private const float CelebrationSeconds = 6f;

        private const int LevelCardWidth = 640;
        private const int LevelCardHeight = 120;
        private const int LevelSideInset = 24;
        private const int LevelNameBottomDepth = 54;
        private const int LevelNameTopDepth = 8;
        private const int LevelNextBottom = 32;
        private const int LevelNextTop = 66;
        private const int LevelBarBottom = 14;
        private const int LevelBarTop = 26;

        private const int ProjectCardHeight = 150;
        private const float ProjectBorderAlpha = 0.4f;
        private const int ProjectTileSize = 96;
        private const int ProjectTileOffsetX = 18;
        private const float ProjectIconRadius = 24f;
        private const float ProjectIconInset = 14f;
        private const int ProjectTextLeft = 132;
        private const int ProjectTextRightBesideButton = 280;
        private const int ProjectRightInset = 28;
        private const int ProjectTitleTopDepth = 18;
        private const int ProjectTitleBottomDepth = 66;
        private const int ProjectStatusBottom = 46;
        private const int ProjectStatusTop = 84;
        private const int ProjectBarBottom = 22;
        private const int ProjectBarTop = 38;
        private const int StartButtonWidth = 240;
        private const int StartButtonHeight = 96;
        private const int StartButtonInset = 18;
        private const float ProjectStartPop = 0.06f;

        private const int MoreToDiscoverHeight = 70;

        private const int MinAwaySeconds = 60;
        private const float WelcomePopupWidth = 900f;
        private const int WelcomeCoinSize = 150;
        private const int WelcomeTitleHeight = 70;
        private const int WelcomeAwayHeight = 44;
        private const int WelcomeEarnedHeight = 90;
        private const int CollectButtonWidth = 520;
        private const float CollectPop = 0.2f;

        private const int PercentScale = 100;
        private const double FullSatisfaction = 0.999;
        private const double HappyThreshold = 0.6;
        private const double UnhappyThreshold = 0.4;
        private const double PopulationRoundingSlack = 1e-6;
        private const double CrewTolerance = 1e-9;
        private const double SameBonusTolerance = 1e-9;
        private const int MaxBonusesListedSeparately = 2;

        private const int SuffixStep = 1000;
        private const int TwoDecimalsBelow = 10;
        private const int OneDecimalBelow = 100;
        private const int TwoDecimals = 2;
        private const int DecimalBase = 10;
        private const double RoundingNudge = 1e-9;

        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas to build the colony screen on.")]
        [SerializeField] private RectTransform canvas;

        // Short names for big numbers: K = thousand, M = million, and so on.
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };

        private static readonly ResourceType[] ChipResources =
            { ResourceType.Sunlight, ResourceType.Water, ResourceType.Harvest, ResourceType.Ore };

        private UIShell shell;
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

        public UIShell Shell => shell;

        private void Start()
        {
            if (canvas == null)
            {
                Canvas parentCanvas = GetComponentInParent<Canvas>();
                canvas = parentCanvas != null ? (RectTransform)parentCanvas.transform : null;
            }

            if (canvas == null || economy == null)
            {
                enabled = false;
                return;
            }

            shell = UIShell.GetOrCreate(canvas);
            BuildTopBar();
            BuildGoal();
            BuildLevel();
            BuildPlanet();
            BuildProject();
            BuildRows();
            economy.ProgressReset += OnProgressReset;
            economy.Drifted += OnDrifted;
            economy.PlanetJumped += OnPlanetJumped;
            economy.Resumed += OnResumed;
            ShowWelcomeBack();
        }

        private void OnDestroy()
        {
            if (economy != null)
            {
                economy.ProgressReset -= OnProgressReset;
                economy.Drifted -= OnDrifted;
                economy.PlanetJumped -= OnPlanetJumped;
                economy.Resumed -= OnResumed;
            }

            SetWatchedModel(null);
        }

        private void OnProgressReset() => BuildRows();

        private void OnDrifted()
        {
            BuildRows();
            if (economy.Drift != null)
            {
                shell.ShowCelebration($"Welcome to {economy.Drift.PlanetName}!", FormatArrivalLine(economy.Drift.Planet), Icon.Planet);
            }
        }

        private void OnPlanetJumped()
        {
            BuildRows();
            if (economy.Drift != null)
            {
                shell.ShowCelebration($"Playtest: {economy.Drift.PlanetName}", FormatArrivalLine(economy.Drift.Planet), Icon.Planet);
            }
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  sums up a planet's effects in one line
        ├─ example ───────────────────────────────────────
        │      no effects  →  "A fresh start, with your council…"
        */
        public static string FormatArrivalLine(PlanetRules planet)
        {
            if (planet == null || planet.effects == null || planet.effects.Count == 0)
            {
                return "A fresh start, with your council and lasting bonuses.";
            }

            List<string> parts = new List<string>();
            foreach (ColonyEffect effect in planet.effects)
            {
                parts.Add(effect.Describe());
            }

            return $"{ColonyGoals.GetArticle(planet.displayName)} {planet.displayName} world: {string.Join(", ", parts)}. Tap the planet card to see its twist.";
        }

        // ─── planet card, over the colony view ───────────────────────────

        private void BuildPlanet()
        {
            RectTransform window = shell.Window;
            planetCard = UIKit.Pinned(window, "Planet", new Vector2(1, 0), new Vector2(PlanetCardWidth, PlanetCardHeight), new Vector2(0, 0));
            Button tap = UIKit.Button(planetCard, null, 0, Theme.WithAlpha(Theme.NightDeep, OverlayCardAlpha), ShowPlanetInfo);
            UIKit.Border(planetCard, Theme.WithAlpha(Theme.Sky, OverlayBorderAlpha), CardRadius);
            planetCard.GetComponent<Image>().pixelsPerUnitMultiplier = UISprites.GetRadiusMultiplier(CardRadius);
            planetIcon = UIKit.IconImage(UIKit.Pinned(planetCard, "Icon", new Vector2(0, MiddleAnchor), new Vector2(PlanetIconSize, PlanetIconSize), new Vector2(PlanetIconOffsetX, 0)), Icon.Planet);
            planetName = UIKit.Label(UIKit.Anchored(planetCard, "Name", new Vector2(0, MiddleAnchor), new Vector2(1, 1), PlanetTextLeft, 0, PlanetTextRight, PlanetNameTopInset), "", Theme.Body,
                Theme.Cream, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            planetStatus = UIKit.Label(UIKit.Anchored(planetCard, "Status", Vector2.zero, new Vector2(1, MiddleAnchor), PlanetTextLeft, PlanetStatusBottomInset, PlanetTextRight, PlanetStatusTopInset), "", Theme.Small,
                Theme.SoftText, TextAlignmentOptions.TopLeft, wrap: false);
        }

        private void UpdatePlanet(ColonyEconomyModel model)
        {
            PlanetRules planet = model.Planet;
            UIKit.TrySetText(planetName, planet.displayName);
            UIKit.TrySetText(planetStatus, FormatPlanetStatus(model));
            planetIcon.color = Color.Lerp(Color.white, planet.planetColor, PlanetTintAmount);
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  says how the planet's twist stands right now
        ├─ example ───────────────────────────────────────
        │      Archipelago  →  "3/5 island plots"
        */
        public static string FormatPlanetStatus(ColonyEconomyModel model)
        {
            PlanetRules planet = model.Planet;
            if (planet.HasNight)
            {
                string left = FormatDuration(System.TimeSpan.FromSeconds(System.Math.Ceiling(model.SecondsToDayChange)));
                return model.IsNight ? $"<color={Theme.Tag(Theme.Sky)}>Night</color> · sunrise in {left}" : $"<color={Theme.Tag(Theme.Sun)}>Day</color> · sunset in {left}";
            }

            if (model.HasPlotLimit)
            {
                return $"{model.PlotsUsed}/{model.PlotsTotal} {planet.plotName}";
            }

            for (int i = 0; i < model.BuildingCount; i++)
            {
                int limit = model.GetLimit(i);
                if (limit >= 0)
                {
                    return $"{model.GetOwned(i)}/{limit} {model.GetLimitName(i)}";
                }
            }

            return "No twist";
        }

        private void ShowPlanetInfo()
        {
            ColonyEconomyModel model = economy.Model;
            PlanetRules planet = model.Planet;
            (RectTransform root, RectTransform card) = shell.OpenPopup("PlanetPopup", PlanetPopupWidth);
            RectTransform head = UIKit.Child(card, "Head", PlanetHeadHeight);
            UIKit.IconImage(UIKit.Pinned(head, "Icon", new Vector2(0, MiddleAnchor), new Vector2(PlanetPopupIconSize, PlanetPopupIconSize), Vector2.zero), Icon.Planet).color =
                Color.Lerp(Color.white, planet.planetColor, PlanetTintAmount);
            string where = economy.Drift != null ? economy.Drift.PlanetName : planet.displayName;
            UIKit.Label(UIKit.Anchored(head, "Title", new Vector2(0, MiddleAnchor), Vector2.one, PlanetPopupTextLeft, 0, 0, 0), where, Theme.Title, Theme.Cream,
                TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            UIKit.Label(UIKit.Anchored(head, "Kind", Vector2.zero, new Vector2(1, MiddleAnchor), PlanetPopupTextLeft, 0, 0, PlanetKindTopInset), $"{planet.displayName} world", Theme.Body,
                Theme.Sky, TextAlignmentOptions.TopLeft, heading: true, wrap: false);

            foreach (string line in FormatPlanetLines(model))
            {
                // About 50 characters fit on a line of the popup.
                float height = PopupLineHeight * Mathf.Ceil(line.Length / PopupCharactersPerLine) + PopupLinePadding;
                UIKit.Label(UIKit.Child(card, "Line", height), line, Theme.Body, Theme.Cream, TextAlignmentOptions.TopLeft);
            }

            RectTransform ok = UIKit.Child(card, "Ok", Theme.ButtonHeight);
            UIKit.Primary(ok, "Got it", () => shell.ClosePopup(root), Theme.Body);
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  lists the planet popup's lines: twist, gifts, hardships, only-here buildings
        */
        public static List<string> FormatPlanetLines(ColonyEconomyModel model)
        {
            PlanetRules planet = model.Planet;
            List<string> lines = new List<string> { $"<b>Twist</b>  {planet.twist}" };
            List<string> gifts = new List<string>();
            List<string> hardships = new List<string>();
            if (planet.effects != null)
            {
                foreach (ColonyEffect effect in planet.effects)
                {
                    bool good = effect.kind == EffectKind.BuildingCost ? effect.amount < 0 : effect.amount > 0;
                    (good ? gifts : hardships).Add(effect.Describe());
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

            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (model.IsSignature(i) && model.IsAvailableHere(i))
                {
                    BuildingDefinition building = model.GetDefinition(i);
                    lines.Add($"<color={Theme.Tag(Theme.Sun)}><b>Only here</b>  {building.displayName}: {building.description}</color>");
                }
            }

            return lines;
        }

        // ─── top bar ─────────────────────────────────────────────────────

        private void BuildTopBar()
        {
            RectTransform bar = shell.TopBar;

            creditsIcon = UIKit.Pinned(bar, "CreditsIcon", new Vector2(0, 1), new Vector2(CreditsIconSize, CreditsIconSize), new Vector2(CreditsIconOffsetX, CreditsIconOffsetY));
            UIKit.IconImage(creditsIcon, Icon.Credits);
            creditsText = UIKit.Label(UIKit.Pinned(bar, "Credits", new Vector2(0, 1), new Vector2(CreditsTextWidth, CreditsTextHeight), new Vector2(CreditsTextOffsetX, CreditsTextOffsetY)), "0",
                Theme.Display, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            rateText = UIKit.Label(UIKit.Pinned(bar, "Rate", new Vector2(0, 1), new Vector2(RateTextWidth, RateTextHeight), new Vector2(RateTextOffsetX, RateTextOffsetY)), "",
                Theme.Small, Theme.SoftText, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);

            crystalsPill = UIKit.Pinned(bar, "Crystals", new Vector2(1, 1), new Vector2(CrystalsPillWidth, CrystalsPillHeight), new Vector2(-CrystalsPillInset, -CrystalsPillInset));
            Button crystalButton = UIKit.Button(crystalsPill, null, 0, Theme.CardRaised, () =>
                shell.ShowToast($"Crystals: {economy.Model.Crystals}. Win them in minigames and daily missions.", Icon.Crystal));
            UIKit.Border(crystalsPill, Theme.WithAlpha(Theme.Sky, CrystalsBorderAlpha), CrystalsPillRadius);
            crystalsPill.GetComponent<Image>().pixelsPerUnitMultiplier = UISprites.GetRadiusMultiplier(CrystalsPillRadius);
            UIKit.IconImage(UIKit.Pinned(crystalsPill, "Icon", new Vector2(0, MiddleAnchor), new Vector2(CrystalsIconSize, CrystalsIconSize), new Vector2(CrystalsIconOffsetX, 0)), Icon.Crystal);
            crystalsText = UIKit.Label(UIKit.Anchored(crystalsPill, "Count", Vector2.zero, Vector2.one, CrystalsCountLeft, CrystalsCountVerticalInset, CrystalsCountRight, CrystalsCountVerticalInset), "0", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineRight, heading: true, wrap: false);
            crystalButton.GetComponent<ButtonLook>().Refresh();

            RectTransform row = UIKit.Anchored(bar, "Chips", new Vector2(0, 0), new Vector2(1, 0), Theme.Margin, ChipRowBottom, Theme.Margin, -ChipRowTop);
            HorizontalLayoutGroup chipLayout = UIKit.Row(row, ChipSpacing, null, TextAnchor.MiddleCenter);
            chipLayout.childForceExpandWidth = true;
            chipLayout.childForceExpandHeight = true;
            foreach (ResourceType resource in ChipResources)
            {
                chips.Add(new Chip(row, resource.ToString(), Icons.For(resource), Theme.ResourceColor(resource), () => ShowResourceToast(resource)));
            }

            chips.Add(new Chip(row, "Colonists", Icon.Colonists, Theme.ResourceColor(ResourceType.Colonists), ShowPeopleToast));
            chips.Add(new Chip(row, "Happiness", Icon.Happiness, Theme.Coral, ShowPeopleToast));
        }

        private void ShowResourceToast(ResourceType resource)
        {
            ColonyEconomyModel model = economy.Model;
            double have = model.GetSupply(resource), need = model.GetDemand(resource);
            string text = need <= 0
                ? $"{resource}: making {FormatNumber(have)}/sec. Nothing uses it yet."
                : model.GetSatisfaction(resource) >= FullSatisfaction
                    ? $"{resource}: making {FormatNumber(have)}/sec, using {FormatNumber(need)}. Enough to spare!"
                    : $"{resource}: making {FormatNumber(have)}/sec but needs {FormatNumber(need)}. Build more!";
            shell.ShowToast(text, Icons.For(resource));
        }

        private void ShowPeopleToast()
        {
            ColonyEconomyModel model = economy.Model;
            shell.ShowToast($"{FormatNumber(model.Population)} colonists, {FormatNumber(model.CrewNeeded)} at work. " +
                        $"Happiness {model.Happiness * PercentScale:0}% gives x{model.IncomeMultiplier.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} income.",
                Icon.Happiness);
        }

        private void UpdateTopBar(ColonyEconomyModel model)
        {
            UpdateCredits(model);
            UpdateRate(model);
            UpdateCrystals(model);
            UpdateChips(model);
        }

        private void UpdateCredits(ColonyEconomyModel model)
        {
            double credits = model.Credits;
            UIKit.TrySetText(creditsText, FormatNumber(credits));
            if (shownCredits >= 0 && (credits < shownCredits - CreditsDropSlack || credits > shownCredits * CreditsJumpRatio + CreditsJumpSlack))
            {
                Juice.PlayPop(creditsText.transform, credits < shownCredits ? CreditsDropPop : CreditsGainPop);
                Juice.PlayPop(creditsIcon, CreditsIconPop);
            }

            shownCredits = credits;
        }

        private void UpdateRate(ColonyEconomyModel model)
        {
            string rate = $"+{FormatNumber(model.BoostedCreditsPerSecond)} credits / sec";
            if (model.IsSunny)
            {
                rate += $"   <color={Theme.Tag(Theme.Sun)}>Sunny x{model.EarningsMultiplier:0.#} · {FormatDuration(System.TimeSpan.FromSeconds(model.SunnySecondsLeft))}</color>";
            }

            UIKit.TrySetText(rateText, rate);
        }

        private void UpdateCrystals(ColonyEconomyModel model)
        {
            if (model.Crystals != shownCrystals)
            {
                if (shownCrystals >= 0)
                {
                    Juice.PlayPop(crystalsPill, CrystalsPop);
                    if (model.Crystals > shownCrystals)
                    {
                        shell.ShowFloatingText(crystalsPill.position, $"+{model.Crystals - shownCrystals}", Theme.Sky);
                    }
                }

                shownCrystals = model.Crystals;
                UIKit.TrySetText(crystalsText, model.Crystals.ToString());
            }
        }

        private void UpdateChips(ColonyEconomyModel model)
        {
            for (int i = 0; i < ChipResources.Length; i++)
            {
                ResourceType resource = ChipResources[i];
                double need = model.GetDemand(resource);
                chips[i].Show(FormatNumber(model.GetSupply(resource)), need <= 0 ? (bool?)null : model.GetSatisfaction(resource) >= FullSatisfaction);
            }

            chips[ColonistsChipIndex].Show(FormatNumber(System.Math.Floor(model.Population + PopulationRoundingSlack)), model.CrewNeeded > 0 ? model.CrewNeeded <= model.Population + CrewTolerance : (bool?)null);
            chips[HappinessChipIndex].Show($"{model.Happiness * PercentScale:0}%", model.Happiness >= HappyThreshold ? true : model.Happiness < UnhappyThreshold ? false : (bool?)null);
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
            private const float ChipRadius = 30f;
            private const float ChipBorderAlpha = 0.35f;
            private const int ChipIconSize = 46;
            private const int ChipIconOffsetX = 10;
            private const int ChipValueLeft = 60;
            private const int ChipValueVerticalInset = 6;
            private const int ChipValueRight = 12;
            private const int DotSize = 14;
            private const int DotInsetX = 14;
            private const int DotInsetY = 12;
            private const float ValuePop = 0.1f;
            private const float DotPopInSeconds = 0.3f;

            private readonly RectTransform chipRect;
            private readonly TextMeshProUGUI value;
            private readonly Image dot;
            private readonly RectTransform dotRect;
            private string last;
            private bool? lastOk;

            public Chip(RectTransform parent, string name, Icon icon, Color tint, System.Action onTap)
            {
                chipRect = UIKit.Child(parent, name);
                UIKit.Button(chipRect, null, 0, Theme.Card, onTap);
                chipRect.GetComponent<Image>().pixelsPerUnitMultiplier = UISprites.GetRadiusMultiplier(ChipRadius);
                UIKit.Border(chipRect, Theme.WithAlpha(tint, ChipBorderAlpha), ChipRadius);
                UIKit.IconImage(UIKit.Pinned(chipRect, "Icon", new Vector2(0, MiddleAnchor), new Vector2(ChipIconSize, ChipIconSize), new Vector2(ChipIconOffsetX, 0)), icon);
                value = UIKit.Label(UIKit.Anchored(chipRect, "Value", Vector2.zero, Vector2.one, ChipValueLeft, ChipValueVerticalInset, ChipValueRight, ChipValueVerticalInset), "0", Theme.Body, Theme.Cream,
                    TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                dotRect = UIKit.Pinned(chipRect, "Dot", new Vector2(1, 1), new Vector2(DotSize, DotSize), new Vector2(-DotInsetX, -DotInsetY));
                dot = UIKit.Dot(dotRect, Theme.Mint);
                chipRect.GetComponent<ButtonLook>().Refresh();
            }

            /*
            ┌─ Chip ──────────────────────────────────────────
            │  shows a value, with a mint, rose or no mark
            ├─ in ────────────────────────────────────────────
            │      text   string
            │      ok     bool?    true mint, false rose, null no mark
            */
            public void Show(string text, bool? ok)
            {
                if (UIKit.TrySetText(value, text) && last != null && text.Length != last.Length)
                {
                    Juice.PlayPop(value.transform, ValuePop);
                }

                last = text;
                if (ok != lastOk)
                {
                    lastOk = ok;
                    dotRect.gameObject.SetActive(ok.HasValue);
                    dot.color = ok == true ? Theme.Mint : Theme.Rose;
                    if (ok.HasValue)
                    {
                        Juice.PlayPopIn(dotRect, DotPopInSeconds);
                    }
                }
            }
        }

        // ─── goal banner ─────────────────────────────────────────────────

        private void BuildGoal()
        {
            RectTransform slot = shell.GetSlot("Goal");
            RectTransform card = UIKit.Fill(slot, "GoalBanner");
            UIKit.Card(card, Theme.Hex("#1b4a3f"), GoalCardRadius, Theme.WithAlpha(Theme.Mint, GoalBorderAlpha));
            RectTransform icon = UIKit.Pinned(card, "Icon", new Vector2(0, MiddleAnchor), new Vector2(GoalIconSize, GoalIconSize), new Vector2(GoalIconOffsetX, 0));
            goalIcon = UIKit.IconImage(icon, Icon.Star);
            goalText = UIKit.Label(UIKit.Anchored(card, "Text", Vector2.zero, Vector2.one, GoalTextLeft, GoalTextVerticalInset, GoalTextRight, GoalTextVerticalInset), "", Theme.Body, Theme.Cream,
                TextAlignmentOptions.MidlineLeft);
            goalText.fontStyle = FontStyles.Bold;
        }

        private void UpdateGoal(ColonyEconomyModel model)
        {
            if (Time.unscaledTime < nextGoalUpdate)
            {
                return;
            }

            nextGoalUpdate = Time.unscaledTime + GoalRefreshSeconds;
            bool celebrating = Time.unscaledTime < celebrationUntil;
            string goal = celebrating ? celebration : FormatGoal(ColonyGoals.GetNextGoal(model).Text);
            if (UIKit.TrySetText(goalText, goal))
            {
                Juice.PlayPop(goalIcon.transform, GoalIconPop);
                goalIcon.sprite = Icons.Get(celebrating ? Icon.Sparkle : Icon.Star);
            }
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  strips the "Goal: " prefix, capitalizing what follows
        ├─ example ───────────────────────────────────────
        │      "Goal: build a Dome."  →  "Build a Dome."
        */
        public static string FormatGoal(string goal)
        {
            if (string.IsNullOrEmpty(goal))
            {
                return "Your colony is humming along. Grow it as big as you like!";
            }

            return goal.StartsWith("Goal: ") ? char.ToUpperInvariant(goal[GoalPrefixLength]) + goal.Substring(GoalPrefixLength + 1) : goal;
        }

        private void ShowCelebration(string title, string message, Icon icon)
        {
            celebration = message;
            celebrationUntil = Time.unscaledTime + CelebrationSeconds;
            nextGoalUpdate = 0;
            shell.ShowCelebration(title, message, icon);
        }

        private void OnLevelReached(int level)
        {
            string name = watchedModel.GetLevel(level).displayName;
            ShowCelebration("Level up!", $"Your colony is now {ColonyGoals.GetArticle(name)} {name}!", Icon.Star);
        }

        private void OnProjectFinished(TerraformProjectDefinition project) =>
            ShowCelebration($"{project.displayName} is done!", FormatBonusLine(project), Icon.Planet);

        private void SetWatchedModel(ColonyEconomyModel model)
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
            RectTransform card = UIKit.Pinned(window, "Level", new Vector2(0, 0), new Vector2(LevelCardWidth, LevelCardHeight), new Vector2(0, 0));
            UIKit.Card(card, Theme.WithAlpha(Theme.NightDeep, OverlayCardAlpha), CardRadius, Theme.WithAlpha(Theme.Sun, OverlayBorderAlpha));
            levelName = UIKit.Label(UIKit.Anchored(card, "Name", new Vector2(0, 1), new Vector2(1, 1), LevelSideInset, -LevelNameBottomDepth, LevelSideInset, LevelNameTopDepth), "", Theme.Heading,
                Theme.Sun, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            levelNext = UIKit.Label(UIKit.Anchored(card, "Next", new Vector2(0, 0), new Vector2(1, 0), LevelSideInset, LevelNextBottom, LevelSideInset, -LevelNextTop), "", Theme.Small,
                Theme.SoftText, TextAlignmentOptions.MidlineLeft, wrap: false);
            RectTransform bar = UIKit.Anchored(card, "Bar", new Vector2(0, 0), new Vector2(1, 0), LevelSideInset, LevelBarBottom, LevelSideInset, -LevelBarTop);
            levelBar = UIKit.Bar(bar, Theme.Sun, null, BarRadius);
        }

        private void UpdateLevel(ColonyEconomyModel model)
        {
            UIKit.TrySetText(levelName, model.LevelName);
            ColonyLevelDefinition next = model.NextLevel;
            if (next == null)
            {
                UIKit.TrySetText(levelNext, "All grown up! The biggest colony there is.");
                levelBar.Value = 1;
                return;
            }

            List<string> needs = new List<string>();
            float fraction = 1f;
            if (next.population > 0)
            {
                needs.Add(FormatNeed(model.HasPopulationForNextLevel, $"{FormatNumber(System.Math.Floor(model.Population + PopulationRoundingSlack))}/{FormatNumber(next.population)} colonists"));
                fraction = Mathf.Min(fraction, (float)(model.Population / next.population));
            }

            if (next.happiness > 0)
            {
                needs.Add(FormatNeed(model.HasHappinessForNextLevel, $"{next.happiness * PercentScale:0}% happy"));
                fraction = Mathf.Min(fraction, (float)(model.Happiness / next.happiness));
            }

            foreach (TerraformProjectDefinition project in model.ProjectsNeededForNextLevel)
            {
                needs.Add(FormatNeed(false, project.displayName));
            }

            UIKit.TrySetText(levelNext, $"Next: {next.displayName}  {string.Join("  ", needs)}");
            levelBar.Value = fraction;
        }

        // check:allow one-thing met only picks the tag colour, never the text
        private static string FormatNeed(bool met, string text) =>
            $"<color={Theme.Tag(met ? Theme.Mint : Theme.Cream)}>{text}</color>";

        // ─── terraforming ────────────────────────────────────────────────

        private void BuildProject()
        {
            RectTransform slot = shell.GetSlot("Project");
            projectCard = UIKit.Child(slot.parent, "ProjectCard", ProjectCardHeight);
            projectCard.SetSiblingIndex(slot.GetSiblingIndex());
            Object.Destroy(slot.gameObject);
            UIKit.Card(projectCard, Theme.Card, CardRadius, Theme.WithAlpha(Theme.Mint, ProjectBorderAlpha));
            RectTransform tile = UIKit.Pinned(projectCard, "Tile", new Vector2(0, MiddleAnchor), new Vector2(ProjectTileSize, ProjectTileSize), new Vector2(ProjectTileOffsetX, 0));
            projectIcon = UIKit.IconTile(tile, Icon.Planet, Theme.Mint, ProjectIconRadius, ProjectIconInset);
            projectTitle = UIKit.Label(UIKit.Anchored(projectCard, "Title", new Vector2(0, 1), new Vector2(1, 1), ProjectTextLeft, -ProjectTitleBottomDepth, ProjectTextRightBesideButton, ProjectTitleTopDepth), "",
                Theme.Body, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            projectStatus = UIKit.Label(UIKit.Anchored(projectCard, "Status", new Vector2(0, 0), new Vector2(1, 0), ProjectTextLeft, ProjectStatusBottom, ProjectTextRightBesideButton, -ProjectStatusTop), "",
                Theme.Small, Theme.SoftText, TextAlignmentOptions.MidlineLeft);
            projectBar = UIKit.Bar(UIKit.Anchored(projectCard, "Bar", new Vector2(0, 0), new Vector2(1, 0), ProjectTextLeft, ProjectBarBottom, ProjectRightInset, -ProjectBarTop), Theme.Mint, null, BarRadius);
            RectTransform button = UIKit.Pinned(projectCard, "Start", new Vector2(1, MiddleAnchor), new Vector2(StartButtonWidth, StartButtonHeight), new Vector2(-StartButtonInset, 0));
            projectButton = UIKit.Primary(button, "Start", StartProject, Theme.Body);
            projectButton.GetComponent<PressBounce>().OnRefused = () =>
                shell.ShowToast(economy.Model.IsProjectAvailable ? "Not enough credits to start yet." : "Grow your colony to start this one.", Icon.Planet);
        }

        private void StartProject()
        {
            if (economy.TryStartProject())
            {
                Juice.PlayPop(projectCard, ProjectStartPop);
                shell.ShowFloatingText(projectButton.transform.position, "Terraforming!", Theme.Mint, Theme.Body);
            }
        }

        private void UpdateProject(ColonyEconomyModel model)
        {
            bool show = model.ProjectCount > 0;
            if (projectCard.gameObject.activeSelf != show)
            {
                projectCard.gameObject.SetActive(show);
            }

            if (!show)
            {
                return;
            }

            TerraformProjectDefinition project = model.CurrentProject;
            if (project == null)
            {
                UIKit.TrySetText(projectTitle, "Terraforming complete!");
                UIKit.TrySetText(projectStatus, "The planet is alive. Every project is done.");
                projectBar.Value = 1;
                projectButton.gameObject.SetActive(false);
                return;
            }

            bool running = model.IsProjectRunning;
            projectBar.gameObject.SetActive(running);
            projectButton.gameObject.SetActive(!running);
            // Without the button the text can use the card's full width.
            float right = running ? -ProjectRightInset : -ProjectTextRightBesideButton;
            projectTitle.rectTransform.offsetMax = new Vector2(right, projectTitle.rectTransform.offsetMax.y);
            projectStatus.rectTransform.offsetMax = new Vector2(right, projectStatus.rectTransform.offsetMax.y);
            if (running)
            {
                int percent = (int)System.Math.Floor(model.ProjectFraction * PercentScale);
                UIKit.TrySetText(projectTitle, $"{project.displayName}  <color={Theme.Tag(Theme.Mint)}>{percent}%</color>");
                double rate = model.ProjectRate;
                UIKit.TrySetText(projectStatus, rate <= 0
                    ? $"Waiting for spare {FormatFeedNames(project)}. Build more than you use."
                    : $"Spare {FormatFeedNames(project)} +{FormatNumber(rate)}/sec · about {FormatDuration(System.TimeSpan.FromSeconds(model.ProjectSecondsLeft))} left");
                projectBar.Value = (float)model.ProjectFraction;
                return;
            }

            UIKit.TrySetText(projectTitle, $"Terraform: {project.displayName}");
            if (model.Level < project.requiredLevel)
            {
                UIKit.TrySetText(projectStatus, $"Opens at {model.GetLevel(project.requiredLevel).displayName}");
                projectButton.interactable = false;
                UIKit.SetLabel(projectButton, "Locked");
            }
            else
            {
                string bonus = FormatBonusLine(project);
                UIKit.TrySetText(projectStatus, string.IsNullOrEmpty(bonus) ? $"Fed by spare {FormatFeedNames(project)}" : bonus);
                projectButton.interactable = model.CanStartProject;
                UIKit.SetLabel(projectButton, $"Start  {FormatNumber(project.startCost)}");
            }
        }

        // ─── building list ───────────────────────────────────────────────

        private void BuildRows()
        {
            if (shell == null || economy.Model == null)
            {
                return;
            }

            RectTransform list = shell.GetSlot("List");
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

            RectTransform more = UIKit.Child(list, "MoreToDiscover", MoreToDiscoverHeight);
            moreToDiscover = UIKit.Label(UIKit.Fill(more, "Text"), "", Theme.Small, Theme.FaintText, TextAlignmentOptions.Center);
            builtFor = economy.Model.BuildingCount;
        }

        // Only the next locked building shows (as a mystery card); the rest are counted.
        private void UpdateRows(ColonyEconomyModel model)
        {
            if (builtFor != model.BuildingCount)
            {
                BuildRows();
            }

            bool shownLocked = false;
            int hidden = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                // Another planet's signature building never shows here.
                if (!model.IsAvailableHere(i))
                {
                    if (rows[i].gameObject.activeSelf)
                    {
                        rows[i].gameObject.SetActive(false);
                    }

                    continue;
                }

                bool unlocked = model.IsUnlocked(i);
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
                        Juice.PlayPopIn(rows[i].transform);
                    }
                }
            }

            UIKit.TrySetText(moreToDiscover, hidden > 0 ? $"+{hidden} more buildings to discover" : "You've found every building!");
        }

        // ─── welcome back ────────────────────────────────────────────────

        private RectTransform welcomeBack;

        private void OnResumed()
        {
            ShowWelcomeBack();
        }

        private void ShowWelcomeBack()
        {
            // Only after at least a minute away, so a quick restart doesn't show "away 0s".
            bool earnedWhileAway = economy.LastOfflineEarnings >= 1 && economy.LastOfflineDuration.TotalSeconds >= MinAwaySeconds;
            if (!earnedWhileAway)
            {
                return;
            }

            // Coming back twice before collecting shows only the latest amount.
            shell.ClosePopup(welcomeBack);
            (RectTransform root, RectTransform card) = shell.OpenPopup("WelcomeBack", WelcomePopupWidth);
            welcomeBack = root;
            RectTransform icon = UIKit.Child(card, "Icon", WelcomeCoinSize);
            UIKit.IconImage(UIKit.Box(icon, "Coin", new Vector2(WelcomeCoinSize, WelcomeCoinSize), Vector2.zero), Icon.Credits);
            UIKit.Label(UIKit.Child(card, "Title", WelcomeTitleHeight), "Welcome back!", Theme.Title, Theme.Cream, TextAlignmentOptions.Center, heading: true);
            UIKit.Label(UIKit.Child(card, "Away", WelcomeAwayHeight), $"You were away {FormatDuration(economy.LastOfflineDuration)}. Your colony kept busy:",
                Theme.Body, Theme.SoftText, TextAlignmentOptions.Center);
            UIKit.Label(UIKit.Child(card, "Earned", WelcomeEarnedHeight), $"+{FormatNumber(economy.LastOfflineEarnings)} credits", Theme.Display, Theme.Sun,
                TextAlignmentOptions.Center, heading: true);
            RectTransform buttonRow = UIKit.Child(card, "Buttons", Theme.ButtonHeight);
            RectTransform collect = UIKit.Box(buttonRow, "Collect", new Vector2(CollectButtonWidth, Theme.ButtonHeight), Vector2.zero);
            UIKit.Primary(collect, "Collect", () =>
            {
                shell.ShowFloatingText(collect.position, $"+{FormatNumber(economy.LastOfflineEarnings)}", Theme.Sun, Theme.Title);
                Juice.PlayPop(creditsText.transform, CollectPop);
                shell.ClosePopup(root);
            });
        }

        // ─── every frame ─────────────────────────────────────────────────

        private void Update()
        {
            ColonyEconomyModel model = economy.Model;
            if (model == null || shell == null)
            {
                return;
            }

            SetWatchedModel(model);
            UpdateTopBar(model);
            UpdateGoal(model);
            UpdateLevel(model);
            UpdatePlanet(model);
            UpdateProject(model);
            UpdateRows(model);
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  writes credits with Crystals beside them
        ├─ example ───────────────────────────────────────
        │      1234, 14  →  "Credits: 1.23K   <color=#7359D9>Crystals: 14</color>"
        */
        public static string FormatCreditsLine(ColonyEconomyModel model) =>
            $"Credits: {FormatNumber(model.Credits)}   <color=#7359D9>Crystals: {model.Crystals}</color>";

        public static string FormatProductionLine(ColonyEconomyModel model)
        {
            string line = $"+{FormatNumber(model.BoostedCreditsPerSecond)} credits / sec";
            return model.IsSunny
                ? $"{line}   <color=#C77700>Sunny Spell x{model.EarningsMultiplier:0.#}, {FormatDuration(System.TimeSpan.FromSeconds(model.SunnySecondsLeft))} left</color>"
                : line;
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  writes the current project's status line
        ├─ example ───────────────────────────────────────
        │      Fresh Air at 42%  →  "Fresh Air 42%: spare Sunlight +18/sec, about 3m left"
        */
        public static string FormatProjectLine(ColonyEconomyModel model)
        {
            TerraformProjectDefinition project = model.CurrentProject;
            if (project == null)
            {
                return model.ProjectCount > 0 ? "Terraforming complete! The planet is alive." : "";
            }

            string feeds = FormatFeedNames(project);
            if (!model.IsProjectRunning)
            {
                if (model.Level < project.requiredLevel)
                {
                    return $"Next project: {project.displayName}. Reach {model.GetLevel(project.requiredLevel).displayName} to start it.";
                }

                return $"Next project: {project.displayName}. Spare {feeds} will feed it. {FormatBonusLine(project)}";
            }

            int percent = (int)System.Math.Floor(model.ProjectFraction * PercentScale);
            double rate = model.ProjectRate;
            if (rate <= 0)
            {
                return $"<b>{project.displayName} {percent}%</b>: waiting for spare {feeds}. Build more than your colony uses.";
            }

            return $"<b>{project.displayName} {percent}%</b>: spare {feeds} +{FormatNumber(rate)}/sec, about {FormatDuration(System.TimeSpan.FromSeconds(model.ProjectSecondsLeft))} left";
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  says what a finished project gives
        ├─ example ───────────────────────────────────────
        │      happinessCapBonus 0.2  →  "Happiness can go 20% higher."
        */
        public static string FormatBonusLine(TerraformProjectDefinition project)
        {
            List<string> parts = new System.Collections.Generic.List<string>();
            if (project.happinessCapBonus > 0)
            {
                parts.Add($"Happiness can go {project.happinessCapBonus * PercentScale:0}% higher");
            }

            if (project.outputBonus != null && project.outputBonus.Count > 0)
            {
                bool same = project.outputBonus.TrueForAll(b => System.Math.Abs(b.amount - project.outputBonus[0].amount) < SameBonusTolerance);
                if (same && project.outputBonus.Count > MaxBonusesListedSeparately)
                {
                    parts.Add($"everything grows {project.outputBonus[0].amount * PercentScale:0}% faster");
                }
                else
                {
                    foreach (ResourceAmount bonus in project.outputBonus)
                    {
                        parts.Add($"+{bonus.amount * PercentScale:0}% {bonus.resource}");
                    }
                }
            }

            if (project.creditsBonus > 0)
            {
                parts.Add($"+{project.creditsBonus * PercentScale:0}% credits");
            }

            if (parts.Count == 0)
            {
                return "";
            }

            string text = string.Join(", ", parts) + ".";
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static string FormatFeedNames(TerraformProjectDefinition project)
        {
            List<string> names = new System.Collections.Generic.List<string>();
            foreach (ResourceAmount feed in project.feeds)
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
        public static string FormatResourceLine(ColonyEconomyModel model)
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

                string color = model.GetSatisfaction(resource) >= FullSatisfaction ? "#1E8A3E" : "#C62828";
                parts.Add($"<color={color}>{resource} {FormatNumber(have)}/{FormatNumber(need)}</color>");
            }

            return string.Join("   ", parts);
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  writes the level line with the next level's coloured needs
        ├─ example ───────────────────────────────────────
        │      Outpost, 34 colonists  →  "Outpost   Next: Village needs 60 colonists (34), 60% Happiness"
        */
        public static string FormatLevelLine(ColonyEconomyModel model)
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
                needs.Add($"<color={color}>{FormatNumber(next.population)} colonists ({FormatNumber(System.Math.Floor(model.Population + PopulationRoundingSlack))})</color>");
            }

            if (next.happiness > 0)
            {
                string color = model.HasHappinessForNextLevel ? Green : Red;
                needs.Add($"<color={color}>{next.happiness * PercentScale:0}% Happiness</color>");
            }

            foreach (TerraformProjectDefinition project in model.ProjectsNeededForNextLevel)
            {
                needs.Add($"<color={Red}>{project.displayName}</color>");
            }

            return $"{line}   Next: {next.displayName} needs {string.Join(", ", needs)}";
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  writes the colour-coded population line
        ├─ example ───────────────────────────────────────
        │      24 colonists, 12 crew, 72%  →  "Population 24 (12 at work)   Happiness 72% (x1.22 income)"
        */
        public static string FormatPopulationLine(ColonyEconomyModel model)
        {
            double population = model.Population;
            double crew = model.CrewNeeded;
            string people = $"Population {FormatNumber(population)}";
            if (crew > 0)
            {
                string crewColor = crew > population + CrewTolerance ? "#C62828" : "#444444";
                people += $" <color={crewColor}>({FormatNumber(crew)} at work)</color>";
            }

            double happiness = model.Happiness;
            string color = happiness >= HappyThreshold ? "#1E8A3E" : happiness >= UnhappyThreshold ? "#B26A00" : "#C62828";
            string mood = $"<color={color}>Happiness {happiness * PercentScale:0}% (x{model.IncomeMultiplier.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} income)</color>";
            return $"{people}   {mood}";
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  builds the welcome back popup's text
        ├─ example ───────────────────────────────────────
        │      7500, 2 h 5 m  →  "Welcome back!\nYou were away 2h 5m\nand earned 7.50K credits."
        */
        public static string FormatWelcomeBackMessage(double earned, System.TimeSpan away)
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
            if (value < SuffixStep)
            {
                // Show whole numbers only; nobody needs "12.374 credits".
                return System.Math.Floor(value).ToString("0");
            }

            int tier = 0;
            while (value >= SuffixStep && tier < Suffixes.Length - 1)
            {
                value /= SuffixStep;
                tier++;
            }

            // Fewer decimals as the number gets longer: 1.23K, 12.3K, 123K.
            // Round down, so 999,999 shows as 999K rather than "1000K".
            int decimals = value < TwoDecimalsBelow ? TwoDecimals : value < OneDecimalBelow ? 1 : 0;
            double factor = System.Math.Pow(DecimalBase, decimals);
            value = System.Math.Floor(value * factor + RoundingNudge) / factor;
            string format = decimals == TwoDecimals ? "0.00" : decimals == 1 ? "0.0" : "0";
            return value.ToString(format, System.Globalization.CultureInfo.InvariantCulture) + Suffixes[tier];
        }
    }
}
