/*
╔═ MusicPlayerTests.cs ═════════════════════════════════════════════════════════════════
║  tests · music
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  PlayMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections;
using Driftward.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Driftward.Tests
{
    /*
    ┏━ MusicPlayerTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks the background music starts, loops and follows its volume
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   PlayMode, one per run
    */
    public class MusicPlayerTests
    {
        [UnityTest]
        public IEnumerator The_music_starts_by_itself_loops_and_follows_the_music_volume()
        {
            yield return null;
            MusicPlayer music = MusicPlayer.Instance;
            Assert.That(music, Is.Not.Null, "no music player started with the game");
            Assert.That(music.Source.clip, Is.Not.Null);
            Assert.That(music.Source.clip.name, Is.EqualTo("Little_Worlds"));
            Assert.That(music.Source.loop, Is.True);
            Assert.That(music.Source.isPlaying, Is.True);

            DeviceSettings settings = DeviceSettings.Current;
            float before = settings.MusicVolume;
            try
            {
                // Let the fade in finish.
                yield return new WaitForSecondsRealtime(2.8f);
                settings.SetVolume(AudioChannel.Music, 0.5f);
                Assert.That(music.Source.volume, Is.EqualTo(MusicPlayer.MaxVolume * 0.5f).Within(1e-4));
                settings.SetVolume(AudioChannel.Music, 0f);
                Assert.That(music.Source.volume, Is.EqualTo(0f).Within(1e-4));
            }
            finally
            {
                settings.SetVolume(AudioChannel.Music, before);
            }
        }
    }
}
