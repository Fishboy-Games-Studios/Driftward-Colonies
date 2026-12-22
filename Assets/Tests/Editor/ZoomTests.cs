/*
╔═ ZoomTests.cs ════════════════════════════════════════════════════════════════════════
║  tests · zoom
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Linq;
using Driftward.Drift;
using Driftward.Economy;
using Driftward.Research;
using Driftward.Save;
using Driftward.UI;
using Driftward.Zoom;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Driftward.Tests
{
    /*
    ┏━ ZoomTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks zooming from colony to planet to galaxy map
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class ZoomTests
    {
        private const string CatalogPath = "Assets/Data/BuildingCatalog.asset";

        private DriftSettings settings;

        [SetUp]
        public void SetUp()
        {
            settings = DriftSettings.Create(2, new[] { "Alpha", "Beta", "Gamma" }, DriftSettings.CreateDefaultLeaders());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(settings);
        }

        private static ColonyEconomyModel MakeColony(int level, int projects = 0, bool running = false, double progress = 0)
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), catalog.Buildings, catalog.Rules);
            model.LoadFrom(new ColonySaveData
            {
                version = ColonySaveData.CurrentVersion, credits = 100, level = level, projectsDone = projects,
                isProjectRunning = running, projectProgress = progress, secondsPlayed = 3600,
            });
            return model;
        }

        // ─── zoom steps ──────────────────────────────────────────────────

        [Test]
        public void Zooming_out_goes_colony_planet_galaxy_and_stops()
        {
            Assert.That(GalaxyMap.GetOuterLevel(ZoomLevel.Colony), Is.EqualTo(ZoomLevel.Planet));
            Assert.That(GalaxyMap.GetOuterLevel(ZoomLevel.Planet), Is.EqualTo(ZoomLevel.Galaxy));
            Assert.That(GalaxyMap.GetOuterLevel(ZoomLevel.Galaxy), Is.EqualTo(ZoomLevel.Galaxy));
        }

        [Test]
        public void Zooming_in_goes_galaxy_planet_colony_and_stops()
        {
            Assert.That(GalaxyMap.GetInnerLevel(ZoomLevel.Galaxy), Is.EqualTo(ZoomLevel.Planet));
            Assert.That(GalaxyMap.GetInnerLevel(ZoomLevel.Planet), Is.EqualTo(ZoomLevel.Colony));
            Assert.That(GalaxyMap.GetInnerLevel(ZoomLevel.Colony), Is.EqualTo(ZoomLevel.Colony));
        }

        // ─── galaxy map ──────────────────────────────────────────────────

        [Test]
        public void A_first_colony_shows_itself_and_the_planets_ahead()
        {
            DriftProgress drift = new DriftProgress(settings);
            System.Collections.Generic.List<GalaxyStop> stops = GalaxyMap.Build(drift, MakeColony(1), false);

            Assert.That(stops.Count, Is.EqualTo(1 + GalaxyMap.DrawnAhead));
            Assert.That(stops[0].Kind, Is.EqualTo(StopKind.Current));
            Assert.That(stops[0].Name, Is.EqualTo("Alpha"));
            Assert.That(stops.Skip(1).All(s => s.Kind == StopKind.Ahead), Is.True);
            Assert.That(stops[1].Name, Is.EqualTo("Beta"));
        }

        [Test]
        public void Without_star_charts_only_the_next_planet_is_named()
        {
            System.Collections.Generic.List<GalaxyStop> stops = GalaxyMap.Build(new DriftProgress(settings), MakeColony(1), false);
            System.Collections.Generic.List<GalaxyStop> ahead = stops.Where(s => s.Kind == StopKind.Ahead).ToList();

            Assert.That(ahead.Count(s => s.IsKnown), Is.EqualTo(GalaxyMap.KnownAhead));
            Assert.That(ahead[0].IsKnown, Is.True);
            Assert.That(GalaxyMap.StopLabel(ahead[1]), Does.StartWith("???"));
        }

        [Test]
        public void Star_charts_name_more_of_the_path_ahead()
        {
            System.Collections.Generic.List<GalaxyStop> stops = GalaxyMap.Build(new DriftProgress(settings), MakeColony(1), true);

            Assert.That(stops.Count(s => s.Kind == StopKind.Ahead && s.IsKnown), Is.EqualTo(GalaxyMap.KnownAheadWithCharts));
            Assert.That(GalaxyMap.KnownAheadWithCharts, Is.GreaterThan(GalaxyMap.KnownAhead));
        }

        [Test]
        public void Star_charts_in_the_research_lab_carry_the_galaxy_map_unlock()
        {
            ResearchSettings research = ResearchSettings.CreateDefault();
            try
            {
                Assert.That(research.Items.Any(i => i.unlock == GalaxyMap.ChartsUnlock), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(research);
            }
        }

        [Test]
        public void Past_colonies_show_in_path_order_with_the_level_they_reached()
        {
            DriftProgress drift = new DriftProgress(settings);
            Assert.That(drift.TryDrift(MakeColony(3, 2), null), Is.True);
            Assert.That(drift.TryDrift(MakeColony(2, 1), null), Is.True);

            ColonyEconomyModel now = MakeColony(1);
            System.Collections.Generic.List<GalaxyStop> stops = GalaxyMap.Build(drift, now, false);

            Assert.That(stops.Select(s => s.Kind).Take(3), Is.EqualTo(new[] { StopKind.Past, StopKind.Past, StopKind.Current }));
            Assert.That(stops.Select(s => s.Name).Take(4), Is.EqualTo(new[] { "Alpha", "Beta", "Gamma", "Alpha II" }));
            Assert.That(stops[0].LevelReached, Is.EqualTo(3));
            Assert.That(stops[0].LevelName, Is.EqualTo(now.GetLevel(3).displayName));
            Assert.That(stops[0].ProjectsDone, Is.EqualTo(2));
            Assert.That(stops[1].LevelReached, Is.EqualTo(2));
        }

        [Test]
        public void The_path_is_endless_and_names_repeat_with_a_numeral()
        {
            DriftProgress drift = new DriftProgress(settings);
            for (int i = 0; i < 5; i++)
            {
                drift.TryDrift(MakeColony(2), null);
            }

            System.Collections.Generic.List<GalaxyStop> stops = GalaxyMap.Build(drift, MakeColony(1), true);
            GalaxyStop last = stops.Last();

            Assert.That(last.PlanetIndex, Is.EqualTo(5 + GalaxyMap.DrawnAhead));
            Assert.That(last.Name, Is.EqualTo(settings.GetPlanetName(last.PlanetIndex)));
            Assert.That(stops.Single(s => s.Kind == StopKind.Current).Name, Is.EqualTo("Gamma II"));
        }

        [Test]
        public void Very_old_colonies_are_summed_up_not_drawn()
        {
            DriftProgress drift = new DriftProgress(settings);
            for (int i = 0; i < GalaxyMap.MaxPastShown + 3; i++)
            {
                drift.TryDrift(MakeColony(2), null);
            }

            System.Collections.Generic.List<GalaxyStop> stops = GalaxyMap.Build(drift, MakeColony(1), false);

            Assert.That(stops.Count(s => s.Kind == StopKind.Past), Is.EqualTo(GalaxyMap.MaxPastShown));
            Assert.That(GalaxyMap.GetHiddenPastCount(drift), Is.EqualTo(3));
            Assert.That(stops[0].PlanetIndex, Is.EqualTo(3), "the oldest drawn colony is the fourth one");
        }

        [Test]
        public void No_drift_data_means_an_empty_map()
        {
            Assert.That(GalaxyMap.Build(null, MakeColony(1), false), Is.Empty);
            Assert.That(GalaxyMap.GetHiddenPastCount(null), Is.EqualTo(0));
        }

        [Test]
        public void The_map_winds_from_the_bottom_to_the_top_inside_its_box()
        {
            Vector2 size = new Vector2(760, 1060);
            System.Collections.Generic.List<Vector2> points = GalaxyMap.BuildLayout(11, size);

            Assert.That(points.Count, Is.EqualTo(11));
            for (int i = 0; i < points.Count; i++)
            {
                Assert.That(Mathf.Abs(points[i].x), Is.LessThanOrEqualTo(size.x / 2));
                Assert.That(Mathf.Abs(points[i].y), Is.LessThanOrEqualTo(size.y / 2 + 0.01f));
                if (i > 0)
                {
                    Assert.That(points[i].y, Is.GreaterThan(points[i - 1].y));
                }
            }

            Assert.That(GalaxyMap.BuildLayout(1, size)[0], Is.EqualTo(Vector2.zero));
            Assert.That(GalaxyMap.BuildLayout(0, size), Is.Empty);
        }

        // ─── text ────────────────────────────────────────────────────────

        [Test]
        public void Uncharted_planets_point_to_star_charts()
        {
            System.Collections.Generic.List<GalaxyStop> stops = GalaxyMap.Build(new DriftProgress(settings), MakeColony(1), false);
            GalaxyStop uncharted = stops.First(s => !s.IsKnown);

            Assert.That(GalaxyMap.StopDetails(uncharted, null), Does.Contain("Star Charts"));
            Assert.That(GalaxyMap.StopLabel(stops[0]), Does.Contain("you are here"));
        }

        [Test]
        public void Past_colony_details_tell_its_story()
        {
            DriftProgress drift = new DriftProgress(settings);
            drift.TryDrift(MakeColony(3, 2), null);
            GalaxyStop first = GalaxyMap.Build(drift, MakeColony(1), false)[0];

            string text = GalaxyMap.StopDetails(first, drift.PastColonies[0]);

            Assert.That(text, Does.Contain("Alpha"));
            Assert.That(text, Does.Contain(first.LevelName));
            Assert.That(text, Does.Contain($"2/{first.ProjectCount}"));
            Assert.That(text, Does.Contain("1h played"));
        }

        // ─── planet view ─────────────────────────────────────────────────

        [Test]
        public void Terraform_stage_names_follow_progress()
        {
            Assert.That(GalaxyMap.GetStageName(0, 6), Is.EqualTo("Bare dust"));
            Assert.That(GalaxyMap.GetStageName(1, 6), Is.EqualTo("First breaths"));
            Assert.That(GalaxyMap.GetStageName(3, 6), Is.EqualTo("Turning green"));
            Assert.That(GalaxyMap.GetStageName(5, 6), Is.EqualTo("Nearly alive"));
            Assert.That(GalaxyMap.GetStageName(6, 6), Is.EqualTo("A living world"));
            Assert.That(GalaxyMap.GetStageName(0, 0), Is.EqualTo("Bare dust"));
        }

        [Test]
        public void The_planet_turns_from_dust_to_green_and_blue()
        {
            Color bare = GalaxyMap.GetPlanetColor(0);
            Color alive = GalaxyMap.GetPlanetColor(1);

            Assert.That(bare.r, Is.GreaterThan(bare.b), "bare planets are dusty orange");
            Assert.That(alive.b, Is.GreaterThan(alive.r), "living planets are blue-green");
            Assert.That(GalaxyMap.GetPlanetColor(0.5f).g, Is.GreaterThan(GalaxyMap.GetPlanetColor(0.5f).r), "half-way planets are green");
            Assert.That(GalaxyMap.GetPlanetColor(-1), Is.EqualTo(bare));
            Assert.That(GalaxyMap.GetPlanetColor(2), Is.EqualTo(alive));
        }

        [Test]
        public void The_planet_view_lists_every_terraform_project_with_its_state()
        {
            ColonyEconomyModel model = MakeColony(2, 1);
            string text = ZoomPanel.FormatProjectList(model);
            string[] lines = text.Split('\n');

            Assert.That(lines.Length, Is.EqualTo(model.ProjectCount));
            Assert.That(lines[0], Does.Contain("Done: " + model.GetProject(0).displayName));
            Assert.That(lines[1], Does.Contain("Next: " + model.GetProject(1).displayName));
            Assert.That(lines.Last(), Does.Contain("Later:"));
        }

        [Test]
        public void A_running_project_shows_its_percent()
        {
            ColonyEconomyModel model = MakeColony(2, 1, true, 0);
            string line = ZoomPanel.FormatProjectList(model).Split('\n')[1];

            Assert.That(line, Does.Contain("Under way: " + model.GetProject(1).displayName));
            Assert.That(line, Does.Contain("0%"));
        }

        [Test]
        public void Terraformed_share_matches_projects_done()
        {
            ColonyEconomyModel model = MakeColony(2, 2);
            GalaxyStop now = GalaxyMap.Build(new DriftProgress(settings), model, false)[0];

            Assert.That(now.Terraformed, Is.EqualTo((float)2 / model.ProjectCount).Within(1e-5));
        }
    }
}
