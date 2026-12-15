using Driftward.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /// <summary>
    /// The on-screen display for the colony: shows credits, production per
    /// second and the next upgrade's price, and has a button to buy it.
    ///
    /// Put this on the Canvas, then drag the Colony object, the three text
    /// fields and the button into its slots in the Inspector.
    /// </summary>
    public class ColonyHUD : MonoBehaviour
    {
        // These are the "slots" you fill in the Inspector by dragging objects in.
        [SerializeField] private ColonyEconomy economy;
        [SerializeField] private TextMeshProUGUI creditsText;
        [SerializeField] private TextMeshProUGUI productionText;
        [SerializeField] private TextMeshProUGUI upgradeCostText;
        [SerializeField] private Button upgradeButton;

        [Header("Welcome back popup (optional)")]
        [Tooltip("The popup panel. Hidden at start; shown if the colony earned credits while the game was closed.")]
        [SerializeField] private GameObject welcomeBackPanel;
        [SerializeField] private TextMeshProUGUI welcomeBackText;
        [SerializeField] private Button welcomeBackCloseButton;

        // Short names for big numbers: K = thousand, M = million, and so on.
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };

        // OnEnable runs when this object switches on. We tell the button to
        // call OnUpgradeClicked whenever it is tapped.
        private void OnEnable()
        {
            if (upgradeButton != null)
            {
                upgradeButton.onClick.AddListener(OnUpgradeClicked);
            }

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
            if (welcomeBackPanel == null)
            {
                return;
            }

            bool earnedWhileAway = economy != null && economy.LastOfflineEarnings >= 1;
            welcomeBackPanel.SetActive(earnedWhileAway);
            if (earnedWhileAway && welcomeBackText != null)
            {
                welcomeBackText.text = WelcomeBackMessage(economy.LastOfflineEarnings, economy.LastOfflineDuration);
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
            if (upgradeButton != null)
            {
                upgradeButton.onClick.RemoveListener(OnUpgradeClicked);
            }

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
                productionText.text = $"{FormatNumber(economy.ProductionPerSecond)} / sec";
            }

            if (upgradeCostText != null)
            {
                upgradeCostText.text = $"Upgrade (Lv {economy.UpgradeLevel + 1}): {FormatNumber(economy.UpgradeCost)}";
            }

            if (upgradeButton != null)
            {
                // Grey the button out when the player can't afford it.
                upgradeButton.interactable = economy.CanAffordUpgrade;
            }
        }

        private void OnUpgradeClicked()
        {
            if (economy != null)
            {
                economy.TryBuyUpgrade();
            }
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
