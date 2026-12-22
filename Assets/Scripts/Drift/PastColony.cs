/*
╔═ PastColony.cs ═══════════════════════════════════════════════════════════════════════
║  game logic · drifting
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DriftProgress  →  past colonies, saved with the colony
║      DriftPanel     →  The Road So Far
║      GalaxyMap      →  past stops on the zoom map
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using Driftward.Economy;

namespace Driftward.Drift
{
    /*
    ┏━ PastColony ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  records a colony left behind, for The Road So Far and bonuses
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      PlanetIndex     int
    ┃      PlanetName      string
    ┃      LevelReached    int
    ┃      ProjectsDone    int
    ┃      SecondsPlayed   double
    ┃      ResearchDone    int   items finished in its lab
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetBonus(LegacySettings)  →  ColonyModifiers
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DriftProgress.Drift, ReadFrom   kept for every later colony
    */
    public sealed class PastColony
    {
        public PastColony(int planetIndex, string planetName, int levelReached, int projectsDone, double secondsPlayed, int researchDone = 0)
        {
            ResearchDone = Math.Max(0, researchDone);
            PlanetIndex = Math.Max(0, planetIndex);
            PlanetName = planetName ?? "";
            LevelReached = Math.Max(0, levelReached);
            ProjectsDone = Math.Max(0, projectsDone);
            SecondsPlayed = Math.Max(0, secondsPlayed);
        }

        public int PlanetIndex { get; }
        public string PlanetName { get; }
        public int LevelReached { get; }
        public int ProjectsDone { get; }
        public double SecondsPlayed { get; }

        public int ResearchDone { get; }

        /*
        ┌─ PastColony ────────────────────────────────────
        │  builds the lasting bonus this colony gives every later one
        ├─ example ───────────────────────────────────────
        │      Village (level 2), 1 project, no research  →  +12.5% credits
        */
        public ColonyModifiers GetBonus(LegacySettings legacy)
        {
            ColonyModifiers modifiers = new ColonyModifiers();
            modifiers.Add(new ColonyEffect(EffectKind.Credits,
                legacy.creditsPerLevel * LevelReached + legacy.creditsPerProject * ProjectsDone + legacy.creditsPerResearch * ResearchDone));
            modifiers.Add(new ColonyEffect(EffectKind.ResearchSpeed, legacy.researchSpeedPerResearch * ResearchDone));
            modifiers.Add(new ColonyEffect(EffectKind.ProjectSpeed, legacy.projectSpeedPerLevel * LevelReached));
            modifiers.Add(new ColonyEffect(EffectKind.StartingCredits, legacy.startingCreditsPerLevel * LevelReached));
            return modifiers;
        }
    }
}
