/*
╔═ GalaxyMap.cs ════════════════════════════════════════════════════════════════════════
║  game logic · zoom and galaxy map
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ZoomPanel  →  zoom steps and the galaxy map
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

        private const int CenterDivisor = 2;
        private const float PathWaveRadiansPerStop = 1.3f;
        private const float PathWaveWidthFraction = 0.32f;

        private const float EarlyStageEnd = 0.34f;
        private const float MiddleStageEnd = 0.67f;
        private const float LaterStageWidth = 0.33f;

        private const int SecondsPerMinute = 60;
        private const int MinutesPerHour = 60;

        public static ZoomLevel GetOuterLevel(ZoomLevel level) => level == ZoomLevel.Galaxy ? ZoomLevel.Galaxy : level + 1;

        public static ZoomLevel GetInnerLevel(ZoomLevel level) => level == ZoomLevel.Colony ? ZoomLevel.Colony : level - 1;

        // check:allow one-thing the bool picks a count, not a behaviour
        public static int GetKnownAheadCount(bool hasCharts) => hasCharts ? KnownAheadWithCharts : KnownAhead;

        /*
        ┌─ GalaxyMap ─────────────────────────────────────
        │  lists the stops to draw: past, current, then ahead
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
                float y = count == 1 ? 0 : -size.y / CenterDivisor + i * step;
                float x = Mathf.Sin(i * PathWaveRadiansPerStop) * size.x * PathWaveWidthFraction;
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
            return fraction < EarlyStageEnd ? "First breaths" : fraction < MiddleStageEnd ? "Turning green" : "Nearly alive";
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
            if (terraformed < EarlyStageEnd)
            {
                return Color.Lerp(Dust, Soil, terraformed / EarlyStageEnd);
            }

            if (terraformed < MiddleStageEnd)
            {
                return Color.Lerp(Soil, Green, (terraformed - EarlyStageEnd) / LaterStageWidth);
            }

            return Color.Lerp(Green, Ocean, (terraformed - MiddleStageEnd) / LaterStageWidth);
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

        /*
        ┌─ GalaxyMap ─────────────────────────────────────
        │  writes seconds played as rounded hours, minutes or both
        ├─ example ───────────────────────────────────────
        │      5400  →  "1h 30m"; 7200  →  "2h"; 600  →  "10m"
        */
        private static string FormatMinutes(double seconds)
        {
            int minutes = (int)Math.Round(seconds / SecondsPerMinute);
            return minutes < MinutesPerHour ? $"{minutes}m" : minutes % MinutesPerHour == 0 ? $"{minutes / MinutesPerHour}h" : $"{minutes / MinutesPerHour}h {minutes % MinutesPerHour}m";
        }

        private static string GetLevelName(ColonyEconomyModel model, int level) => model != null ? model.GetLevel(level).displayName : $"Level {level + 1}";
    }
}
