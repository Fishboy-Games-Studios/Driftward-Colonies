/*
╔═ ColonyHUD.cs ════════════════════════════════════════════════════════════════════════
║  ui · hud
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Canvas  →  MoneyLoopTest scene
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ ColonyHUD ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  shows credits, resources, level, goal line and the building list
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy                  ColonyEconomy     the Colony object
    ┃      creditsText              TextMeshProUGUI
    ┃      productionText           TextMeshProUGUI
    ┃      resourceText             TextMeshProUGUI   made / needed per resource
    ┃      levelText                TextMeshProUGUI
    ┃      populationText           TextMeshProUGUI
    ┃      goalText                 TextMeshProUGUI
    ┃      rowTemplate              BuildingRow       hidden, copied per building
    ┃      rowContainer             Transform         usually a Vertical Layout Group
    ┃      welcomeBackPanel         GameObject        optional, hidden at start
    ┃      welcomeBackText          TextMeshProUGUI   optional
    ┃      welcomeBackCloseButton   Button            optional
    ┃      Suffixes                 string[]          "", K, M, B … Dc
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ResourceLine(ColonyEconomyModel)       →  string
    ┃      LevelLine(ColonyEconomyModel)          →  string
    ┃      PopulationLine(ColonyEconomyModel)     →  string
    ┃      WelcomeBackMessage(double, TimeSpan)   →  string
    ┃      FormatDuration(TimeSpan)               →  string
    ┃      FormatNumber(double)                   →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Canvas in the scene   lives for the scene
    */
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
                creditsText.text = $"Credits: {FormatNumber(economy.Credits)}";
            }

            if (productionText != null)
            {
                productionText.text = $"+{FormatNumber(economy.CreditsPerSecond)} credits / sec";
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

            if (goalText != null && economy.Model != null)
            {
                string goal = ColonyGoals.Next(economy.Model).Text;
                if (goalText.text != goal)
                {
                    goalText.text = goal;
                }
            }
        }

        /*
        ┌─ ColonyHUD ─────────────────────────────────────
        │  writes made / needed per resource, coloured green, red or grey
        ├─ example ───────────────────────────────────────
        │      Sunlight 12 of 8, Water 3 of 6  →  "Sunlight 12/8   Water 3/6"
        */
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
