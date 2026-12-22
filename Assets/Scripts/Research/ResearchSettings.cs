/*
╔═ ResearchSettings.cs ═════════════════════════════════════════════════════════════════
║  data · research
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      ResearchBranch     enum
║      ResearchItem       class
║      SpecialBuilding    class
║      ResearchSettings   ScriptableObject
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  Research Settings asset
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Economy;
using UnityEngine;

namespace Driftward.Research
{
    /*
    ┏━ ResearchBranch ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names the Research Lab's three branches
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Nature      0   unlocks the Seed Vault
    ┃      Community   1   unlocks a community building choice
    ┃      Discovery   2   unlocks the Observatory
    */
    public enum ResearchBranch
    {
        Nature = 0,
        Community = 1,
        Discovery = 2,
    }

    /*
    ┏━ ResearchItem ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes one research item: time, cost and effects
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id             string
    ┃      displayName    string
    ┃      description    string
    ┃      branch         ResearchBranch
    ┃      studyMinutes   float    5, min 0.1
    ┃      cost           double   credits to start, min 0
    ┃      effects        List<ColonyEffect>
    ┃      unlock         string   optional feature id, "galaxy_map"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ResearchSettings.items   serialized, studied in list order
    */
    [Serializable]
    public class ResearchItem
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public ResearchBranch branch;

        [Tooltip("Minutes of study at normal speed.")]
        [Min(0.1f)] public float studyMinutes = 5;

        [Tooltip("Credits paid to start studying it.")]
        [Min(0)] public double cost;

        public List<ColonyEffect> effects = new List<ColonyEffect>();

        [Tooltip("Optional feature this unlocks, for other systems to check (for example galaxy_map).")]
        public string unlock = "";

        public ResearchItem() { }

        public ResearchItem(string id, string displayName, ResearchBranch branch, float studyMinutes, double cost, string description,
            ColonyEffect[] effects, string unlock = "")
        {
            this.id = id;
            this.displayName = displayName;
            this.branch = branch;
            this.studyMinutes = studyMinutes;
            this.cost = cost;
            this.description = description;
            this.effects = new List<ColonyEffect>(effects ?? Array.Empty<ColonyEffect>());
            this.unlock = unlock ?? "";
        }

        public double StudySeconds => Math.Max(1, studyMinutes * 60.0);
    }

    /*
    ┏━ SpecialBuilding ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes a building a finished branch unlocks, with its bonus
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id            string   "seed_vault"
    ┃      displayName   string
    ┃      description   string
    ┃      effects       List<ColonyEffect>
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ResearchSettings   serialized in the asset
    */
    [Serializable]
    public class SpecialBuilding
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public List<ColonyEffect> effects = new List<ColonyEffect>();

        public SpecialBuilding() { }

        public SpecialBuilding(string id, string displayName, string description, params ColonyEffect[] effects)
        {
            this.id = id;
            this.displayName = displayName;
            this.description = description;
            this.effects = new List<ColonyEffect>(effects ?? Array.Empty<ColonyEffect>());
        }
    }

    /*
    ┏━ ResearchSettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  tunes the Research Lab: opening level, items, branch buildings
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ScriptableObject
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      requiredLevel       int                     1, min 0
    ┃      items               List<ResearchItem>      in study order per branch
    ┃      natureBuilding      SpecialBuilding         Seed Vault
    ┃      discoveryBuilding   SpecialBuilding         Observatory
    ┃      communityChoices    List<SpecialBuilding>   pick one
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetItemsInBranch(ResearchBranch)                            →  IEnumerable<ResearchItem>
    ┃      Find(string)                                                →  ResearchItem
    ┃      Create(int, IEnumerable<ResearchItem>, SpecialBuilding, …)  →  ResearchSettings
    ┃      CreateDefault()                                             →  ResearchSettings
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Assets > Create > Driftward > Research Settings   asset file
    */
    [CreateAssetMenu(menuName = "Driftward/Research Settings", fileName = "ResearchSettings")]
    public class ResearchSettings : ScriptableObject
    {
        [Tooltip("The colony level the Research Lab opens at, counting from 0 (Landing Pod). 1 is Outpost.")]
        [SerializeField, Min(0)] private int requiredLevel = 1;

        [Tooltip("Every research item. Within a branch they are studied in this order.")]
        [SerializeField] private List<ResearchItem> items = new List<ResearchItem>();

        [Tooltip("Unlocked by finishing Nature.")]
        [SerializeField] private SpecialBuilding natureBuilding = new SpecialBuilding();

        [Tooltip("Unlocked by finishing Discovery.")]
        [SerializeField] private SpecialBuilding discoveryBuilding = new SpecialBuilding();

        [Tooltip("Finishing Community lets the player build one of these in this colony.")]
        [SerializeField] private List<SpecialBuilding> communityChoices = new List<SpecialBuilding>();

        public int RequiredLevel => requiredLevel;
        public IReadOnlyList<ResearchItem> Items => items;
        public SpecialBuilding NatureBuilding => natureBuilding;
        public SpecialBuilding DiscoveryBuilding => discoveryBuilding;
        public IReadOnlyList<SpecialBuilding> CommunityChoices => communityChoices;

        public IEnumerable<ResearchItem> GetItemsInBranch(ResearchBranch branch) => items.Where(i => i != null && i.branch == branch);

        public ResearchItem Find(string id) => items.FirstOrDefault(i => i != null && i.id == id);

        public static ResearchSettings Create(int requiredLevel, IEnumerable<ResearchItem> items, SpecialBuilding nature,
            SpecialBuilding discovery, IEnumerable<SpecialBuilding> community)
        {
            ResearchSettings settings = CreateInstance<ResearchSettings>();
            settings.requiredLevel = requiredLevel;
            settings.items = new List<ResearchItem>(items ?? Array.Empty<ResearchItem>());
            settings.natureBuilding = nature ?? new SpecialBuilding();
            settings.discoveryBuilding = discovery ?? new SpecialBuilding();
            settings.communityChoices = new List<SpecialBuilding>(community ?? Array.Empty<SpecialBuilding>());
            return settings;
        }

        public static ResearchSettings CreateDefault() =>
            Create(1, CreateDefaultItems(), CreateDefaultNatureBuilding(), CreateDefaultDiscoveryBuilding(), CreateDefaultCommunityChoices());

        public static List<ResearchItem> CreateDefaultItems()
        {
            const ResearchBranch Nature = ResearchBranch.Nature, Community = ResearchBranch.Community, Discovery = ResearchBranch.Discovery;
            ColonyEffect E(EffectKind k, double amount, ResourceType resource = ResourceType.Sunlight) => new ColonyEffect(k, amount, resource);
            return new List<ResearchItem>
            {
                new ResearchItem("compost_beds", "Compost Beds", Nature, 1.5f, 100, "Kitchen scraps feed the fields.", new[] { E(EffectKind.ResourceOutput, 0.15, ResourceType.Harvest) }),
                new ResearchItem("rain_gardens", "Rain Gardens", Nature, 3, 300, "Every drop of rain finds a home.", new[] { E(EffectKind.ResourceOutput, 0.15, ResourceType.Water) }),
                new ResearchItem("fast_roots", "Fast Roots", Nature, 5, 1000, "Hardy roots that hold new soil.", new[] { E(EffectKind.ProjectSpeed, 0.15) }),
                new ResearchItem("wildlife_meadows", "Wildlife Meadows", Nature, 7, 3000, "Birds and bees move in.", new[] { E(EffectKind.Happiness, 0.05) }),
                new ResearchItem("living_soil", "Living Soil", Nature, 10, 9000, "The ground itself starts to help.",
                    new[] { E(EffectKind.ResourceOutput, 0.2, ResourceType.Harvest), E(EffectKind.ProjectSpeed, 0.1) }),

                new ResearchItem("shared_kitchens", "Shared Kitchens", Community, 1.5f, 100, "Dinner together every night.", new[] { E(EffectKind.Happiness, 0.04) }),
                new ResearchItem("bigger_homes", "Bigger Homes", Community, 3, 300, "Room for one more.",
                    new[] { E(EffectKind.ResourceOutput, 0.08, ResourceType.Colonists), E(EffectKind.Happiness, 0.02) }),
                new ResearchItem("town_meetings", "Town Meetings", Community, 5, 1000, "The council hears everyone.", new[] { E(EffectKind.CouncilBonus, 0.15) }),
                new ResearchItem("roomy_lofts", "Roomy Lofts", Community, 7, 3000, "Lofts above every workshop.",
                    new[] { E(EffectKind.ResourceOutput, 0.1, ResourceType.Colonists), E(EffectKind.Happiness, 0.03) }),
                new ResearchItem("council_hall", "Council Hall", Community, 10, 9000, "A proper home for the council.",
                    new[] { E(EffectKind.CouncilBonus, 0.2), E(EffectKind.Happiness, 0.03) }),

                new ResearchItem("sky_watching", "Sky Watching", Discovery, 1.5f, 100, "Someone always spots something.", new[] { E(EffectKind.MinigameFrequency, 0.1) }),
                new ResearchItem("crystal_lenses", "Crystal Lenses", Discovery, 3, 300, "Cut crystals sparkle brighter.", new[] { E(EffectKind.Crystals, 0.1) }),
                new ResearchItem("star_charts", "Star Charts", Discovery, 5, 1000, "Maps of the planets ahead.",
                    new[] { E(EffectKind.OfflineHours, 1) }, "galaxy_map"),
                new ResearchItem("lucky_finds", "Lucky Finds", Discovery, 7, 3000, "Pockets full of shiny things.", new[] { E(EffectKind.Crystals, 0.15) }),
                new ResearchItem("deep_survey", "Deep Survey", Discovery, 10, 9000, "Every rock has a story.",
                    new[] { E(EffectKind.MinigameFrequency, 0.15), E(EffectKind.Credits, 0.05) }),
            };
        }

        public static SpecialBuilding CreateDefaultNatureBuilding() => new SpecialBuilding("seed_vault", "Seed Vault",
            "Seeds from every planet, kept safe.", new ColonyEffect(EffectKind.ProjectSpeed, 0.25), new ColonyEffect(EffectKind.ResourceOutput, 0.1, ResourceType.Harvest));

        public static SpecialBuilding CreateDefaultDiscoveryBuilding() => new SpecialBuilding("observatory", "Observatory",
            "A big telescope on the hill.", new ColonyEffect(EffectKind.Crystals, 0.15), new ColonyEffect(EffectKind.MinigameFrequency, 0.15));

        public static List<SpecialBuilding> CreateDefaultCommunityChoices() => new List<SpecialBuilding>
        {
            new SpecialBuilding("festival_square", "Festival Square", "Music and lanterns every week.", new ColonyEffect(EffectKind.Happiness, 0.08)),
            new SpecialBuilding("town_library", "Town Library", "Quiet rooms full of books.", new ColonyEffect(EffectKind.ResearchSpeed, 0.3)),
            new SpecialBuilding("market_hall", "Market Hall", "Stalls, haggling and coin.", new ColonyEffect(EffectKind.Credits, 0.15)),
        };
    }
}
