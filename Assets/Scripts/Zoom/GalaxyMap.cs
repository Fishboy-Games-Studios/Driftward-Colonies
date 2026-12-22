/*
╔═ GalaxyMap.cs ════════════════════════════════════════════════════════════════════════
║  game logic · zoom and galaxy map
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      ZoomLevel    enum
║      StopKind     enum
║      GalaxyStop   class
║      GalaxyMap    static class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ZoomPanel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using Driftward.Drift;
using Driftward.Economy;
using UnityEngine;

namespace Driftward.Zoom
{
    /*
    ┏━ ZoomLevel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names how far the player has pulled back
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Colony   overlay closed
    ┃      Planet
    ┃      Galaxy
    */
    public enum ZoomLevel
    {
        Colony = 0,
        Planet = 1,
        Galaxy = 2,
    }

    /*
    ┏━ StopKind ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names where a planet sits relative to the current colony
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Past
    ┃      Current
    ┃      Ahead
    */
    public enum StopKind
    {
        Past,
        Current,
        Ahead,
    }

    /*
    ┏━ GalaxyStop ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one planet drawn on the galaxy map
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      PlanetIndex                  int
    ┃      Name                         string
    ┃      Kind                         StopKind
    ┃      LevelReached                 int    0 for planets ahead
    ┃      GetLevelName                 string
    ┃      ProjectsDone, ProjectCount   int
    ┃      IsKnown                      bool   false shows "?"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GalaxyMap.Build   per redraw
    */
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
            IsKnown = known;
        }

        public int PlanetIndex { get; }
        public string Name { get; }
        public StopKind Kind { get; }

        public int LevelReached { get; }

        public string LevelName { get; }
        public int ProjectsDone { get; }
        public int ProjectCount { get; }

        public bool IsKnown { get; }

        public float Terraformed => ProjectCount <= 0 ? 0f : Mathf.Clamp01((float)ProjectsDone / ProjectCount);
    }

    /*
    ┏━ GalaxyMap ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  works out zoom steps and the galaxy map's stops, layout and text
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ChartsUnlock           const string   "galaxy_map"
    ┃      KnownAhead             const int      1 named ahead
    ┃      KnownAheadWithCharts   const int      4 after Star Charts
    ┃      DrawnAhead             const int      4 drawn ahead
    ┃      MaxPastShown           const int      6, older summed up
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Build(DriftProgress, ColonyEconomyModel, bool)  →  List<GalaxyStop>
    ┃      BuildLayout(int, Vector2)                       →  List<Vector2>
    ┃      GetStageName(int, int)                          →  string
    ┃      GetPlanetColor(float)                           →  Color
    ┃      StopLabel(GalaxyStop)                           →  string
    ┃      StopDetails(GalaxyStop, PastColony)             →  string
    */
    public static class GalaxyMap
    {
        public const string ChartsUnlock = "galaxy_map";

        public const int KnownAhead = 1;

        public const int KnownAheadWithCharts = 4;

        public const int DrawnAhead = 4;

        public const int MaxPastShown = 6;

        public static ZoomLevel GetOuterLevel(ZoomLevel level) => level == ZoomLevel.Galaxy ? ZoomLevel.Galaxy : level + 1;

        public static ZoomLevel GetInnerLevel(ZoomLevel level) => level == ZoomLevel.Colony ? ZoomLevel.Colony : level - 1;

        public static int GetKnownAheadCount(bool hasCharts) => hasCharts ? KnownAheadWithCharts : KnownAhead;

        /*
        ┌─ GalaxyMap ─────────────────────────────────────
        │  the stops to draw, oldest first, then current, then ahead
        ├─ example ───────────────────────────────────────
        │      2 past colonies, no charts  →  2 past, current, 4 ahead (1 named)
        */
        public static List<GalaxyStop> Build(DriftProgress drift, ColonyEconomyModel model, bool hasCharts)
        {
            List<GalaxyStop> stops = new List<GalaxyStop>();
            if (drift == null)
            {
                return stops;
            }

            int projectCount = model != null ? model.ProjectCount : 0;
            IReadOnlyList<PastColony> past = drift.PastColonies;
            for (int i = Math.Max(0, past.Count - MaxPastShown); i < past.Count; i++)
            {
                PastColony pastColony = past[i];
                stops.Add(new GalaxyStop(pastColony.PlanetIndex, pastColony.PlanetName, StopKind.Past, pastColony.LevelReached, GetLevelName(model, pastColony.LevelReached),
                    pastColony.ProjectsDone, projectCount, true));
            }

            int level = model != null ? model.Level : 0;
            stops.Add(new GalaxyStop(drift.PlanetIndex, drift.PlanetName, StopKind.Current, level, GetLevelName(model, level),
                model != null ? model.ProjectsDone : 0, projectCount, true));

            int known = GetKnownAheadCount(hasCharts);
            for (int i = 1; i <= DrawnAhead; i++)
            {
                int index = drift.PlanetIndex + i;
                stops.Add(new GalaxyStop(index, drift.Settings.GetPlanetName(index), StopKind.Ahead, 0, "", 0, projectCount, i <= known));
            }

            return stops;
        }

        public static int GetHiddenPastCount(DriftProgress drift) => drift == null ? 0 : Math.Max(0, drift.PastColonies.Count - MaxPastShown);

        /*
        ┌─ GalaxyMap ─────────────────────────────────────
        │  places stops on a path winding up from the oldest
        ├─ example ───────────────────────────────────────
        │      7 stops, (800, 1200)  →  7 points, first at the bottom
        */
        public static List<Vector2> BuildLayout(int count, Vector2 size)
        {
            List<Vector2> points = new List<Vector2>(count);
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

        /*
        ┌─ GalaxyMap ─────────────────────────────────────
        │  names how far terraforming has come
        ├─ example ───────────────────────────────────────
        │      0 of 4  →  "Bare dust"; 2 of 4  →  "Turning green"; 4 of 4  →  "A living world"
        */
        public static string GetStageName(int projectsDone, int projectCount)
        {
            if (projectCount <= 0 || projectsDone <= 0)
            {
                return "Bare dust";
            }

            if (projectsDone >= projectCount)
            {
                return "A living world";
            }

            float fraction = (float)projectsDone / projectCount;
            return fraction < 0.34f ? "First breaths" : fraction < 0.67f ? "Turning green" : "Nearly alive";
        }

        private static readonly Color Dust = new Color(0.72f, 0.48f, 0.33f);
        private static readonly Color Soil = new Color(0.5f, 0.42f, 0.3f);
        private static readonly Color Green = new Color(0.36f, 0.62f, 0.33f);
        private static readonly Color Ocean = new Color(0.27f, 0.56f, 0.72f);

        /*
        ┌─ GalaxyMap ─────────────────────────────────────
        │  blends a planet's color from dusty orange to blue-green
        ├─ example ───────────────────────────────────────
        │      0  →  dusty orange; 1  →  blue-green
        */
        public static Color GetPlanetColor(float terraformed)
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

        /*
        ┌─ GalaxyMap ─────────────────────────────────────
        │  writes the label under a stop
        ├─ example ───────────────────────────────────────
        │      uncharted planet ahead  →  "???\nUncharted"
        */
        public static string StopLabel(GalaxyStop stop)
        {
            switch (stop.Kind)
            {
                case StopKind.Past:
                    return $"{stop.Name}\n{stop.LevelName}";
                case StopKind.Current:
                    return $"{stop.Name} (you are here)\n{stop.LevelName}";
                default:
                    return stop.IsKnown ? $"{stop.Name}\nAhead" : "???\nUncharted";
            }
        }

        public static string StopDetails(GalaxyStop stop, PastColony past)
        {
            switch (stop.Kind)
            {
                case StopKind.Past:
                    string time = past != null ? $", {FormatMinutes(past.SecondsPlayed)} played" : "";
                    return $"{stop.Name}: reached {stop.LevelName}, {stop.ProjectsDone}/{stop.ProjectCount} terraform projects{time}. " +
                           "Its colonists still help every colony after it.";
                case StopKind.Current:
                    return $"{stop.Name}: your colony now. {stop.LevelName}, {GetStageName(stop.ProjectsDone, stop.ProjectCount)} " +
                           $"({stop.ProjectsDone}/{stop.ProjectCount} terraform projects).";
                default:
                    return stop.IsKnown
                        ? $"{stop.Name}: a future stop on the drift. The path goes on forever."
                        : "Uncharted. Study Star Charts in the Research Lab to map more of the path ahead.";
            }
        }

        private static string FormatMinutes(double seconds)
        {
            int minutes = (int)Math.Round(seconds / 60);
            return minutes < 60 ? $"{minutes}m" : minutes % 60 == 0 ? $"{minutes / 60}h" : $"{minutes / 60}h {minutes % 60}m";
        }

        private static string GetLevelName(ColonyEconomyModel model, int level) => model != null ? model.GetLevel(level).displayName : $"Level {level + 1}";
    }
}
