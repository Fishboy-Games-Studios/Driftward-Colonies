/*
╔═ SolarFlareMinigame.cs ═══════════════════════════════════════════════════════════════
║  minigames · Solar Flare
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Solar Flare asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /*
    ┏━ SolarFlareMinigame ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  swings a marker for the player to stop in the bright zone
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameBase
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TrackWidth   const float   820
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Status   →  string, "Try 2 of 3"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner   from the minigame asset's prefab, one round
    */
    public sealed class SolarFlareMinigame : MinigameBase
    {
        private const float TrackWidth = 820f;

        private RectTransform marker;
        private RectTransform zone;
        private Image flash;
        private int tryIndex;
        private float tryStarted;
        private float zoneCenter;
        private float total;
        private float pauseUntil;

        public override string Status => $"Try {Mathf.Min(tryIndex + 1, SolarFlareRules.Tries)} of {SolarFlareRules.Tries}";

        protected override void OnBegin()
        {
            tryIndex = 0;
            total = 0f;
            pauseUntil = 0f;
            MinigameLook.AddBackdrop(Area, "Space", Theme.Hex("#1a1633"));
            MinigameLook.AddBlob(Area, "Corona", new Vector2(480, 480), new Vector2(0, 170), Theme.WithAlpha(Theme.Sun, 0.18f));
            MinigameLook.AddBlob(Area, "Sun", new Vector2(340, 340), new Vector2(0, 170), Theme.Sun);
            MinigameLook.AddBlob(Area, "Spot", new Vector2(70, 70), new Vector2(-70, 230), Theme.WithAlpha(Theme.Coral, 0.5f));
            RectTransform track = UiKit.Box(Area, "Track", new Vector2(TrackWidth, 64), new Vector2(0, -200));
            UiKit.Rounded(track, Theme.NightDeep, 32f);
            zone = UiKit.Box(Area, "BrightZone", new Vector2(TrackWidth * SolarFlareRules.ZoneHalfWidth, 64), new Vector2(0, -200));
            UiKit.Rounded(zone, Theme.Sun, 32f);
            marker = UiKit.Box(Area, "Marker", new Vector2(28, 130), new Vector2(0, -200));
            UiKit.Rounded(marker, Theme.Cream, 14f);
            flash = UiKit.Rounded(UiKit.Fill(Area, "Flash"), new Color(1f, 1f, 0.8f, 0f), 32f);

            // Tap anywhere in the play area.
            UiKit.Button(UiKit.Fill(Area, "TapArea"), null, 0, new Color(0, 0, 0, 0), OnPlayAreaTapped);
            StartTry();
        }

        private void StartTry()
        {
            tryStarted = Elapsed;
            zoneCenter = Mathf.Lerp(-0.6f, 0.6f, (float)Random.NextDouble());
            zone.anchoredPosition = new Vector2(zoneCenter * TrackWidth / 2, zone.anchoredPosition.y);
        }

        protected override void OnTick(float secondsLeft)
        {
            if (Elapsed < pauseUntil)
            {
                flash.color = new Color(1f, 1f, 0.8f, (pauseUntil - Elapsed) * 0.8f);
                return;
            }

            flash.color = new Color(1f, 1f, 0.8f, 0f);
            float x = SolarFlareRules.GetMarkerPosition(Elapsed - tryStarted, SolarFlareRules.GetSwingSeconds(tryIndex));
            marker.anchoredPosition = new Vector2(x * TrackWidth / 2, marker.anchoredPosition.y);
        }

        private void OnPlayAreaTapped()
        {
            if (IsFinished || Elapsed < pauseUntil || tryIndex >= SolarFlareRules.Tries)
            {
                return;
            }

            float x = SolarFlareRules.GetMarkerPosition(Elapsed - tryStarted, SolarFlareRules.GetSwingSeconds(tryIndex));
            total += SolarFlareRules.ScoreTap(x, zoneCenter);
            tryIndex++;
            pauseUntil = Elapsed + 0.6f;
            if (tryIndex >= SolarFlareRules.Tries)
            {
                StopRound();
                return;
            }

            StartTry();
            tryStarted = pauseUntil;
        }

        protected override float Score() => SolarFlareRules.Score(total);
    }
}
