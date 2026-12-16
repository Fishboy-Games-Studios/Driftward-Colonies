using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /// <summary>The Solar Flare rules, apart from the screen, so they can be tested.</summary>
    public static class SolarFlareRules
    {
        public const int Tries = 3;

        /// <summary>Half the width of the bright zone, on a track from -1 to 1.</summary>
        public const float ZoneHalfWidth = 0.18f;

        /// <summary>Seconds for the marker to swing there and back, getting quicker each try.</summary>
        public static float SwingSeconds(int tryIndex) => 1.8f - 0.3f * Mathf.Clamp(tryIndex, 0, Tries - 1);

        /// <summary>Where the marker is, from -1 (left) to 1 (right), after this many seconds of a try.</summary>
        public static float MarkerPosition(float seconds, float swingSeconds) =>
            Mathf.Sin(seconds * 2f * Mathf.PI / swingSeconds);

        /// <summary>
        /// One tap: 1 in the middle of the bright zone, down to 0.5 at its
        /// edges, 0 outside it.
        /// </summary>
        public static float TapScore(float marker, float zoneCenter, float zoneHalfWidth = ZoneHalfWidth)
        {
            float off = Mathf.Abs(marker - zoneCenter);
            return off > zoneHalfWidth ? 0f : 1f - 0.5f * off / zoneHalfWidth;
        }

        /// <summary>The round's score: the average over all tries (untried ones count as 0).</summary>
        public static float Score(float totalTapScore) => Mathf.Clamp01(totalTapScore / Tries);
    }

    /// <summary>
    /// Solar Flare: a marker swings across the sun's track. Tap while it's
    /// in the bright zone to catch the flare. Three tries.
    /// </summary>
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
            UiKit.Panel(UiKit.Fill(Area, "Space"), new Color(0.1f, 0.08f, 0.2f), false);
            UiKit.Panel(UiKit.Box(Area, "Sun", new Vector2(360, 360), new Vector2(0, 170)), UiKit.Sun, false)
                .transform.localRotation = Quaternion.Euler(0, 0, 45);
            UiKit.Panel(UiKit.Box(Area, "Track", new Vector2(TrackWidth, 60), new Vector2(0, -200)), new Color(0.35f, 0.25f, 0.2f), false);
            zone = UiKit.Box(Area, "BrightZone", new Vector2(TrackWidth * SolarFlareRules.ZoneHalfWidth, 60), new Vector2(0, -200));
            UiKit.Panel(zone, new Color(1f, 0.9f, 0.4f), false);
            marker = UiKit.Box(Area, "Marker", new Vector2(24, 130), new Vector2(0, -200));
            UiKit.Panel(marker, Color.white, false);
            flash = UiKit.Panel(UiKit.Fill(Area, "Flash"), new Color(1f, 1f, 0.8f, 0f), false);

            // Tap anywhere in the play area.
            UiKit.Button(UiKit.Fill(Area, "TapArea"), null, 0, new Color(0, 0, 0, 0), Tap);
            NewTry();
        }

        private void NewTry()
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
            float x = SolarFlareRules.MarkerPosition(Elapsed - tryStarted, SolarFlareRules.SwingSeconds(tryIndex));
            marker.anchoredPosition = new Vector2(x * TrackWidth / 2, marker.anchoredPosition.y);
        }

        private void Tap()
        {
            if (IsFinished || Elapsed < pauseUntil || tryIndex >= SolarFlareRules.Tries)
            {
                return;
            }

            float x = SolarFlareRules.MarkerPosition(Elapsed - tryStarted, SolarFlareRules.SwingSeconds(tryIndex));
            total += SolarFlareRules.TapScore(x, zoneCenter);
            tryIndex++;
            pauseUntil = Elapsed + 0.6f;
            if (tryIndex >= SolarFlareRules.Tries)
            {
                Finish();
                return;
            }

            NewTry();
            tryStarted = pauseUntil;
        }

        protected override float Score() => SolarFlareRules.Score(total);
    }
}
