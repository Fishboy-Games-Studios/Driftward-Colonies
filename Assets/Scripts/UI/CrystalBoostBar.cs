/*
╔═ CrystalBoostBar.cs ══════════════════════════════════════════════════════════════════
║  ui · crystal boosts
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MoneyLoopTest scene  →  above the building list
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ CrystalBoostBar ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds Sunny Spell and Time Skip buttons, greyed until affordable
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy   ColonyEconomy
    ┃      canvas    RectTransform   built here with UiKit
    ┃      shell     UiShell         fills the Colony tab's Boosts slot
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      FormatSunnyLabel(ColonyEconomyModel)  →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class CrystalBoostBar : MonoBehaviour
    {
        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas the game's UI is built on.")]
        [SerializeField] private RectTransform canvas;

        private UiShell shell;
        private Button sunny;
        private Button skip;
        private TextMeshProUGUI sunnyTitle;
        private TextMeshProUGUI sunnyCost;
        private TextMeshProUGUI skipTitle;
        private TextMeshProUGUI skipCost;

        private void Start()
        {
            if (canvas == null || economy == null)
            {
                enabled = false;
                return;
            }

            shell = UiShell.GetOrCreate(canvas);
            RectTransform slot = shell.GetSlot("Boosts");
            HorizontalLayoutGroup row = UiKit.Row(slot, Theme.Gap);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            sunny = BuildBoostButton(slot, "SunnySpellButton", Icon.Sunlight, Theme.Sun, BuySunny, out sunnyTitle, out sunnyCost);
            skip = BuildBoostButton(slot, "TimeSkipButton", Icon.Clock, Theme.Violet, BuySkip, out skipTitle, out skipCost);
            sunny.GetComponent<PressBounce>().OnRefused = () => ShowNotEnoughCrystals(economy.Model.Boosts.sunnySpellCost);
            skip.GetComponent<PressBounce>().OnRefused = () =>
            {
                if (economy.Model.CreditsPerSecond <= 0)
                {
                    shell.ShowToast("Build something that earns credits first.", Icon.Clock);
                }
                else
                {
                    ShowNotEnoughCrystals(economy.Model.Boosts.timeSkipCost);
                }
            };
        }

        private void ShowNotEnoughCrystals(int cost) =>
            shell.ShowToast($"Needs {cost} Crystals. You have {economy.Model.Crystals}. Play minigames to win more!", Icon.Crystal);

        private static Button BuildBoostButton(RectTransform parent, string name, Icon icon, Color color, System.Action onClick,
            out TextMeshProUGUI title, out TextMeshProUGUI cost)
        {
            RectTransform buttonRect = UiKit.Child(parent, name);
            Button button = UiKit.Button(buttonRect, null, 0, color, onClick);
            UiKit.IconImage(UiKit.Pinned(buttonRect, "Icon", new Vector2(0, 0.5f), new Vector2(68, 68), new Vector2(18, 0)), icon);
            title = UiKit.Label(UiKit.Anchored(buttonRect, "Title", new Vector2(0, 0.5f), Vector2.one, 98, 0, 16, 10), "", Theme.Body, Theme.NightDeep,
                TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            RectTransform costRow = UiKit.Anchored(buttonRect, "Cost", Vector2.zero, new Vector2(1, 0.5f), 98, 12, 16, 2);
            UiKit.IconImage(UiKit.Pinned(costRow, "Icon", new Vector2(0, 0.5f), new Vector2(32, 32), new Vector2(0, 0)), Icon.Crystal);
            cost = UiKit.Label(UiKit.Anchored(costRow, "Text", Vector2.zero, Vector2.one, 38, 0, 0, 0), "", Theme.Small, Theme.NightDeep,
                TextAlignmentOptions.MidlineLeft, wrap: false);
            button.GetComponent<ButtonLook>().Refresh();
            return button;
        }

        private void Update()
        {
            ColonyEconomyModel model = economy.Model;
            if (model == null || sunny == null)
            {
                return;
            }

            BoostSettings boosts = model.Boosts;
            UiKit.TrySetText(sunnyTitle, model.IsSunny
                ? $"Sunny: {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(model.SunnySecondsLeft))} left"
                : $"Sunny Spell x{boosts.sunnySpellMultiplier:0.#}");
            UiKit.TrySetText(sunnyCost, model.IsSunny ? $"{boosts.sunnySpellCost} for {boosts.sunnySpellMinutes:0}m more" : $"{boosts.sunnySpellCost} · {boosts.sunnySpellMinutes:0} min");
            sunny.interactable = model.Crystals >= boosts.sunnySpellCost;

            UiKit.TrySetText(skipTitle, $"Time Skip {boosts.timeSkipMinutes:0}m");
            UiKit.TrySetText(skipCost, $"{boosts.timeSkipCost} · +{ColonyHUD.FormatNumber(model.TimeSkipCredits)}");
            skip.interactable = model.Crystals >= boosts.timeSkipCost && model.CreditsPerSecond > 0;
        }

        /*
        ┌─ CrystalBoostBar ───────────────────────────────
        │  the Sunny Spell button's text, with time left while running
        ├─ example ───────────────────────────────────────
        │      4 min left  →  "Sunny Spell: 4m left\n<size=24>20 Crystals for more</size>"
        */
        public static string FormatSunnyLabel(ColonyEconomyModel model)
        {
            BoostSettings boosts = model.Boosts;
            string top = model.IsSunny
                ? $"Sunny Spell: {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(model.SunnySecondsLeft))} left"
                : $"Sunny Spell: x{boosts.sunnySpellMultiplier:0.#} for {boosts.sunnySpellMinutes:0}m";
            return $"{top}\n<size=24>{boosts.sunnySpellCost} Crystals{(model.IsSunny ? " for more" : "")}</size>";
        }

        private void BuySunny()
        {
            if (economy.TryBuySunnySpell())
            {
                shell.ShowCelebration("Sunny Spell!", $"Credits x{economy.Model.EarningsMultiplier:0.#} for a while. Enjoy the sunshine.", Icon.Sunlight);
            }
        }

        private void BuySkip()
        {
            double credits = economy.TryBuyTimeSkip();
            if (credits > 0)
            {
                shell.ShowFloatingText(skip.transform.position, $"+{ColonyHUD.FormatNumber(credits)}", Theme.Sun, Theme.Title);
            }
        }
    }
}
