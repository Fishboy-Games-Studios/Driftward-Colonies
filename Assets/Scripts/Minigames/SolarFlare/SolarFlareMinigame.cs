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
        private const int TrackHalves = 2;
        private const int TrackHeight = 64;
        private const int TrackY = -200;
        private const float TrackCornerRadius = 32f;
        private const int MarkerWidth = 28;
        private const int MarkerHeight = 130;
        private const float MarkerCornerRadius = 14f;

        private const int CoronaDiameter = 480;
        private const float CoronaAlpha = 0.18f;
        private const int SunDiameter = 340;
        private const int SunY = 170;
        private const int SpotDiameter = 70;
        private const int SpotX = -70;
        private const int SpotY = 230;
        private const float SpotAlpha = 0.5f;

        private const float FlashBlue = 0.8f;
        private const float FlashAlphaPerSecond = 0.8f;
        private const float FlashCornerRadius = 32f;

        private const float ZoneCenterLimit = 0.6f;
        private const float PauseSecondsAfterTap = 0.6f;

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
            MinigameLook.AddBlob(Area, "Corona", new Vector2(CoronaDiameter, CoronaDiameter), new Vector2(0, SunY), Theme.WithAlpha(Theme.Sun, CoronaAlpha));
            MinigameLook.AddBlob(Area, "Sun", new Vector2(SunDiameter, SunDiameter), new Vector2(0, SunY), Theme.Sun);
            MinigameLook.AddBlob(Area, "Spot", new Vector2(SpotDiameter, SpotDiameter), new Vector2(SpotX, SpotY), Theme.WithAlpha(Theme.Coral, SpotAlpha));
            RectTransform track = UIKit.Box(Area, "Track", new Vector2(TrackWidth, TrackHeight), new Vector2(0, TrackY));
            UIKit.Rounded(track, Theme.NightDeep, TrackCornerRadius);
            zone = UIKit.Box(Area, "BrightZone", new Vector2(TrackWidth * SolarFlareRules.ZoneHalfWidth, TrackHeight), new Vector2(0, TrackY));
            UIKit.Rounded(zone, Theme.Sun, TrackCornerRadius);
            marker = UIKit.Box(Area, "Marker", new Vector2(MarkerWidth, MarkerHeight), new Vector2(0, TrackY));
            UIKit.Rounded(marker, Theme.Cream, MarkerCornerRadius);
            flash = UIKit.Rounded(UIKit.Fill(Area, "Flash"), new Color(1f, 1f, FlashBlue, 0f), FlashCornerRadius);

            // Tap anywhere in the play area.
            UIKit.Button(UIKit.Fill(Area, "TapArea"), null, 0, new Color(0, 0, 0, 0), OnPlayAreaTapped);
            StartTry();
        }

        private void StartTry()
        {
            tryStarted = Elapsed;
            zoneCenter = Mathf.Lerp(-ZoneCenterLimit, ZoneCenterLimit, (float)Random.NextDouble());
            zone.anchoredPosition = new Vector2(zoneCenter * TrackWidth / TrackHalves, zone.anchoredPosition.y);
        }

        protected override void OnTick(float secondsLeft)
        {
            if (Elapsed < pauseUntil)
            {
                flash.color = new Color(1f, 1f, FlashBlue, (pauseUntil - Elapsed) * FlashAlphaPerSecond);
                return;
            }

            flash.color = new Color(1f, 1f, FlashBlue, 0f);
            float x = SolarFlareRules.GetMarkerPosition(Elapsed - tryStarted, SolarFlareRules.GetSwingSeconds(tryIndex));
            marker.anchoredPosition = new Vector2(x * TrackWidth / TrackHalves, marker.anchoredPosition.y);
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
            pauseUntil = Elapsed + PauseSecondsAfterTap;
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
