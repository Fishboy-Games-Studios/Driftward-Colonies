/*
╔═ BuildingRow.cs ══════════════════════════════════════════════════════════════════════
║  ui · building list
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyHUD  →  one row per building
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ BuildingRow ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  shows one building's flows, speed, bonus progress and Buy button
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      nameText          TextMeshProUGUI   "???" while locked
    ┃      descriptionText   TextMeshProUGUI
    ┃      outputText        TextMeshProUGUI
    ┃      neededByText      TextMeshProUGUI
    ┃      milestoneText     TextMeshProUGUI
    ┃      milestoneBar      GameObject        hidden while locked
    ┃      milestoneFill     RectTransform     stretched 0 to full width
    ┃      buyButton         Button
    ┃      buyButtonText     TextMeshProUGUI   the price
    ┃      economy           ColonyEconomy     set by Bind
    ┃      index             int               -1 until bound
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Bind(ColonyEconomy, int)                →  void
    ┃      FlowLine(BuildingDefinition)            →  string
    ┃      NeededByLine(ColonyEconomyModel, int)   →  string
    ┃      LockedLine(ColonyEconomyModel, int)     →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyHUD.BuildRows   copied from a template row, one per building
    */
    public class BuildingRow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private TextMeshProUGUI outputText;
        [Tooltip("Which buildings need what this one makes, for example \"Needed by: Ice Extractor, Hydroponics Farm\".")]
        [SerializeField] private TextMeshProUGUI neededByText;
        [SerializeField] private TextMeshProUGUI milestoneText;
        [Tooltip("The bar's background, hidden while the building is locked.")]
        [SerializeField] private GameObject milestoneBar;
        [Tooltip("The coloured bar inside the progress bar. It is stretched from 0 to full width to show progress to the next bonus.")]
        [SerializeField] private RectTransform milestoneFill;
        [SerializeField] private Button buyButton;
        [SerializeField] private TextMeshProUGUI buyButtonText;

        private ColonyEconomy economy;
        private int index = -1;

        public void Bind(ColonyEconomy colony, int buildingIndex)
        {
            economy = colony;
            index = buildingIndex;
            Refresh();
        }

        private void OnEnable()
        {
            if (buyButton != null)
            {
                buyButton.onClick.AddListener(OnBuyClicked);
            }
        }

        private void OnDisable()
        {
            if (buyButton != null)
            {
                buyButton.onClick.RemoveListener(OnBuyClicked);
            }
        }

        private void Update() => Refresh();

        private void Refresh()
        {
            if (economy == null || economy.Model == null || index < 0)
            {
                return;
            }

            ColonyEconomyModel model = economy.Model;
            if (model.IsUnlocked(index))
            {
                ShowUnlocked(model);
            }
            else
            {
                ShowLocked(model);
            }
        }

        private void ShowUnlocked(ColonyEconomyModel model)
        {
            BuildingDefinition building = model.GetDefinition(index);
            int owned = model.GetOwned(index);

            SetText(nameText, $"{building.displayName}  x{owned}");
            SetText(descriptionText, FlowLine(building));

            // Efficiency: how fast it runs, limited by its scarcest input.
            double efficiency = model.GetEfficiency(index);
            string effColor = efficiency >= 0.999 ? "#1E8A3E" : "#C62828";
            double multiplier = model.GetMultiplier(index);
            string status = owned > 0 ? $"<color={effColor}>Running at {efficiency * 100:0}%</color>" : building.description;
            if (owned > 0 && multiplier > 1)
            {
                status += $"   x{multiplier:0} bonus";
            }

            if (owned > 0 && building.creditsPerSecond > 0)
            {
                status += $"   +{ColonyHUD.FormatNumber(model.GetCreditsPerSecond(index))}/sec";
            }

            SetText(outputText, status);
            SetText(neededByText, NeededByLine(model, index));

            int next = model.GetNextMilestone(index);
            SetText(milestoneText, !model.IsPurchasable(index) ? "" :
                next > 0 ? $"Next bonus at {next}  (x2 output)" : "All bonuses earned");

            if (buyButton != null)
            {
                // The Colony HQ can't be bought, so it has no button.
                buyButton.gameObject.SetActive(model.IsPurchasable(index));
            }

            if (!model.IsPurchasable(index))
            {
                if (milestoneBar != null)
                {
                    milestoneBar.SetActive(false);
                }

                return;
            }

            if (milestoneBar != null)
            {
                milestoneBar.SetActive(true);
            }

            if (milestoneFill != null)
            {
                // The bar's right edge sits at this fraction of the full width.
                milestoneFill.anchorMax = new Vector2(model.GetMilestoneProgress(index), 1f);
            }

            SetText(buyButtonText, $"Buy\n{ColonyHUD.FormatNumber(model.GetCost(index))}");
            if (buyButton != null)
            {
                // Grey the button out when the player can't afford it.
                buyButton.interactable = model.CanAfford(index);
            }
        }

        /*
        ┌─ BuildingRow ───────────────────────────────────
        │  describes what one of a building uses and makes
        ├─ example ───────────────────────────────────────
        │      Hydroponics Farm  →  "Uses 2 Sunlight, 2 Water  ->  Makes 3 Harvest /sec each"
        */
        public static string FlowLine(BuildingDefinition building)
        {
            string uses = Amounts(building.uses);
            string makes = Amounts(building.makes);
            if (building.creditsPerSecond > 0)
            {
                string credits = $"{ColonyHUD.FormatNumber(building.creditsPerSecond)} credits";
                makes = string.IsNullOrEmpty(makes) ? credits : $"{makes}, {credits}";
            }

            string result = string.IsNullOrEmpty(makes) ? "" : $"Makes {makes} /sec";
            if (building.cheers > 0)
            {
                string cheers = $"Cheers up {ColonyHUD.FormatNumber(building.cheers)} colonists";
                result = result.Length == 0 ? cheers : $"{result}, cheers up {ColonyHUD.FormatNumber(building.cheers)} colonists";
            }

            result += " each";
            return string.IsNullOrEmpty(uses) ? result : $"Uses {uses}  ->  {result}";
        }

        /*
        ┌─ BuildingRow ───────────────────────────────────
        │  lists which buildings use this one's output; locked ones only counted
        ├─ example ───────────────────────────────────────
        │      Sun Catcher  →  "Needed by: Ice Extractor, Hydroponics Farm +3 more"
        */
        public static string NeededByLine(ColonyEconomyModel model, int index)
        {
            BuildingDefinition building = model.GetDefinition(index);
            var shown = new System.Collections.Generic.List<string>();
            int hidden = 0;
            // Credit earners start with "Earns credits.", so they list one name fewer to fit the row.
            int maxShown = building.creditsPerSecond > 0 ? 2 : 3;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (i == index || !Uses(model.GetDefinition(i), building.makes))
                {
                    continue;
                }

                if (model.IsUnlocked(i) && shown.Count < maxShown)
                {
                    shown.Add(model.GetDefinition(i).displayName);
                }
                else
                {
                    hidden++;
                }
            }

            string neededBy = "";
            if (shown.Count > 0)
            {
                neededBy = "Needed by: " + string.Join(", ", shown) + (hidden > 0 ? $" +{hidden} more" : "");
            }
            else if (hidden > 0)
            {
                neededBy = hidden == 1 ? "Needed by a building you haven't unlocked yet" : $"Needed by {hidden} buildings you haven't unlocked yet";
            }

            if (building.cheers > 0 && neededBy.Length == 0)
            {
                return "Raises Happiness, so colonists earn more";
            }

            if (building.creditsPerSecond <= 0)
            {
                return neededBy;
            }

            return neededBy.Length == 0 ? "Earns credits for the colony" : $"Earns credits. {neededBy}";
        }

        // True when the building uses any of the given resources.
        private static bool Uses(BuildingDefinition building, System.Collections.Generic.List<ResourceAmount> resources)
        {
            if (resources == null || building.uses == null)
            {
                return false;
            }

            foreach (ResourceAmount made in resources)
            {
                if (made.amount > 0 && ColonyGoals.AmountOf(building.uses, made.resource) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static string Amounts(System.Collections.Generic.List<ResourceAmount> list)
        {
            if (list == null || list.Count == 0)
            {
                return "";
            }

            var parts = new System.Collections.Generic.List<string>();
            foreach (ResourceAmount a in list)
            {
                parts.Add($"{ColonyHUD.FormatNumber(a.amount)} {a.resource}");
            }

            return string.Join(", ", parts);
        }

        private void ShowLocked(ColonyEconomyModel model)
        {
            SetText(nameText, "???");
            SetText(descriptionText, LockedLine(model, index));
            SetText(outputText, "");
            SetText(neededByText, "");
            SetText(milestoneText, "");
            if (milestoneBar != null)
            {
                milestoneBar.SetActive(false);
            }

            SetText(buyButtonText, "Locked");
            if (buyButton != null)
            {
                buyButton.interactable = false;
            }
        }

        /*
        ┌─ BuildingRow ───────────────────────────────────
        │  says what unlocks a locked building
        ├─ example ───────────────────────────────────────
        │      needs Village  →  "Reach Village to unlock"; else  →  "Own 3 Sun Catchers to unlock"
        */
        public static string LockedLine(ColonyEconomyModel model, int index)
        {
            if (model.IsWaitingForLevel(index))
            {
                return $"Reach {model.GetLevel(model.GetDefinition(index).requiredLevel).displayName} to unlock";
            }

            int previousIndex = model.PreviousPurchasable(index);
            string previous = previousIndex >= 0 ? model.GetDefinition(previousIndex).displayName : "";
            int needed = model.UnlockAtPreviousCount;
            return $"Own {needed} {(needed == 1 ? previous : ColonyGoals.Plural(previous, needed))} to unlock";
        }

        private static void SetText(TextMeshProUGUI field, string value)
        {
            if (field != null && field.text != value)
            {
                field.text = value;
            }
        }

        private void OnBuyClicked()
        {
            if (economy != null)
            {
                economy.TryBuyBuilding(index);
            }
        }
    }
}
