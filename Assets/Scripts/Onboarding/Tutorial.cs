using System;
using Driftward.Save;

namespace Driftward.Onboarding
{
    /// <summary>The tutorial's steps, in order.</summary>
    public enum TutorialStep
    {
        /// <summary>Hello; tap to go on.</summary>
        Welcome = 0,

        /// <summary>Buy one building. Points at the goal line.</summary>
        FirstBuilding = 1,

        /// <summary>Buy a few more, following the goal line.</summary>
        FollowGoal = 2,

        /// <summary>What comes next; tap to finish.</summary>
        WrapUp = 3,
    }

    /// <summary>
    /// A short, skippable first-time tutorial. It doesn't script the game; it
    /// teaches the player to follow the goal line at the top of the screen
    /// (ColonyGoals), which already knows the next step. Four steps: a hello,
    /// buy one building, buy a couple more as the goal line says, and a
    /// wrap-up. The step is saved, and Skip ends it for good.
    /// </summary>
    public sealed class Tutorial
    {
        /// <summary>Buildings to buy in the Follow the goal step.</summary>
        public const int FollowGoalBuys = 2;

        public const int StepCount = 4;

        public TutorialStep Step { get; private set; } = TutorialStep.Welcome;

        /// <summary>True once finished or skipped. A finished tutorial never comes back, even after a drift.</summary>
        public bool Done { get; private set; }

        /// <summary>Buildings bought during the current step.</summary>
        public int BoughtThisStep { get; private set; }

        /// <summary>True if this step waits for a tap rather than something done in the game.</summary>
        public bool WaitsForTap => !Done && (Step == TutorialStep.Welcome || Step == TutorialStep.WrapUp);

        /// <summary>Raised when the step changes or the tutorial ends.</summary>
        public event Action Changed;

        /// <summary>Call when a building is bought. Returns true if that moved the tutorial on.</summary>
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

        /// <summary>The player tapped the card's button. Moves on from a tap step; does nothing otherwise.</summary>
        public bool Acknowledge()
        {
            if (!WaitsForTap)
            {
                return false;
            }

            Next();
            return true;
        }

        /// <summary>Ends the tutorial for good.</summary>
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

        // ---------- Text ----------

        /// <summary>"Goal: build your first Sun Catcher." becomes "build your first Sun Catcher."</summary>
        public static string GoalPart(string goalLine)
        {
            if (string.IsNullOrEmpty(goalLine))
            {
                return "";
            }

            const string prefix = "Goal: ";
            return goalLine.StartsWith(prefix, StringComparison.Ordinal) ? goalLine.Substring(prefix.Length) : goalLine;
        }

        /// <summary>What the card says for the current step, using the current goal line.</summary>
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

        /// <summary>The label on the card's button for tap steps, null when the step waits for the game.</summary>
        public string ButtonText => !WaitsForTap ? null : Step == TutorialStep.Welcome ? "Let's go" : "Got it";

        // ---------- Saving ----------

        public void WriteTo(ColonySaveData data)
        {
            data.tutorialStep = (int)Step;
            data.tutorialDone = Done;
        }

        /// <summary>
        /// No save means a new player: the tutorial starts. A save from before
        /// version 8 belongs to someone who already plays, so it counts as done.
        /// </summary>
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
