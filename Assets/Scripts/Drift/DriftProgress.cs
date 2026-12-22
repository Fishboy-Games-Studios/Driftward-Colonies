/*
╔═ DriftProgress.cs ════════════════════════════════════════════════════════════════════
║  game logic · drifting
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      PastColony      class
║      DriftProgress   class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  saved with the colony
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Economy;
using Driftward.Save;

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
        │  the lasting bonus this colony gives every later one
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

    /*
    ┏━ DriftProgress ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  keeps what lasts between colonies: planet, past colonies, council, seed
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      settings             DriftSettings
    ┃      past                 List<PastColony>   oldest first
    ┃      council              List<Leader>
    ┃      PlanetIndex          int                0 = first planet
    ┃      Planet, NextPlanet   PlanetRules        from DriftSettings.PlanetType
    ┃      Seed                 int                same draw when reopened
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DescribeDriftRequirement(ColonyEconomyModel)            →  string, "" when ready
    ┃      GetModifiers()                                          →  ColonyModifiers
    ┃      DrawFor(ColonyEconomyModel)                             →  List<Leader>
    ┃      TryDrift(ColonyEconomyModel, IEnumerable<Leader>, int)  →  bool
    ┃      WriteTo(ColonySaveData)                                 →  void
    ┃      ReadFrom(ColonySaveData)                                →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy   saved with the colony
    */
    public sealed class DriftProgress
    {
        private readonly DriftSettings settings;
        private readonly List<PastColony> past = new List<PastColony>();
        private readonly List<Leader> council = new List<Leader>();

        public DriftProgress(DriftSettings settings, int seed = 0)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Seed = seed != 0 ? seed : CreateSeed();
        }

        public DriftSettings Settings => settings;

        public int PlanetIndex { get; private set; }

        public string PlanetName => settings.GetPlanetName(PlanetIndex);

        public PlanetRules Planet => settings.GetPlanetType(PlanetIndex);

        public PlanetRules NextPlanet => settings.GetPlanetType(PlanetIndex + 1);

        public int ColonyNumber => past.Count + 1;

        public IReadOnlyList<PastColony> PastColonies => past;

        public IReadOnlyList<Leader> Council => council;

        public int Seats => settings.Council.GetSeats(ColonyNumber);

        public int Seed { get; private set; }

        public bool CanDrift(ColonyEconomyModel model) => model != null && model.Level >= settings.MinLevelToDrift;

        /*
        ┌─ DriftProgress ─────────────────────────────────
        │  what the colony still needs before it can drift
        ├─ example ───────────────────────────────────────
        │      at Outpost  →  "Reach Village to drift."; ready  →  ""
        */
        public string DescribeDriftRequirement(ColonyEconomyModel model)
        {
            if (CanDrift(model))
            {
                return "";
            }

            string level = model?.GetLevel(settings.MinLevelToDrift).displayName ?? "Village";
            return $"Reach {level} to drift.";
        }

        public ColonyModifiers GetLegacyBonus()
        {
            ColonyModifiers modifiers = new ColonyModifiers();
            foreach (PastColony pastColony in past)
            {
                modifiers.Add(pastColony.GetBonus(settings.Legacy));
            }

            return modifiers;
        }

        public ColonyModifiers GetModifiers()
        {
            ColonyModifiers modifiers = GetLegacyBonus();
            modifiers.Add(Planet.effects);
            foreach (Leader leader in council)
            {
                leader.AddTo(modifiers);
            }

            return modifiers;
        }

        public double GetProgressPoints(ColonyEconomyModel model) =>
            model == null ? 0 : settings.Council.GetProgressPoints(model.Level, model.SecondsPlayed);

        /*
        ┌─ DriftProgress ─────────────────────────────────
        │  draws the next council's leaders; reopening never rerolls them
        ├─ example ───────────────────────────────────────
        │      same seed, more progress  →  same leaders, rarer or equal
        */
        public List<Leader> DrawFor(ColonyEconomyModel model) =>
            CouncilDraw.Draw(settings.Leaders, settings.Council, GetProgressPoints(model), unchecked(Seed * 31 + PlanetIndex));

        /*
        ┌─ DriftProgress ─────────────────────────────────
        │  records the colony, moves planet, seats the chosen leaders
        ├─ in ────────────────────────────────────────────
        │      model          ColonyEconomyModel    the colony left behind
        │      chosen         IEnumerable<Leader>   extras past the seats ignored
        │      researchDone   int                   items finished, for its bonus
        ├─ out ───────────────────────────────────────────
        │      bool   false and no change when it can't drift yet
        */
        public bool TryDrift(ColonyEconomyModel model, IEnumerable<Leader> chosen, int researchDone = 0)
        {
            if (!CanDrift(model))
            {
                return false;
            }

            past.Add(new PastColony(PlanetIndex, PlanetName, model.Level, model.ProjectsDone, model.SecondsPlayed, researchDone));
            PlanetIndex++;
            council.Clear();
            if (chosen != null)
            {
                // One of each kind of leader; the new colony's seat count applies.
                foreach (Leader leader in chosen.Where(l => l != null).GroupBy(l => l.ID).Select(g => g.First()).Take(Seats))
                {
                    council.Add(leader);
                }
            }

            return true;
        }

        /*
        ┌─ DriftProgress ─────────────────────────────────
        │  moves straight to a planet, for playtesting; past and council kept
        */
        public void SetPlanetIndex(int planetIndex)
        {
            PlanetIndex = Math.Max(0, planetIndex);
        }

        // ─── saving ──────────────────────────────────────────────────────

        public void WriteTo(ColonySaveData data)
        {
            data.planetIndex = PlanetIndex;
            data.driftSeed = Seed;
            data.pastColonies = past.Select(p => new PastColonySave
            {
                planetIndex = p.PlanetIndex,
                planetName = p.PlanetName,
                levelReached = p.LevelReached,
                projectsDone = p.ProjectsDone,
                secondsPlayed = p.SecondsPlayed,
                researchDone = p.ResearchDone,
            }).ToList();
            data.council = council.Select(l => new LeaderSave { id = l.ID, rarity = (int)l.Rarity }).ToList();
        }

        /*
        ┌─ DriftProgress ─────────────────────────────────
        │  restores drift data; older saves become colony 1, no council
        ├─ example ───────────────────────────────────────
        │      version 4 save  →  first planet, no council, new seed
        */
        public void ReadFrom(ColonySaveData data)
        {
            past.Clear();
            council.Clear();
            PlanetIndex = 0;
            if (data == null || data.version < 5)
            {
                return;
            }

            PlanetIndex = Math.Max(0, data.planetIndex);
            if (data.driftSeed != 0)
            {
                Seed = data.driftSeed;
            }

            if (data.pastColonies != null)
            {
                foreach (PastColonySave savedColony in data.pastColonies.Where(p => p != null))
                {
                    past.Add(new PastColony(savedColony.planetIndex, savedColony.planetName, savedColony.levelReached, savedColony.projectsDone, savedColony.secondsPlayed, savedColony.researchDone));
                }
            }

            if (data.council != null)
            {
                foreach (LeaderSave savedLeader in data.council.Where(l => l != null))
                {
                    LeaderArchetype archetype = settings.FindLeader(savedLeader.id);
                    int rarity = Math.Max(0, Math.Min((int)Rarity.Legendary, savedLeader.rarity));
                    if (archetype != null && council.All(c => c.ID != archetype.id))
                    {
                        council.Add(new Leader(archetype, (Rarity)rarity, settings.Council));
                    }
                }
            }
        }

        private static int CreateSeed()
        {
            int seed = Guid.NewGuid().GetHashCode();
            return seed == 0 ? 1 : seed;
        }
    }
}
