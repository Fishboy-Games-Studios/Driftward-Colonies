/*
╔═ MusicPlayer.cs ══════════════════════════════════════════════════════════════════════
║  settings · music
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      RuntimeInitializeOnLoadMethod  →  starts itself after the first scene loads
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Settings
{
    /*
    ┏━ MusicPlayer ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  loops the background music, following the Music volume
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TrackPath       const string         "Audio/Little_Worlds", under Resources
    ┃      MaxVolume       const float          0.6 at 100%, under sound effects
    ┃      FadeInSeconds   const float          2.5
    ┃      Instance        static MusicPlayer   null before the game starts
    ┃      Source          AudioSource          looping clip
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      StartWithTheGame, after the first scene   kept across scene loads
    */
    public sealed class MusicPlayer : MonoBehaviour
    {
        public const string TrackPath = "Audio/Little_Worlds";

        public const float MaxVolume = 0.6f;

        private const float FadeInSeconds = 2.5f;

        private static MusicPlayer instance;

        private AudioSource source;
        private DeviceSettings watched;
        private float fade;

        public static MusicPlayer Instance => instance;

        public AudioSource Source => source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartWithTheGame()
        {
            if (instance != null)
            {
                return;
            }

            AudioClip clip = Resources.Load<AudioClip>(TrackPath);
            if (clip == null)
            {
                Debug.LogWarning($"MusicPlayer: no music at Resources/{TrackPath}, so the game stays quiet.");
                return;
            }

            GameObject musicObject = new GameObject("Music");
            DontDestroyOnLoad(musicObject);
            instance = musicObject.AddComponent<MusicPlayer>();
            instance.Play(clip);
        }

        private void Play(AudioClip clip)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            fade = 0f;
            Apply();
            source.Play();
        }

        private void OnEnable()
        {
            watched = DeviceSettings.Current;
            watched.Changed += OnSettingsChanged;
        }

        private void OnDisable()
        {
            if (watched != null)
            {
                watched.Changed -= OnSettingsChanged;
                watched = null;
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        // A gentle fade in when the game opens, rather than starting at full volume.
        private void Update()
        {
            if (fade < 1f)
            {
                fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / FadeInSeconds);
                Apply();
            }
        }

        private void OnSettingsChanged()
        {
            Apply();
        }

        private void Apply()
        {
            if (source != null)
            {
                float setting = watched != null ? watched.MusicVolume : DeviceSettings.Current.MusicVolume;
                source.volume = MaxVolume * setting * fade;
            }
        }
    }
}
