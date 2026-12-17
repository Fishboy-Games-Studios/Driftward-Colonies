/*
╔═ Tutorial.cs ═════════════════════════════════════════════════════════════════════════
║  onboarding · tutorial
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      TutorialStep   enum
║      Tutorial       class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  TutorialPanel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using Driftward.Save;

namespace Driftward.Onboarding
{
    /*
    ┏━ TutorialStep ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names the tutorial's four steps, in order
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Welcome         0, hello; tap to go on
    ┃      FirstBuilding   1, buy one building
    ┃      FollowGoal      2, buy a few more by the goal line
    ┃      WrapUp          3, what comes next; tap to finish
    */
    public enum TutorialStep
    {
        Welcome = 0,

        FirstBuilding = 1,

        FollowGoal = 2,

        WrapUp = 3,
    }

    /*
    ┏━ Tutorial ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  teaches following the goal line in four skippable steps
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      FollowGoalBuys   const int      2
    ┃      StepCount        const int      4
    ┃      Step             TutorialStep   Welcome at start
    ┃      Done             bool           finished or skipped, never comes back
    ┃      BoughtThisStep   int
    ┃      WaitsForTap      bool           Welcome and WrapUp
    ┃      ButtonText       string         null when waiting for the game
    ┃      Changed          event Action
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      RecordBuy()                →  bool
    ┃      Acknowledge()              →  bool
    ┃      Skip()                     →  void
    ┃      GoalPart(string)           →  string
    ┃      Text(string)               →  string
    ┃      ReadFrom(ColonySaveData)   →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy   lives across drifts
    */
    public sealed class Tutorial
    {
        public const int FollowGoalBuys = 2;

        public const int StepCount = 4;

        public TutorialStep Step { get; private set; } = TutorialStep.Welcome;

        public bool Done { get; private set; }

        public int BoughtThisStep { get; private set; }

        public bool WaitsForTap => !Done && (Step == TutorialStep.Welcome || Step == TutorialStep.WrapUp);

        public event Action Changed;

        /*
        ┌─ Tutorial ──────────────────────────────────────
        │  counts a bought building; true if the step moved on
        ├─ example ───────────────────────────────────────
        │      FirstBuilding, 1 buy  →  true, now FollowGoal
        */
        public bool RecordBuy()
        {
            if (Done || (Step != TutorialStep.FirstBuilding && Step != TutorialStep.FollowGoal))
            {
                return false;
            }

            BoughtThisStep++;
            int needed = Step == TutorialStep.FirstBuilding ? 1 : FollowGoalBuys;
            if (BoughtThisStep < needed)
            {
                Changed?.Invoke();
                return false;
            }

            Next();
            return true;
        }

        /*
        ┌─ Tutorial ──────────────────────────────────────
        │  moves on from a tap step; false on other steps
        */
        public bool Acknowledge()
        {
            if (!WaitsForTap)
            {
                return false;
            }

            Next();
            return true;
        }

        public void Skip()
        {
            if (!Done)
            {
                Done = true;
                Changed?.Invoke();
            }
        }

        private void Next()
        {
            BoughtThisStep = 0;
            if ((int)Step + 1 >= StepCount)
            {
                Done = true;
            }
            else
            {
                Step++;
            }

            Changed?.Invoke();
        }

        // ─── text ────────────────────────────────────────────────────────

        /*
        ┌─ Tutorial ──────────────────────────────────────
        │  drops the "Goal: " prefix from the goal line
        ├─ example ───────────────────────────────────────
        │      "Goal: build your first Sun Catcher."  →  "build your first Sun Catcher."
        */
        public static string GoalPart(string goalLine)
        {
            if (string.IsNullOrEmpty(goalLine))
            {
                return "";
            }

            const string prefix = "Goal: ";
            return goalLine.StartsWith(prefix, StringComparison.Ordinal) ? goalLine.Substring(prefix.Length) : goalLine;
        }

        public string Text(string goalLine)
        {
            string goal = GoalPart(goalLine);
            switch (Step)
            {
                case TutorialStep.Welcome:
                    return "Welcome to Driftward! Your Landing Pod is already earning credits. Let's grow this colony.";
                case TutorialStep.FirstBuilding:
                    return goal.Length > 0
                        ? $"The goal line at the top always shows your next step. Right now: {goal} Buy it from the list below."
                        : "The goal line at the top always shows your next step. Buy a building from the list below.";
                case TutorialStep.FollowGoal:
                    return (goal.Length > 0 ? $"Nice! Keep following the goal line: {goal}" : "Nice! Keep following the goal line.") +
                           $" ({BoughtThisStep}/{FollowGoalBuys})";
                default:
                    return "That's the loop: earn, build, grow. Terraform projects and new levels come next, and the goal line " +
                           "will point the way. Check Daily for free Crystals.";
            }
        }

        public string ButtonText => !WaitsForTap ? null : Step == TutorialStep.Welcome ? "Let's go" : "Got it";

        // ─── saving ──────────────────────────────────────────────────────

        public void WriteTo(ColonySaveData data)
        {
            data.tutorialStep = (int)Step;
            data.tutorialDone = Done;
        }

        /*
        ┌─ Tutorial ──────────────────────────────────────
        │  loads the step; pre-8 saves count as done
        ├─ example ───────────────────────────────────────
        │      null  →  Welcome, not done
        │      version 7 save  →  done
        */
        public void ReadFrom(ColonySaveData data)
        {
            BoughtThisStep = 0;
            if (data == null)
            {
                Step = TutorialStep.Welcome;
                Done = false;
                return;
            }

            if (data.version < 8)
            {
                Step = TutorialStep.WrapUp;
                Done = true;
                return;
            }

            Step = (TutorialStep)Math.Max(0, Math.Min(StepCount - 1, data.tutorialStep));
            Done = data.tutorialDone;
        }
    }
}
