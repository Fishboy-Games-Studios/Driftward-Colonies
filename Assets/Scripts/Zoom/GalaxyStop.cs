/*
╔═ GalaxyStop.cs ═══════════════════════════════════════════════════════════════════════
║  game logic · zoom and galaxy map
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      GalaxyMap  →  builds the stops
║      ZoomPanel  →  galaxy map stops
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Zoom
{
    /*
    ┏━ GalaxyStop ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one planet drawn on the galaxy map
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      PlanetIndex                  int
    ┃      Name                         string
    ┃      Kind                         StopKind
    ┃      LevelReached                 int    0 for planets ahead
    ┃      LevelName                    string
    ┃      ProjectsDone, ProjectCount   int
    ┃      IsKnown                      bool   false shows "???"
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
}
