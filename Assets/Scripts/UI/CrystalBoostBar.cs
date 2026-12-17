/*
╔═ CrystalBoostBar.cs ══════════════════════════════════════════════════════════════════
║  ui · crystal boosts
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MoneyLoopTest scene  →  above the building list
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.Economy;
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
    ┃      economy    ColonyEconomy
    ┃      canvas     RectTransform   built here with UiKit
    ┃      position   Vector2         (0, -50), above the building list
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SunnyLabel(ColonyEconomyModel)   →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class CrystalBoostBar : MonoBehaviour
    {
        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas to put the buttons on.")]
        [SerializeField] private RectTransform canvas;

        [Tooltip("Where the middle of the two buttons sits on the canvas.")]
        [SerializeField] private Vector2 position = new Vector2(0, -50);

        private Button sunny;
        private Button skip;

        private void Start()
        {
            if (canvas == null || economy == null)
            {
                enabled = false;
                return;
            }

            sunny = UiKit.Button(UiKit.Box(canvas, "SunnySpellButton", new Vector2(480, 96), position + new Vector2(-250, 0)), "", 30, UiKit.Sun, BuySunny);
            skip = UiKit.Button(UiKit.Box(canvas, "TimeSkipButton", new Vector2(480, 96), position + new Vector2(250, 0)), "", 30, UiKit.Crystal, BuySkip);
        }

        private void Update()
        {
            ColonyEconomyModel model = economy.Model;
            if (model == null)
            {
                return;
            }

            BoostSettings b = model.Boosts;
            UiKit.SetLabel(sunny, SunnyLabel(model));
            sunny.interactable = model.Crystals >= b.sunnySpellCost;
            UiKit.SetLabel(skip, $"Time Skip: {b.timeSkipMinutes:0}m of credits\n<size=24>{b.timeSkipCost} Crystals</size>");
            skip.interactable = model.Crystals >= b.timeSkipCost && model.CreditsPerSecond > 0;
        }

        /*
        ┌─ CrystalBoostBar ───────────────────────────────
        │  the Sunny Spell button's text, with time left while running
        ├─ example ───────────────────────────────────────
        │      4 min left  →  "Sunny Spell: 4m left\n<size=24>20 Crystals for more</size>"
        */
        public static string SunnyLabel(ColonyEconomyModel model)
        {
            BoostSettings b = model.Boosts;
            string top = model.IsSunny
                ? $"Sunny Spell: {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(model.SunnySecondsLeft))} left"
                : $"Sunny Spell: x{b.sunnySpellMultiplier:0.#} for {b.sunnySpellMinutes:0}m";
            return $"{top}\n<size=24>{b.sunnySpellCost} Crystals{(model.IsSunny ? " for more" : "")}</size>";
        }

        private void BuySunny() => economy.TryBuySunnySpell();

        private void BuySkip() => economy.TryBuyTimeSkip();
    }
}
