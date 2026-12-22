/*
╔═ ColonyHappinessTests.cs ═════════════════════════════════════════════════════════════
║  tests · economy
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.Economy;
using Driftward.Save;
using Driftward.UI;
using NUnit.Framework;

namespace Driftward.Tests
{
    // Checks for Happiness: social buildings raise it, Water and Harvest
    // shortages lower it, and it scales what colonists earn.
    public class ColonyHappinessTests
    {
        private static ResourceAmount A(ResourceType r, double amount) => new ResourceAmount(r, amount);

        private static List<ResourceAmount> L(params ResourceAmount[] items) => new List<ResourceAmount>(items);

        private static BuildingDefinition B(string id, string name, double cost, List<ResourceAmount> uses, List<ResourceAmount> makes,
            double credits = 0, bool happy = false, double cheers = 0) =>
            new BuildingDefinition
            {
                id = id, displayName = name, baseCost = cost, costGrowth = 1.15, uses = uses, makes = makes,
                creditsPerSecond = credits, happinessAffectsIncome = happy, cheers = cheers,
            };

        // Landing Pod, then Sun Catcher -> Dew Collector -> Garden Dome -> Cozy Home, and a Campfire.
        private static List<BuildingDefinition> Colony() => new List<BuildingDefinition>
        {
            new BuildingDefinition { id = "pod", displayName = "Landing Pod", purchasable = false, startingCount = 1, creditsPerSecond = 3 },
            B("sun", "Sun Catcher", 10, L(), L(A(ResourceType.Sunlight, 4))),
            B("dew", "Dew Collector", 20, L(A(ResourceType.Sunlight, 2)), L(A(ResourceType.Water, 3))),
            B("garden", "Garden Dome", 45, L(A(ResourceType.Sunlight, 2), A(ResourceType.Water, 2)), L(A(ResourceType.Harvest, 3))),
            B("home", "Cozy Home", 120, L(A(ResourceType.Water, 1), A(ResourceType.Harvest, 2)), L(A(ResourceType.Colonists, 4)), 4, happy: true),
            B("campfire", "Campfire", 400, L(A(ResourceType.Harvest, 2)), L(), cheers: 12),
        };

        private static ColonyEconomyModel Model(List<BuildingDefinition> roster, double credits, params (string id, int count)[] counts) =>
            Model(roster, null, credits, counts);

        private static ColonyEconomyModel Model(List<BuildingDefinition> roster, HappinessSettings happiness, double credits, params (string id, int count)[] counts)
        {
            BuildingRules rules = new BuildingRules(3, new[] { 25, 50, 100, 200 }, happiness);
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings { startingCredits = credits }, roster, rules);
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = credits };
            foreach ((string id, int count) in counts)
            {
                data.buildings.Add(new BuildingSaveEntry { id = id, count = count });
            }

            model.LoadFrom(data);
            return model;
        }

        // 12 colonists in 3 homes, everything well fed. Without a Campfire.
        private static (string, int)[] TwelveColonists => new[] { ("sun", 10), ("dew", 4), ("garden", 4), ("home", 3) };

        [Test]
        public void With_no_colonists_happiness_is_the_starting_50_percent()
        {
            ColonyEconomyModel model = Model(Colony(), 50);
            Assert.That(model.Population, Is.EqualTo(0));
            Assert.That(model.Happiness, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(model.IncomeMultiplier, Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void Fed_colonists_with_nothing_to_do_are_50_percent_happy_and_earn_normally()
        {
            ColonyEconomyModel model = Model(Colony(), 0, TwelveColonists);
            Assert.That(model.Population, Is.EqualTo(12).Within(1e-9));
            Assert.That(model.Happiness, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(model.CreditsPerSecond, Is.EqualTo(3 + 3 * 4).Within(1e-9));
        }

        [Test]
        public void A_campfire_for_everyone_makes_them_100_percent_happy_and_earn_half_as_much_again()
        {
            ColonyEconomyModel model = Model(Colony(), 0, ("sun", 10), ("dew", 4), ("garden", 4), ("home", 3), ("campfire", 1));
            Assert.That(model.Cheer, Is.EqualTo(12).Within(1e-9));
            Assert.That(model.Happiness, Is.EqualTo(1).Within(1e-9));
            Assert.That(model.IncomeMultiplier, Is.EqualTo(1.5).Within(1e-9));
            // The Landing Pod's 3 credits aren't colonist income, so they don't change.
            Assert.That(model.CreditsPerSecond, Is.EqualTo(3 + 12 * 1.5).Within(1e-9));
        }

        [Test]
        public void A_campfire_for_half_the_colonists_gives_75_percent()
        {
            // 24 colonists, 12 cheered.
            ColonyEconomyModel model = Model(Colony(), 0, ("sun", 6), ("dew", 6), ("garden", 5), ("home", 6), ("campfire", 1));
            Assert.That(model.Population, Is.EqualTo(24).Within(1e-9));
            Assert.That(model.GetSatisfaction(ResourceType.Water), Is.EqualTo(1).Within(1e-9));
            Assert.That(model.GetSatisfaction(ResourceType.Harvest), Is.EqualTo(1).Within(1e-9));
            Assert.That(model.Happiness, Is.EqualTo(0.75).Within(1e-9));
            Assert.That(model.IncomeMultiplier, Is.EqualTo(1.25).Within(1e-9));
        }

        [Test]
        public void A_water_shortage_makes_colonists_unhappy_and_earn_less()
        {
            List<BuildingDefinition> roster = new List<BuildingDefinition>
            {
                B("well", "Well", 1, L(), L(A(ResourceType.Water, 1))),
                B("farm", "Farm", 1, L(), L(A(ResourceType.Harvest, 1))),
                B("home", "Home", 1, L(A(ResourceType.Water, 2), A(ResourceType.Harvest, 1)), L(A(ResourceType.Colonists, 4)), 4, happy: true),
            };

            // Water is at 50%, so the home runs at half speed and Happiness drops by a quarter.
            ColonyEconomyModel model = Model(roster, 0, ("well", 1), ("farm", 1), ("home", 1));
            Assert.That(model.Population, Is.EqualTo(2).Within(1e-9));
            Assert.That(model.Happiness, Is.EqualTo(0.25).Within(1e-9));
            Assert.That(model.IncomeMultiplier, Is.EqualTo(0.75).Within(1e-9));
            Assert.That(model.CreditsPerSecond, Is.EqualTo(4 * 0.5 * 0.75).Within(1e-9));
        }

        [Test]
        public void Happiness_never_goes_below_zero()
        {
            // Homes with no Water or Harvest at all.
            ColonyEconomyModel model = Model(Colony(), 0, ("home", 3));
            Assert.That(model.Happiness, Is.EqualTo(0));
            Assert.That(model.IncomeMultiplier, Is.EqualTo(0.5).Within(1e-9));
        }

        [Test]
        public void Happiness_stops_at_the_cap()
        {
            HappinessSettings settings = new HappinessSettings { cap = 0.8 };
            ColonyEconomyModel model = Model(Colony(), settings, 0, ("sun", 10), ("dew", 4), ("garden", 4), ("home", 3), ("campfire", 1));
            Assert.That(model.Happiness, Is.EqualTo(0.8).Within(1e-9));
            Assert.That(model.IncomeMultiplier, Is.EqualTo(1.3).Within(1e-9));
        }

        [Test]
        public void Previewing_a_campfire_shows_its_extra_income_and_changes_nothing()
        {
            ColonyEconomyModel model = Model(Colony(), 0, TwelveColonists);
            double before = model.CreditsPerSecond;
            Assert.That(model.PreviewCreditsPerSecondGain(5), Is.EqualTo(12 * 0.5).Within(1e-9));
            Assert.That(model.CreditsPerSecond, Is.EqualTo(before).Within(1e-9));
            Assert.That(model.GetOwned(5), Is.EqualTo(0));
        }

        [Test]
        public void The_goal_line_suggests_another_campfire_when_it_pays_best()
        {
            // 24 colonists and one Campfire. Another Campfire adds 6 credits/sec
            // for 460; with homes this pricey, another home adds 5 for 2,313.
            List<BuildingDefinition> roster = Colony();
            roster[4].baseCost = 1000;
            ColonyEconomyModel model = Model(roster, 0, ("sun", 6), ("dew", 6), ("garden", 5), ("home", 6), ("campfire", 1));
            ColonyGoal goal = ColonyGoals.Next(model);
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.EarnMore));
            Assert.That(goal.Text, Is.EqualTo("Goal: build another Campfire to cheer up your colonists."));
        }

        [Test]
        public void A_campfire_row_explains_itself()
        {
            Assert.That(BuildingRow.FlowLine(Colony()[5]), Is.EqualTo("Uses 2 Harvest  ->  Cheers up 12 colonists each"));
            ColonyEconomyModel model = Model(Colony(), 0, TwelveColonists);
            Assert.That(BuildingRow.NeededByLine(model, 5), Is.EqualTo("Raises Happiness, so colonists earn more"));
        }

        [Test]
        public void The_population_line_shows_crew_and_happiness()
        {
            ColonyEconomyModel model = Model(Colony(), 0, ("sun", 10), ("dew", 4), ("garden", 4), ("home", 3), ("campfire", 1));
            Assert.That(ColonyHUD.PopulationLine(model), Is.EqualTo("Population 12   <color=#1E8A3E>Happiness 100% (x1.50 income)</color>"));

            List<BuildingDefinition> roster = Colony();
            roster.Add(B("quarry", "Pebble Quarry", 10, L(A(ResourceType.Colonists, 20)), L(A(ResourceType.Ore, 5))));
            model = Model(roster, 0, ("sun", 10), ("dew", 4), ("garden", 4), ("home", 3), ("quarry", 1));
            Assert.That(ColonyHUD.PopulationLine(model),
                Is.EqualTo("Population 12 <color=#C62828>(20 at work)</color>   <color=#B26A00>Happiness 50% (x1.00 income)</color>"));
        }

        [Test]
        public void Version_2_saves_keep_their_buildings_under_the_new_names()
        {
            List<BuildingDefinition> roster = Colony();
            roster[1].id = "sun_catcher";
            roster[4].id = "cozy_home";
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), roster);
            ColonySaveData data = new ColonySaveData { version = 2, credits = 100 };
            data.buildings.Add(new BuildingSaveEntry { id = "solar_panel", count = 5 });
            data.buildings.Add(new BuildingSaveEntry { id = "hab_dome", count = 2 });
            data.buildings.Add(new BuildingSaveEntry { id = "fusion_reactor", count = 3 });
            model.LoadFrom(data);

            Assert.That(model.GetOwned(1), Is.EqualTo(5));
            Assert.That(model.GetOwned(4), Is.EqualTo(2));
            Assert.That(model.Credits, Is.EqualTo(100).Within(1e-9));
        }

        [TestCase("solar_panel", "sun_catcher")]
        [TestCase("ice_extractor", "dew_collector")]
        [TestCase("hydroponics_farm", "garden_dome")]
        [TestCase("hab_dome", "cozy_home")]
        [TestCase("ore_drill", "pebble_quarry")]
        [TestCase("cargo_launcher", "trading_post")]
        [TestCase("spaceport", "spaceport")]
        public void Old_building_ids_map_to_new_ones(string oldId, string newId)
        {
            Assert.That(ColonyEconomyModel.Version2Id(oldId), Is.EqualTo(newId));
        }
    }
}
