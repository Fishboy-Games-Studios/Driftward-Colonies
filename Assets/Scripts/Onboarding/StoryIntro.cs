/*
╔═ StoryIntro.cs ═══════════════════════════════════════════════════════════════════════
║  onboarding · story intro
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  StoryIntroPanel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using Driftward.Save;

namespace Driftward.Onboarding
{
    /*
    ┏━ StoryIntro ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  plays the first-launch story once per player, line by line
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Lines    static string[]   six lines, one screen each
    ┃      Index    int               0 = first line
    ┃      IsSeen   bool              read or skipped; Settings reset keeps it
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Line                      →  string
    ┃      ButtonText                →  string, "Next" or "Begin"
    ┃      TryFinishStory()          →  bool
    ┃      Skip()                    →  void
    ┃      WriteTo(ColonySaveData)   →  void
    ┃      ReadFrom(ColonySaveData)  →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy   lives across drifts and resets
    */
    public sealed class StoryIntro
    {
        private const int FirstVersionWithStoryIntro = 10;

        public static readonly string[] Lines =
        {
            "Out past the brightest stars, a little ship drifts through the quiet dark.",
            "Aboard are a handful of colonists with one big dream: to turn empty worlds into homes.",
            "First comes air. Then water, then soil.\nAnd one day, life.",
            "When a colony is thriving, a few brave souls climb back aboard and drift on to the next world.",
            "The Council has chosen your planet. Your colonists are ready to land.",
            "Welcome to Driftward.",
        };

        public int Index { get; private set; }

        public bool IsSeen { get; private set; }

        public string Line => Lines[Math.Max(0, Math.Min(Lines.Length - 1, Index))];

        public bool IsLastLine => Index >= Lines.Length - 1;

        public string ButtonText => IsLastLine ? "Begin" : "Next";

        /*
        ┌─ StoryIntro ────────────────────────────────────
        │  goes to the next line; true when the story just ended
        ├─ example ───────────────────────────────────────
        │      last line  →  true, Seen
        */
        public bool TryFinishStory()
        {
            if (IsSeen)
            {
                return false;
            }

            if (IsLastLine)
            {
                IsSeen = true;
                return true;
            }

            Index++;
            return false;
        }

        public void Skip() => IsSeen = true;

        // For playtesting: shows the story again from the first line.
        public void ShowAgain()
        {
            Index = 0;
            IsSeen = false;
        }

        // ─── saving ──────────────────────────────────────────────────────

        public void WriteTo(ColonySaveData data) => data.isIntroSeen = IsSeen;

        /*
        ┌─ StoryIntro ────────────────────────────────────
        │  loads Seen; pre-10 saves have already seen it
        ├─ example ───────────────────────────────────────
        │      null  →  not seen
        │      version 9 save  →  seen
        */
        public void ReadFrom(ColonySaveData data)
        {
            Index = 0;
            IsSeen = data != null && (data.version < FirstVersionWithStoryIntro || data.isIntroSeen);
        }
    }
}
