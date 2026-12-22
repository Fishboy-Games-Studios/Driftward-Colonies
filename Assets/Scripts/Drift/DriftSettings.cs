/*
╔═ DriftSettings.cs ════════════════════════════════════════════════════════════════════
║  data · drifting
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      LegacySettings   class
║      DriftSettings    ScriptableObject
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  Drift Settings asset
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using Driftward.Economy;
using UnityEngine;

namespace Driftward.Drift
{
    /*
    ┏━ LegacySettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  tunes what each past colony gives later ones, per level or project
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      creditsPerLevel            double   0.05 = +5% a level
    ┃      creditsPerProject          double   0.025 a project
    ┃      projectSpeedPerLevel       double   0.05 a level
    ┃      startingCreditsPerLevel    double   25 a level
    ┃      creditsPerResearch         double   0.01 a research item
    ┃      researchSpeedPerResearch   double   0.02 a research item
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DriftSettings.legacy   serialized in the asset
    */
    [Serializable]
    public class LegacySettings
    {
        public double creditsPerLevel = 0.05;

        public double creditsPerProject = 0.025;

        public double projectSpeedPerLevel = 0.05;

        public double startingCreditsPerLevel = 25;

        public double creditsPerResearch = 0.01;

        public double researchSpeedPerResearch = 0.02;
    }

    /*
    ┏━ DriftSettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  tunes drifting: unlock level, planet order, legacy bonus, council
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ScriptableObject
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      minLevelToDrift      int                 2 = Village, min 0
    ┃      planetNames          List<string>        set order, endless
    ┃      planetTypes          List<PlanetRules>   used in turn, first is plain
    ┃      legacy               LegacySettings
    ┃      council              CouncilSettings
    ┃      leaders              List<LeaderArchetype>
    ┃      DefaultPlanetNames   string[]            "Driftward Prime", "Glimmerfrost" …
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Create(int, IEnumerable<string>, IEnumerable<LeaderArchetype>, …)  →  DriftSettings
    ┃      GetPlanetName(int)                                                 →  string
    ┃      GetPlanetType(int)                                                 →  PlanetRules, Meadow if none set
    ┃      FindLeader(string)                                                 →  LeaderArchetype
    ┃      CreateDefaultLeaders()                                             →  List<LeaderArchetype>
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Assets > Create > Driftward > Drift Settings   asset file
    */
    [CreateAssetMenu(menuName = "Driftward/Drift Settings", fileName = "DriftSettings")]
    public class DriftSettings : ScriptableObject
    {
        [Tooltip("The colony level needed to drift, counting from 0 (Landing Pod). 2 is Village.")]
        [SerializeField, Min(0)] private int minLevelToDrift = 2;

        [Tooltip("Planets in the set order. After the last, the names repeat with II, III and so on: the game has no end.")]
        [SerializeField] private List<string> planetNames = new List<string>();

        [Tooltip("Kinds of planet, used in turn along the path: the first planet is the first type, the second the second, and so on, then round again. The first should be the plain starter world.")]
        [SerializeField] private List<PlanetRules> planetTypes = new List<PlanetRules>();

        [SerializeField] private LegacySettings legacy = new LegacySettings();

        [SerializeField] private CouncilSettings council = new CouncilSettings();

        [Tooltip("Every kind of leader, with its bonus and drawback at Common rarity.")]
        [SerializeField] private List<LeaderArchetype> leaders = new List<LeaderArchetype>();

        public int MinLevelToDrift => minLevelToDrift;
        public LegacySettings Legacy => legacy;
        public CouncilSettings Council => council;
        public IReadOnlyList<LeaderArchetype> Leaders => leaders;
        public IReadOnlyList<string> PlanetNames => planetNames;
        public IReadOnlyList<PlanetRules> PlanetTypes => planetTypes;

        public PlanetRules GetPlanetType(int index)
        {
            if (planetTypes == null || planetTypes.Count == 0)
            {
                return PlanetRules.Plain;
            }

            return planetTypes[Math.Max(0, index) % planetTypes.Count] ?? PlanetRules.Plain;
        }

        public static DriftSettings Create(int minLevelToDrift, IEnumerable<string> planetNames, IEnumerable<LeaderArchetype> leaders,
            LegacySettings legacy = null, CouncilSettings council = null, IEnumerable<PlanetRules> planetTypes = null)
        {
            DriftSettings settings = CreateInstance<DriftSettings>();
            settings.planetTypes = new List<PlanetRules>(planetTypes ?? Array.Empty<PlanetRules>());
            settings.minLevelToDrift = minLevelToDrift;
            settings.planetNames = new List<string>(planetNames ?? Array.Empty<string>());
            settings.leaders = new List<LeaderArchetype>(leaders ?? Array.Empty<LeaderArchetype>());
            settings.legacy = legacy ?? new LegacySettings();
            settings.council = council ?? new CouncilSettings();
            return settings;
        }

        /*
        ┌─ DriftSettings ─────────────────────────────────
        │  names the planet at a place in the endless set order
        ├─ example ───────────────────────────────────────
        │      8 names, index 12  →  "Mossmere II"
        */
        public string GetPlanetName(int index)
        {
            index = Math.Max(0, index);
            if (planetNames == null || planetNames.Count == 0)
            {
                return $"Planet {index + 1}";
            }

            string name = planetNames[index % planetNames.Count];
            int lap = index / planetNames.Count;
            return lap == 0 ? name : $"{name} {FormatRomanNumeral(lap + 1)}";
        }

        public LeaderArchetype FindLeader(string id)
        {
            foreach (LeaderArchetype archetype in leaders)
            {
                if (archetype != null && archetype.id == id)
                {
                    return archetype;
                }
            }

            return null;
        }

        // check:allow named-numbers default leaders; each number is an effect amount
        public static List<LeaderArchetype> CreateDefaultLeaders() => new List<LeaderArchetype>
        {
            new LeaderArchetype("gardener", "Gardener",
                new[] { new ColonyEffect(EffectKind.ResourceOutput, 0.2, ResourceType.Harvest) },
                new[] { new ColonyEffect(EffectKind.BuildingCost, 0.1) }),
            new LeaderArchetype("engineer", "Engineer",
                new[] { new ColonyEffect(EffectKind.BuildingCost, -0.08) },
                new[] { new ColonyEffect(EffectKind.Happiness, -0.05) }),
            new LeaderArchetype("explorer", "Explorer",
                new[] { new ColonyEffect(EffectKind.Crystals, 0.2) },
                new[] { new ColonyEffect(EffectKind.Credits, -0.05) }),
            new LeaderArchetype("elder", "Elder",
                new[] { new ColonyEffect(EffectKind.Happiness, 0.05), new ColonyEffect(EffectKind.OfflineHours, 1) },
                new[] { new ColonyEffect(EffectKind.ProjectSpeed, -0.1) }),
            new LeaderArchetype("hydrologist", "Hydrologist",
                new[] { new ColonyEffect(EffectKind.ResourceOutput, 0.2, ResourceType.Water) },
                new[] { new ColonyEffect(EffectKind.ResourceOutput, -0.08, ResourceType.Sunlight) }),
            new LeaderArchetype("prospector", "Prospector",
                new[] { new ColonyEffect(EffectKind.ResourceOutput, 0.25, ResourceType.Ore) },
                new[] { new ColonyEffect(EffectKind.Happiness, -0.04) }),
            new LeaderArchetype("merchant", "Merchant",
                new[] { new ColonyEffect(EffectKind.Credits, 0.1) },
                new[] { new ColonyEffect(EffectKind.BuildingCost, 0.08) }),
            new LeaderArchetype("terraformer", "Terraformer",
                new[] { new ColonyEffect(EffectKind.ProjectSpeed, 0.2) },
                new[] { new ColonyEffect(EffectKind.Credits, -0.05) }),
            new LeaderArchetype("quartermaster", "Quartermaster",
                new[] { new ColonyEffect(EffectKind.StartingCredits, 150) },
                new[] { new ColonyEffect(EffectKind.Crystals, -0.1) }),
        };

        public static readonly string[] DefaultPlanetNames =
            { "Driftward Prime", "Glimmerfrost", "Amberdune", "Tidewell", "Mossmere", "Snowhollow", "Sunscatter", "Brightreach" };

        private static string FormatRomanNumeral(int number)
        {
            string[] numerals = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
            return number < numerals.Length ? numerals[number] : number.ToString();
        }
    }
}
