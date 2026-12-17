using System;
using System.Collections.Generic;
using Driftward.Economy;
using UnityEngine;

namespace Driftward.Drift
{
    /// <summary>
    /// How much each past colony gives the colonies after it. Every number is
    /// per level reached or per terraforming project finished, so a Thriving
    /// Colony with full Life gives more than one left at Village.
    /// </summary>
    [Serializable]
    public class LegacySettings
    {
        /// <summary>Credits bonus for each colony level a past colony reached (0.05 = +5%).</summary>
        public double creditsPerLevel = 0.05;

        /// <summary>Credits bonus for each terraforming project a past colony finished.</summary>
        public double creditsPerProject = 0.025;

        /// <summary>Terraforming speed for each colony level a past colony reached.</summary>
        public double projectSpeedPerLevel = 0.05;

        /// <summary>Starting credits for each colony level a past colony reached.</summary>
        public double startingCreditsPerLevel = 25;

        /// <summary>Credits bonus for each research item a past colony finished.</summary>
        public double creditsPerResearch = 0.01;

        /// <summary>Research speed for each research item a past colony finished.</summary>
        public double researchSpeedPerResearch = 0.02;
    }

    /// <summary>
    /// Everything about drifting that designers tune: when it unlocks, the
    /// set order of planets, the past-colony bonus and the council.
    /// Make one with Assets > Create > Driftward > Drift Settings.
    /// </summary>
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

        /// <summary>The kind of planet at this place in the set order. The plain Meadow world when none are set.</summary>
        public PlanetRules PlanetType(int index)
        {
            if (planetTypes == null || planetTypes.Count == 0)
            {
                return PlanetRules.Plain;
            }

            return planetTypes[Math.Max(0, index) % planetTypes.Count] ?? PlanetRules.Plain;
        }

        /// <summary>Settings for code and tests, without an asset.</summary>
        public static DriftSettings Create(int minLevelToDrift, IEnumerable<string> planetNames, IEnumerable<LeaderArchetype> leaders,
            LegacySettings legacy = null, CouncilSettings council = null, IEnumerable<PlanetRules> planetTypes = null)
        {
            var s = CreateInstance<DriftSettings>();
            s.planetTypes = new List<PlanetRules>(planetTypes ?? Array.Empty<PlanetRules>());
            s.minLevelToDrift = minLevelToDrift;
            s.planetNames = new List<string>(planetNames ?? Array.Empty<string>());
            s.leaders = new List<LeaderArchetype>(leaders ?? Array.Empty<LeaderArchetype>());
            s.legacy = legacy ?? new LegacySettings();
            s.council = council ?? new CouncilSettings();
            return s;
        }

        /// <summary>The planet at this place in the set order. Endless: names repeat with a numeral.</summary>
        public string PlanetName(int index)
        {
            index = Math.Max(0, index);
            if (planetNames == null || planetNames.Count == 0)
            {
                return $"Planet {index + 1}";
            }

            string name = planetNames[index % planetNames.Count];
            int lap = index / planetNames.Count;
            return lap == 0 ? name : $"{name} {Roman(lap + 1)}";
        }

        public LeaderArchetype FindLeader(string id)
        {
            foreach (LeaderArchetype a in leaders)
            {
                if (a != null && a.id == id)
                {
                    return a;
                }
            }

            return null;
        }

        /// <summary>The seed leaders, used by the default asset and by the tests.</summary>
        public static List<LeaderArchetype> DefaultLeaders() => new List<LeaderArchetype>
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

        /// <summary>Named to suit the default planet types in turn: Meadow, Frost Moon, Desert, Archipelago.</summary>
        public static readonly string[] DefaultPlanetNames =
            { "Driftward Prime", "Glimmerfrost", "Amberdune", "Tidewell", "Mossmere", "Snowhollow", "Sunscatter", "Brightreach" };

        private static string Roman(int n)
        {
            string[] r = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
            return n < r.Length ? r[n] : n.ToString();
        }
    }
}
