using System;
using Driftward.Save;

namespace Driftward.Onboarding
{
    /// <summary>
    /// The short story shown the very first time someone opens the game:
    /// a few lines of text, one at a time, before the tutorial starts. It
    /// plays once per player. Starting over from Settings doesn't bring it
    /// back, because the player has already seen it.
    /// </summary>
    public sealed class StoryIntro
    {
        /// <summary>The story, one screen per line.</summary>
        public static readonly string[] Lines =
        {
            "Out past the brightest stars, a little ship drifts through the quiet dark.",
            "Aboard are a handful of colonists with one big dream: to turn empty worlds into homes.",
            "First comes air. Then water, then soil.\nAnd one day, life.",
            "When a colony is thriving, a few brave souls climb back aboard and drift on to the next world.",
            "The Council has chosen your planet. Your colonists are ready to land.",
            "Welcome to Driftward.",
        };

        /// <summary>The line on screen, counting from 0.</summary>
        public int Index { get; private set; }

        /// <summary>True once the story was read to the end or skipped. It never shows again.</summary>
        public bool Seen { get; private set; }

        public string Line => Lines[Math.Max(0, Math.Min(Lines.Length - 1, Index))];

        public bool IsLastLine => Index >= Lines.Length - 1;

        /// <summary>The label on the button under the line.</summary>
        public string ButtonText => IsLastLine ? "Begin" : "Next";

        /// <summary>Goes to the next line, or ends the story after the last one. Returns true if the story just ended.</summary>
        public bool Next()
        {
            if (Seen)
            {
                return false;
            }

            if (IsLastLine)
            {
                Seen = true;
                return true;
            }

            Index++;
            return false;
        }

        /// <summary>Ends the story for good.</summary>
        public void Skip() => Seen = true;

        // ---------- Saving ----------

        public void WriteTo(ColonySaveData data) => data.introSeen = Seen;

        /// <summary>
        /// No save means a brand new player, who sees the story. A save from
        /// before version 10 belongs to someone who already plays, so they skip it.
        /// </summary>
        public void ReadFrom(ColonySaveData data)
        {
            Index = 0;
            Seen = data != null && (data.version < 10 || data.introSeen);
        }
    }
}
