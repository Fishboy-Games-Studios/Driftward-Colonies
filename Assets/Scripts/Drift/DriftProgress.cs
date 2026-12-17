using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Economy;
using Driftward.Save;

namespace Driftward.Drift
{
    /// <summary>A colony left behind by drifting, for The Road So Far and the past-colony bonus.</summary>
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

        /// <summary>Research items it finished in its Research Lab.</summary>
        public int ResearchDone { get; }

        /// <summary>The lasting bonus this colony gives every colony after it. Scales with how far it got.</summary>
        public ColonyModifiers Bonus(LegacySettings legacy)
        {
            var m = new ColonyModifiers();
            m.Add(new ColonyEffect(EffectKind.Credits,
                legacy.creditsPerLevel * LevelReached + legacy.creditsPerProject * ProjectsDone + legacy.creditsPerResearch * ResearchDone));
            m.Add(new ColonyEffect(EffectKind.ResearchSpeed, legacy.researchSpeedPerResearch * ResearchDone));
            m.Add(new ColonyEffect(EffectKind.ProjectSpeed, legacy.projectSpeedPerLevel * LevelReached));
            m.Add(new ColonyEffect(EffectKind.StartingCredits, legacy.startingCreditsPerLevel * LevelReached));
            return m;
        }
    }

    /// <summary>
    /// Everything that lasts between colonies: which planet the player is
    /// on, the colonies left behind, the council, and the draw seed. Pure
    /// C#; ColonyEconomy keeps one and saves it with the colony.
    ///
    /// A drift: the colony at Village or later is written into the past,
    /// the player moves to the next planet in the set order, and the new
    /// colony starts from scratch with the past-colony bonuses and the new
    /// council applied (see Modifiers).
    /// </summary>
    public sealed class DriftProgress
    {
        private readonly DriftSettings settings;
        private readonly List<PastColony> past = new List<PastColony>();
        private readonly List<Leader> council = new List<Leader>();

        public DriftProgress(DriftSettings settings, int seed = 0)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Seed = seed != 0 ? seed : NewSeed();
        }

        public DriftSettings Settings => settings;

        /// <summary>Place in the set order of planets, 0 for the first.</summary>
        public int PlanetIndex { get; private set; }

        public string PlanetName => settings.PlanetName(PlanetIndex);

        /// <summary>The kind of planet the colony is on now.</summary>
        public PlanetRules Planet => settings.PlanetType(PlanetIndex);

        /// <summary>The kind of planet the next drift goes to.</summary>
        public PlanetRules NextPlanet => settings.PlanetType(PlanetIndex + 1);

        /// <summary>1 for the first colony, 2 after one drift, and so on.</summary>
        public int ColonyNumber => past.Count + 1;

        public IReadOnlyList<PastColony> PastColonies => past;

        public IReadOnlyList<Leader> Council => council;

        public int Seats => settings.Council.SeatsFor(ColonyNumber);

        public int Seed { get; private set; }

        public bool CanDrift(ColonyEconomyModel model) => model != null && model.Level >= settings.MinLevelToDrift;

        /// <summary>What the colony still needs before it can drift, or "" when it can.</summary>
        public string DriftRequirement(ColonyEconomyModel model)
        {
            if (CanDrift(model))
            {
                return "";
            }

            string level = model?.GetLevel(settings.MinLevelToDrift).displayName ?? "Village";
            return $"Reach {level} to drift.";
        }

        /// <summary>The bonus from every past colony together.</summary>
        public ColonyModifiers LegacyBonus()
        {
            var m = new ColonyModifiers();
            foreach (PastColony p in past)
            {
                m.Add(p.Bonus(settings.Legacy));
            }

            return m;
        }

        /// <summary>Everything that changes the current colony: past colonies, the council and the planet's gift and hardship.</summary>
        public ColonyModifiers Modifiers()
        {
            ColonyModifiers m = LegacyBonus();
            m.Add(Planet.effects);
            foreach (Leader leader in council)
            {
                leader.AddTo(m);
            }

            return m;
        }

        /// <summary>Progress points the next draw is based on: the colony's level and its time on the planet.</summary>
        public double ProgressPoints(ColonyEconomyModel model) =>
            model == null ? 0 : settings.Council.ProgressPoints(model.Level, model.SecondsPlayed);

        /// <summary>
        /// The leaders offered for the next colony's council. The same colony
        /// shows the same leaders when reopened; staying longer only improves
        /// their rarity, so closing the draw can't be used to reroll.
        /// </summary>
        public List<Leader> DrawFor(ColonyEconomyModel model) =>
            CouncilDraw.Draw(settings.Leaders, settings.Council, ProgressPoints(model), unchecked(Seed * 31 + PlanetIndex));

        /// <summary>
        /// Leaves the colony behind and moves to the next planet with the
        /// chosen leaders (extra picks beyond the seats are ignored). Returns
        /// false and changes nothing if the colony can't drift yet.
        /// The caller then makes a fresh ColonyEconomyModel with Modifiers().
        /// </summary>
        /// <param name="researchDone">Research items the colony finished, for its past-colony bonus.</param>
        public bool Drift(ColonyEconomyModel model, IEnumerable<Leader> chosen, int researchDone = 0)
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
                foreach (Leader leader in chosen.Where(l => l != null).GroupBy(l => l.Id).Select(g => g.First()).Take(Seats))
                {
                    council.Add(leader);
                }
            }

            return true;
        }

        /// <summary>
        /// For playtesting only: moves straight to a planet in the set order,
        /// keeping past colonies and the council. The caller starts a fresh colony.
        /// </summary>
        public void JumpToPlanet(int planetIndex)
        {
            PlanetIndex = Math.Max(0, planetIndex);
        }

        // ---------- Saving ----------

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
            data.council = council.Select(l => new LeaderSave { id = l.Id, rarity = (int)l.Rarity }).ToList();
        }

        /// <summary>
        /// Restores from a save. Saves before version 5 have no drift data:
        /// they are colony 1 on the first planet with no council, and get a new seed.
        /// Leaders that no longer exist are dropped.
        /// </summary>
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
                foreach (PastColonySave p in data.pastColonies.Where(p => p != null))
                {
                    past.Add(new PastColony(p.planetIndex, p.planetName, p.levelReached, p.projectsDone, p.secondsPlayed, p.researchDone));
                }
            }

            if (data.council != null)
            {
                foreach (LeaderSave l in data.council.Where(l => l != null))
                {
                    LeaderArchetype a = settings.FindLeader(l.id);
                    int rarity = Math.Max(0, Math.Min((int)Rarity.Legendary, l.rarity));
                    if (a != null && council.All(c => c.Id != a.id))
                    {
                        council.Add(new Leader(a, (Rarity)rarity, settings.Council));
                    }
                }
            }
        }

        private static int NewSeed()
        {
            int seed = Guid.NewGuid().GetHashCode();
            return seed == 0 ? 1 : seed;
        }
    }
}
