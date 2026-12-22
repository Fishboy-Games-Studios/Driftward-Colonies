/*
╔═ PlanetRules.cs ══════════════════════════════════════════════════════════════════════
║  game logic · planets
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      BuildingLimit   class
║      PlanetRules     class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DriftSettings  →  ColonyEconomyModel.Planet
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Driftward.Economy
{
    /*
    ┏━ BuildingLimit ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  caps one building on a planet, growing with terraforming
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      buildingID   string
    ┃      count        int      5, before terraforming
    ┃      perProject   int      5 more a project
    ┃      spotName     string   "spots", e.g. "oasis spots"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      PlanetRules.limits   serialized in Drift Settings
    */
    [Serializable]
    public class BuildingLimit
    {
        [FormerlySerializedAs("buildingId")]
        public string buildingID;

        [Tooltip("How many fit before any terraforming.")]
        [Min(0)] public int count = 5;

        [Tooltip("Extra room for each terraforming project finished.")]
        [Min(0)] public int perProject = 5;

        [Tooltip("What the player calls the room, for example \"oasis spots\".")]
        public string spotName = "spots";

        public BuildingLimit() { }

        public BuildingLimit(string buildingID, int count, int perProject, string spotName)
        {
            this.buildingID = buildingID;
            this.count = count;
            this.perProject = perProject;
            this.spotName = spotName;
        }
    }

    /*
    ┏━ PlanetRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  makes a planet type play differently: gift, hardship, twist as data
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id                                   string               signature buildings name it
    ┃      displayName                          string
    ┃      twist                                string               one line
    ┃      effects                              List<ColonyEffect>   the gift and the hardship
    ┃      plots, plotsPerLevel                 int                  0 = no plot limit
    ┃      plotName                             string               "plots"
    ┃      limits                               List<BuildingLimit>
    ┃      dayMinutes, nightMinutes             float                0 = no nights
    ┃      nightSunlight                        float                1, 0 to 1 of day Sunlight
    ┃      groundColor, skyColor, planetColor   Color                before terraforming
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Plain                           →  PlanetRules, Meadow, no twist
    ┃      IsNightAt(double)               →  bool
    ┃      GetSecondsToNextChange(double)  →  double, infinity with no nights
    ┃      FindLimit(string)               →  BuildingLimit
    ┃      CreateDefaults()                →  List<PlanetRules>
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DriftSettings.planetTypes   serialized in the asset
    */
    [Serializable]
    public class PlanetRules
    {
        public string id;

        public string displayName;

        [Tooltip("One line on the twist, shown when arriving and on the planet card.")]
        [TextArea] public string twist;

        [Tooltip("Lasting changes for every colony on this kind of planet: the gift and the hardship.")]
        public List<ColonyEffect> effects = new List<ColonyEffect>();

        [Header("Building plots (0 = no limit)")]
        [Tooltip("How many different kinds of building fit at the start. The Landing Pod doesn't take one.")]
        [Min(0)] public int plots;

        [Tooltip("Extra plots for each colony level reached.")]
        [Min(0)] public int plotsPerLevel;

        [Tooltip("What the player calls a plot here, for example \"island plots\".")]
        public string plotName = "plots";

        [Header("Building limits")]
        public List<BuildingLimit> limits = new List<BuildingLimit>();

        [Header("Long nights (0 day minutes = no night)")]
        [Min(0)] public float dayMinutes;
        [Min(0)] public float nightMinutes;

        [Tooltip("How much Sunlight buildings make at night, as a fraction of the day (0.2 = 20%).")]
        [Range(0, 1)] public float nightSunlight = 1f;

        [Header("Look")]
        [Tooltip("The bare ground before terraforming.")]
        public Color groundColor = new Color(0.66f, 0.45f, 0.32f);

        [Tooltip("The sky before Fresh Air.")]
        public Color skyColor = new Color(0.25f, 0.62f, 0.85f);

        [Tooltip("The planet on the zoomed-out maps.")]
        public Color planetColor = new Color(0.55f, 0.7f, 0.45f);

        public PlanetRules() { }

        public PlanetRules(string id, string displayName, string twist, params ColonyEffect[] effects)
        {
            this.id = id;
            this.displayName = displayName;
            this.twist = twist;
            this.effects = new List<ColonyEffect>(effects ?? Array.Empty<ColonyEffect>());
        }

        public static PlanetRules Plain => new PlanetRules("meadow", "Meadow", "No twist. A gentle place to learn the ropes.");

        public bool HasNight => dayMinutes > 0 && nightMinutes > 0 && nightSunlight < 1f;

        public double DaySeconds => Math.Max(0, dayMinutes) * 60.0;
        public double NightSeconds => Math.Max(0, nightMinutes) * 60.0;

        public bool IsNightAt(double seconds)
        {
            if (!HasNight)
            {
                return false;
            }

            double cycle = DaySeconds + NightSeconds;
            return seconds % cycle >= DaySeconds;
        }

        public double GetSecondsToNextChange(double seconds)
        {
            if (!HasNight)
            {
                return double.PositiveInfinity;
            }

            double cycle = DaySeconds + NightSeconds;
            double timeInCycle = seconds % cycle;
            return timeInCycle < DaySeconds ? DaySeconds - timeInCycle : cycle - timeInCycle;
        }

        public BuildingLimit FindLimit(string buildingID)
        {
            if (limits == null)
            {
                return null;
            }

            foreach (BuildingLimit limit in limits)
            {
                if (limit != null && limit.buildingID == buildingID)
                {
                    return limit;
                }
            }

            return null;
        }

        /*
        ┌─ PlanetRules ───────────────────────────────────
        │  makes the seed planet types in their order
        ├─ example ───────────────────────────────────────
        │      ()  →  Meadow, Frost Moon, Desert, Archipelago
        */
        public static List<PlanetRules> CreateDefaults()
        {
            PlanetRules meadow = Plain;
            meadow.groundColor = new Color(0.66f, 0.45f, 0.32f);
            meadow.skyColor = new Color(0.25f, 0.62f, 0.85f);
            meadow.planetColor = new Color(0.55f, 0.72f, 0.45f);

            PlanetRules frost = new PlanetRules("frost_moon", "Frost Moon",
                "Long nights: every few minutes the sun sets, and Sunlight drops to a fifth. Warm Lanterns and Sun Batteries glow through the dark.",
                new ColonyEffect(EffectKind.ResourceOutput, 0.6, ResourceType.Water),
                new ColonyEffect(EffectKind.ResourceOutput, -0.25, ResourceType.Sunlight))
            {
                dayMinutes = 3,
                nightMinutes = 2,
                nightSunlight = 0.2f,
                groundColor = new Color(0.78f, 0.86f, 0.92f),
                skyColor = new Color(0.6f, 0.5f, 0.35f),
                planetColor = new Color(0.75f, 0.86f, 0.95f),
            };

            PlanetRules desert = new PlanetRules("desert", "Desert",
                "The oasis: Dew Collectors only work on oasis spots. You start with 6, and each terraforming project opens 6 more.",
                new ColonyEffect(EffectKind.ResourceOutput, 0.6, ResourceType.Sunlight),
                new ColonyEffect(EffectKind.ResourceOutput, -0.35, ResourceType.Water))
            {
                limits = new List<BuildingLimit> { new BuildingLimit("dew_collector", 6, 6, "oasis spots") },
                groundColor = new Color(0.9f, 0.72f, 0.42f),
                skyColor = new Color(0.18f, 0.5f, 0.9f),
                planetColor = new Color(0.93f, 0.76f, 0.45f),
            };

            PlanetRules archipelago = new PlanetRules("archipelago", "Archipelago",
                "Islands: only so many kinds of building fit. You start with 5 plots and each colony level raises a new island with 2 more.",
                new ColonyEffect(EffectKind.ResourceOutput, 0.4, ResourceType.Harvest),
                new ColonyEffect(EffectKind.ResourceOutput, -0.4, ResourceType.Ore))
            {
                plots = 5,
                plotsPerLevel = 2,
                plotName = "island plots",
                groundColor = new Color(0.86f, 0.8f, 0.6f),
                skyColor = new Color(0.45f, 0.48f, 0.5f),
                planetColor = new Color(0.35f, 0.65f, 0.85f),
            };

            return new List<PlanetRules> { meadow, frost, desert, archipelago };
        }
    }
}
