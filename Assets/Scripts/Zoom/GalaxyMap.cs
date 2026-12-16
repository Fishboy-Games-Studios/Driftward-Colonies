using System;
using System.Collections.Generic;
using Driftward.Drift;
using Driftward.Economy;
using UnityEngine;

namespace Driftward.Zoom
{
    /// <summary>How far the player has pulled back from their colony.</summary>
    public enum ZoomLevel
    {
        Colony = 0,
        Planet = 1,
        Galaxy = 2,
    }

    /// <summary>Where a planet sits on the drift path, relative to the colony being played.</summary>
    public enum StopKind
    {
        Past,
        Current,
        Ahead,
    }

    /// <summary>One planet on the galaxy map.</summary>
    public sealed class GalaxyStop
    {
        public GalaxyStop(int planetIndex, string name, StopKind kind, int levelReached, string levelName, int projectsDone, int projectCount, bool known)
        {
            PlanetIndex = planetIndex;
            Name = name;
            Kind = kind;
            LevelReached = levelReached;
            LevelName = levelName;
            ProjectsDone = projectsDone;
            ProjectCount = projectCount;
            Known = known;
        }

        public int PlanetIndex { get; }
        public string Name { get; }
        public StopKind Kind { get; }

        /// <summary>The colony level reached there (past) or now (current). 0 for planets ahead.</summary>
        public int LevelReached { get; }

        public string LevelName { get; }
        public int ProjectsDone { get; }
        public int ProjectCount { get; }

        /// <summary>False for planets ahead that the star charts haven't mapped yet: shown as "?".</summary>
        public bool Known { get; }

        /// <summary>How terraformed the planet is, 0 to 1.</summary>
        public float Terraformed => ProjectCount <= 0 ? 0f : Mathf.Clamp01((float)ProjectsDone / ProjectCount);
    }

    /// <summary>
    /// The zoom steps and the galaxy map, kept free of scenes and UI so they
    /// can be tested. Planets follow a set path (DriftSettings.PlanetName) and
    /// the path never ends; the map shows the planets already settled, the
    /// current one, and a few ahead. Studying Star Charts (galaxy_map) maps
    /// more of the path ahead.
    /// </summary>
    public static class GalaxyMap
    {
        /// <summary>The research unlock that charts more planets ahead.</summary>
        public const string ChartsUnlock = "galaxy_map";

        /// <summary>Planets ahead shown by name before Star Charts.</summary>
        public const int KnownAhead = 1;

        /// <summary>Planets ahead shown by name once Star Charts is studied.</summary>
        public const int KnownAheadWithCharts = 4;

        /// <summary>Planets ahead drawn on the map, named or not.</summary>
        public const int DrawnAhead = 4;

        /// <summary>Past colonies drawn on the map; older ones are summed up in one line.</summary>
        public const int MaxPastShown = 6;

        public static ZoomLevel Out(ZoomLevel level) => level == ZoomLevel.Galaxy ? ZoomLevel.Galaxy : level + 1;

        public static ZoomLevel In(ZoomLevel level) => level == ZoomLevel.Colony ? ZoomLevel.Colony : level - 1;

        public static int AheadKnown(bool hasCharts) => hasCharts ? KnownAheadWithCharts : KnownAhead;

        /// <summary>
        /// The stops to draw, oldest first: up to MaxPastShown past colonies,
        /// the current colony, then DrawnAhead planets ahead.
        /// </summary>
        public static List<GalaxyStop> Build(DriftProgress drift, ColonyEconomyModel model, bool hasCharts)
        {
            var stops = new List<GalaxyStop>();
            if (drift == null)
            {
                return stops;
            }

            int projectCount = model != null ? model.ProjectCount : 0;
            IReadOnlyList<PastColony> past = drift.PastColonies;
            for (int i = Math.Max(0, past.Count - MaxPastShown); i < past.Count; i++)
            {
                PastColony p = past[i];
                stops.Add(new GalaxyStop(p.PlanetIndex, p.PlanetName, StopKind.Past, p.LevelReached, LevelName(model, p.LevelReached),
                    p.ProjectsDone, projectCount, true));
            }

            int level = model != null ? model.Level : 0;
            stops.Add(new GalaxyStop(drift.PlanetIndex, drift.PlanetName, StopKind.Current, level, LevelName(model, level),
                model != null ? model.ProjectsDone : 0, projectCount, true));

            int known = AheadKnown(hasCharts);
            for (int i = 1; i <= DrawnAhead; i++)
            {
                int index = drift.PlanetIndex + i;
                stops.Add(new GalaxyStop(index, drift.Settings.PlanetName(index), StopKind.Ahead, 0, "", 0, projectCount, i <= known));
            }

            return stops;
        }

        /// <summary>Past colonies too old to draw.</summary>
        public static int HiddenPast(DriftProgress drift) => drift == null ? 0 : Math.Max(0, drift.PastColonies.Count - MaxPastShown);

        /// <summary>
        /// Where each stop sits in a box of the given size, centered on 0: a
        /// path that winds from the bottom (oldest) to the top (furthest ahead).
        /// </summary>
        public static List<Vector2> Layout(int count, Vector2 size)
        {
            var points = new List<Vector2>(count);
            if (count <= 0)
            {
                return points;
            }

            float step = count == 1 ? 0 : size.y / (count - 1);
            for (int i = 0; i < count; i++)
            {
                float y = count == 1 ? 0 : -size.y / 2 + i * step;
                float x = Mathf.Sin(i * 1.3f) * size.x * 0.32f;
                points.Add(new Vector2(x, y));
            }

            return points;
        }

        /// <summary>A short name for how far terraforming has come.</summary>
        public static string StageName(int projectsDone, int projectCount)
        {
            if (projectCount <= 0 || projectsDone <= 0)
            {
                return "Bare dust";
            }

            if (projectsDone >= projectCount)
            {
                return "A living world";
            }

            float f = (float)projectsDone / projectCount;
            return f < 0.34f ? "First breaths" : f < 0.67f ? "Turning green" : "Nearly alive";
        }

        private static readonly Color Dust = new Color(0.72f, 0.48f, 0.33f);
        private static readonly Color Soil = new Color(0.5f, 0.42f, 0.3f);
        private static readonly Color Green = new Color(0.36f, 0.62f, 0.33f);
        private static readonly Color Ocean = new Color(0.27f, 0.56f, 0.72f);

        /// <summary>The planet's color: dusty orange when bare, through soil and green, to blue-green when alive.</summary>
        public static Color PlanetColor(float terraformed)
        {
            terraformed = Mathf.Clamp01(terraformed);
            if (terraformed < 0.34f)
            {
                return Color.Lerp(Dust, Soil, terraformed / 0.34f);
            }

            if (terraformed < 0.67f)
            {
                return Color.Lerp(Soil, Green, (terraformed - 0.34f) / 0.33f);
            }

            return Color.Lerp(Green, Ocean, (terraformed - 0.67f) / 0.33f);
        }

        /// <summary>The line shown under a stop on the map.</summary>
        public static string StopLabel(GalaxyStop stop)
        {
            switch (stop.Kind)
            {
                case StopKind.Past:
                    return $"{stop.Name}\n{stop.LevelName}";
                case StopKind.Current:
                    return $"{stop.Name} (you are here)\n{stop.LevelName}";
                default:
                    return stop.Known ? $"{stop.Name}\nAhead" : "???\nUncharted";
            }
        }

        /// <summary>The details shown when a stop is tapped.</summary>
        public static string StopDetails(GalaxyStop stop, PastColony past)
        {
            switch (stop.Kind)
            {
                case StopKind.Past:
                    string time = past != null ? $", {FormatMinutes(past.SecondsPlayed)} played" : "";
                    return $"{stop.Name}: reached {stop.LevelName}, {stop.ProjectsDone}/{stop.ProjectCount} terraform projects{time}. " +
                           "Its colonists still help every colony after it.";
                case StopKind.Current:
                    return $"{stop.Name}: your colony now. {stop.LevelName}, {StageName(stop.ProjectsDone, stop.ProjectCount)} " +
                           $"({stop.ProjectsDone}/{stop.ProjectCount} terraform projects).";
                default:
                    return stop.Known
                        ? $"{stop.Name}: a future stop on the drift. The path goes on forever."
                        : "Uncharted. Study Star Charts in the Research Lab to map more of the path ahead.";
            }
        }

        private static string FormatMinutes(double seconds)
        {
            int minutes = (int)Math.Round(seconds / 60);
            return minutes < 60 ? $"{minutes}m" : minutes % 60 == 0 ? $"{minutes / 60}h" : $"{minutes / 60}h {minutes % 60}m";
        }

        private static string LevelName(ColonyEconomyModel model, int level) => model != null ? model.GetLevel(level).displayName : $"Level {level + 1}";
    }
}
