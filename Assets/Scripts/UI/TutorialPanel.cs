/*
╔═ TutorialPanel.cs ════════════════════════════════════════════════════════════════════
║  ui · tutorial
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MoneyLoopTest scene  →  coach card
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.Economy;
using Driftward.Onboarding;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ TutorialPanel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  shows the tutorial's coach card under the goal line
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy    ColonyEconomy
    ┃      canvas     RectTransform   built here with UiKit
    ┃      position   Vector2         (0, 320)
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Acknowledge()   →  void
    ┃      Skip()          →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class TutorialPanel : MonoBehaviour
    {
        private static readonly Color Card = new Color(0.16f, 0.22f, 0.38f, 1f);
        private static readonly Color SkipColor = new Color(0.4f, 0.44f, 0.55f);

        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas to put the card on.")]
        [SerializeField] private RectTransform canvas;

        [Tooltip("Where the card sits on the canvas: just under the goal line.")]
        [SerializeField] private Vector2 position = new Vector2(0, 320);

        private RectTransform card;
        private TextMeshProUGUI text;
        private Button next;
        private float nextRefresh;

        private void Start()
        {
            if (canvas == null || economy == null)
            {
                enabled = false;
            }
        }

        private void Update()
        {
            Tutorial t = economy.Tutorial;
            if (t == null || t.Done || economy.Model == null)
            {
                Hide();
                return;
            }

            if (card == null)
            {
                Build();
            }

            // The goal line changes a few times a second at most.
            if (Time.unscaledTime < nextRefresh)
            {
                return;
            }

            nextRefresh = Time.unscaledTime + 0.25f;
            text.text = t.Text(ColonyGoals.Next(economy.Model).Text);
            string label = t.ButtonText;
            next.gameObject.SetActive(label != null);
            if (label != null)
            {
                UiKit.SetLabel(next, label);
            }

            card.SetAsLastSibling();
        }

        private void Build()
        {
            card = UiKit.Box(canvas, "TutorialCard", new Vector2(1020, 230), position);
            UiKit.Panel(card, Card);
            text = UiKit.Text(UiKit.Box(card, "Text", new Vector2(700, 190), new Vector2(-145, 0)), "", 28, Color.white, TextAlignmentOptions.Left);
            next = UiKit.Button(UiKit.Box(card, "Next", new Vector2(250, 90), new Vector2(370, -45)), "", 32, UiKit.Green, Acknowledge);
            UiKit.Button(UiKit.Box(card, "Skip", new Vector2(250, 60), new Vector2(370, 60)), "Skip tutorial", 24, SkipColor, Skip);
            nextRefresh = 0;
        }

        private void Hide()
        {
            if (card != null)
            {
                Destroy(card.gameObject);
                card = null;
            }
        }

        public void Acknowledge()
        {
            if (economy.Tutorial != null && economy.Tutorial.Acknowledge())
            {
                economy.SaveNow();
                nextRefresh = 0;
            }
        }

        public void Skip()
        {
            economy.Tutorial?.Skip();
            economy.SaveNow();
            Hide();
        }
    }
}
