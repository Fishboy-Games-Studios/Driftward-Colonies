using Driftward.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /// <summary>
    /// The on-screen display for the colony: shows credits and production
    /// per second, the resource bar, a goal line suggesting the next step,
    /// and a list with one row per building to buy.
    ///
    /// Put this on the Canvas, then drag the Colony object, the two text
    /// fields, the row template and the list's container into its slots.
    /// </summary>
    public class ColonyHUD : MonoBehaviour
    {
        // These are the "slots" you fill in the Inspector by dragging objects in.
        [SerializeField] private ColonyEconomy economy;
        [SerializeField] private TextMeshProUGUI creditsText;
        [SerializeField] private TextMeshProUGUI productionText;
        [Tooltip("One line showing each resource as made / needed, green when there's enough, red when short.")]
        [SerializeField] private TextMeshProUGUI resourceText;
        [Tooltip("The colony level and what the next one needs.")]
        [SerializeField] private TextMeshProUGUI levelText;
        [Tooltip("Population and Happiness, for example \"Population 24 (12 at work)   Happiness 72%\".")]
        [SerializeField] private TextMeshProUGUI populationText;
        [Tooltip("One line suggesting the next step, for example \"Goal: build your first Cozy Home.\"")]
        [SerializeField] private TextMeshProUGUI goalText;

        [Header("Terraforming (optional)")]
        [Tooltip("One line about the current terraforming project.")]
        [SerializeField] private TextMeshProUGUI projectText;
        [Tooltip("Starts the next project. Hidden when there's nothing to start.")]
        [SerializeField] private Button projectButton;
        [SerializeField] private TextMeshProUGUI projectButtonText;

        [Tooltip("Seconds a \"level reached\" or \"project done\" message stays in the goal line.")]
        [SerializeField, Min(0f)] private float celebrationSeconds = 6f;

        [Header("Building list")]
        [Tooltip("A hidden example row. It is copied once for each building in the catalog.")]
        [SerializeField] private BuildingRow rowTemplate;
        [Tooltip("Where the copied rows go, usually an object with a Vertical Layout Group.")]
        [SerializeField] private Transform rowContainer;

        [Header("Welcome back popup (optional)")]
        [Tooltip("The popup panel. Hidden at start; shown if the colony earned credits while the game was closed.")]
        [SerializeField] private GameObject welcomeBackPanel;
        [SerializeField] private TextMeshProUGUI welcomeBackText;
        [SerializeField] private Button welcomeBackCloseButton;

        // Short names for big numbers: K = thousand, M = million, and so on.
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };

        // OnEnable runs when this object switches on. We tell the popup's
        // button to call HideWelcomeBack whenever it is tapped.
        private void OnEnable()
        {
            if (welcomeBackCloseButton != null)
            {
                welcomeBackCloseButton.onClick.AddListener(HideWelcomeBack);
            }

            if (projectButton != null)
            {
                projectButton.onClick.AddListener(StartProject);
            }
        }

        private void StartProject()
        {
            economy?.TryStartProject();
        }

        // A short message that replaces the goal line for a few seconds.
        private string celebration;
        private float celebrationUntil;
        private float nextGoalUpdate;
        private ColonyEconomyModel watchedModel;

        private void Celebrate(string message)
        {
            celebration = message;
            celebrationUntil = Time.unscaledTime + celebrationSeconds;
        }

        private void OnLevelReached(int level) =>
            Celebrate($"Your colony is now {ColonyGoals.Article(watchedModel.GetLevel(level).displayName)} {watchedModel.GetLevel(level).displayName}!");

        private void OnProjectFinished(TerraformProjectDefinition project) =>
            Celebrate($"{project.displayName} is done! {BonusLine(project)}");

        // Listens to the model's level and project events (once it exists).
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

        // Start runs once, just before the first frame, after every object's
        // Awake. By then ColonyEconomy has loaded the save and worked out the
        // offline earnings, so we know whether to show the popup.
        private void Start()
        {
            BuildRows();

            if (welcomeBackPanel == null)
            {
                return;
            }

            // Only after at least a minute away, so a quick restart doesn't show "away 0s".
            bool earnedWhileAway = economy != null && economy.LastOfflineEarnings >= 1 &&
                                   economy.LastOfflineDuration.TotalSeconds >= 60;
            welcomeBackPanel.SetActive(earnedWhileAway);
            if (earnedWhileAway && welcomeBackText != null)
            {
                welcomeBackText.text = WelcomeBackMessage(economy.LastOfflineEarnings, economy.LastOfflineDuration);
            }
        }

        // Makes one row per building by copying the template, so adding a
        // building to the catalog adds a row with no scene changes.
        private void BuildRows()
        {
            if (economy == null || economy.Model == null || rowTemplate == null)
            {
                return;
            }

            Transform parent = rowContainer != null ? rowContainer : rowTemplate.transform.parent;
            rowTemplate.gameObject.SetActive(false);
            for (int i = 0; i < economy.Model.BuildingCount; i++)
            {
                BuildingRow row = Instantiate(rowTemplate, parent);
                row.name = $"Row_{economy.Model.GetDefinition(i).id}";
                row.Bind(economy, i);
                row.gameObject.SetActive(true);
            }
        }

        private void HideWelcomeBack()
        {
            if (welcomeBackPanel != null)
            {
                welcomeBackPanel.SetActive(false);
            }
        }

        // OnDisable runs when it switches off; we undo what OnEnable did.
        private void OnDisable()
        {
            if (welcomeBackCloseButton != null)
            {
                welcomeBackCloseButton.onClick.RemoveListener(HideWelcomeBack);
            }

            if (projectButton != null)
            {
                projectButton.onClick.RemoveListener(StartProject);
            }

            Watch(null);
        }

        // Every frame, copy the latest numbers onto the screen.
        private void Update()
        {
            if (economy == null)
            {
                return;
            }

            if (creditsText != null)
            {
                creditsText.text = CreditsLine(economy.Model);
            }

            if (productionText != null)
            {
                productionText.text = ProductionLine(economy.Model);
            }

            if (resourceText != null && economy.Model != null)
            {
                string line = ResourceLine(economy.Model);
                if (resourceText.text != line)
                {
                    resourceText.text = line;
                }
            }

            if (levelText != null && economy.Model != null)
            {
                string line = LevelLine(economy.Model);
                if (levelText.text != line)
                {
                    levelText.text = line;
                }
            }

            if (populationText != null && economy.Model != null)
            {
                string line = PopulationLine(economy.Model);
                if (populationText.text != line)
                {
                    populationText.text = line;
                }
            }

            Watch(economy.Model);
            UpdateProject(economy.Model);

            // The goal line is worked out a few times a second, not every frame.
            if (goalText != null && economy.Model != null && Time.unscaledTime >= nextGoalUpdate)
            {
                nextGoalUpdate = Time.unscaledTime + 0.25f;
                string goal = Time.unscaledTime < celebrationUntil
                    ? $"<color=#B26A00>{celebration}</color>"
                    : ColonyGoals.Next(economy.Model).Text;
                if (goalText.text != goal)
                {
                    goalText.text = goal;
                }
            }
        }

        private void UpdateProject(ColonyEconomyModel model)
        {
            if (model == null)
            {
                return;
            }

            if (projectText != null)
            {
                string line = ProjectLine(model);
                if (projectText.text != line)
                {
                    projectText.text = line;
                }
            }

            if (projectButton != null)
            {
                bool show = model.IsProjectAvailable;
                if (projectButton.gameObject.activeSelf != show)
                {
                    projectButton.gameObject.SetActive(show);
                }

                if (show)
                {
                    projectButton.interactable = model.CanStartProject;
                    if (projectButtonText != null)
                    {
                        string label = $"Start\n{FormatNumber(model.CurrentProject.startCost)}";
                        if (projectButtonText.text != label)
                        {
                            projectButtonText.text = label;
                        }
                    }
                }
            }
        }

        /// <summary>Credits with Crystals beside them, for example "Credits: 1.2K   Crystals: 14".</summary>
        public static string CreditsLine(ColonyEconomyModel model) =>
            $"Credits: {FormatNumber(model.Credits)}   <color=#7359D9>Crystals: {model.Crystals}</color>";

        /// <summary>Credits per second, with the Sunny Spell when one is running.</summary>
        public static string ProductionLine(ColonyEconomyModel model)
        {
            string line = $"+{FormatNumber(model.BoostedCreditsPerSecond)} credits / sec";
            return model.IsSunny
                ? $"{line}   <color=#C77700>Sunny Spell x{model.EarningsMultiplier:0.#}, {FormatDuration(System.TimeSpan.FromSeconds(model.SunnySecondsLeft))} left</color>"
                : line;
        }

        /// <summary>
        /// The terraforming line, for example
        /// "Fresh Air 42%: spare Sunlight +18/sec, about 3m left".
        /// </summary>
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

        /// <summary>What a finished project gives, for example "Happiness can go 20% higher."</summary>
        public static string BonusLine(TerraformProjectDefinition p)
        {
            var parts = new System.Collections.Generic.List<string>();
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
            var names = new System.Collections.Generic.List<string>();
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

        /// <summary>
        /// The resource bar's text, for example "Sunlight 12/8   Water 3/6".
        /// Made / needed per second. Green when there's enough, red when
        /// short, grey when nothing uses it yet. Colonists have their own
        /// line (PopulationLine).
        /// </summary>
        public static string ResourceLine(ColonyEconomyModel model)
        {
            var parts = new System.Collections.Generic.List<string>();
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

        /// <summary>
        /// The colony level and what the next one needs, for example
        /// "Outpost   Next: Village needs 60 colonists (34), 60% Happiness".
        /// Each requirement is green when met and red when not.
        /// </summary>
        public static string LevelLine(ColonyEconomyModel model)
        {
            string line = $"<b>{model.LevelName}</b>";
            ColonyLevelDefinition next = model.NextLevel;
            if (next == null)
            {
                return line + "   Your colony is all grown up!";
            }

            var needs = new System.Collections.Generic.List<string>();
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

        /// <summary>
        /// Population and Happiness, for example
        /// "Population 24 (12 at work)   Happiness 72% (x1.22 income)".
        /// Happiness is green from 60%, amber from 40%, red below. The crew
        /// count turns red when there aren't enough colonists to go round.
        /// </summary>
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

        /// <summary>The popup's text, for example "Welcome back!\nYou were away 2h 5m\nand earned 7.50K credits."</summary>
        public static string WelcomeBackMessage(double earned, System.TimeSpan away)
        {
            return $"Welcome back!\nYou were away {FormatDuration(away)}\nand earned {FormatNumber(earned)} credits.";
        }

        /// <summary>Short, friendly time: "45s", "12m", "2h 5m", "8h".</summary>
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

        /// <summary>
        /// Turns a number into short text: 950 → "950", 1234 → "1.23K",
        /// 3400000 → "3.40M".
        /// </summary>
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
