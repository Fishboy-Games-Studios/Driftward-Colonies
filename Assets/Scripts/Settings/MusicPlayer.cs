using UnityEngine;

namespace Driftward.Settings
{
    /// <summary>
    /// The game's background music. It starts by itself when the game opens,
    /// loops for as long as the game runs, keeps playing across scene loads,
    /// and follows the Music volume on the Settings screen. Music is ordinary
    /// AudioClips under Resources/Audio, so no scene needs to be changed.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        /// <summary>The track that plays, under a Resources folder.</summary>
        public const string TrackPath = "Audio/Little_Worlds";

        /// <summary>The loudest the music gets, at 100% Music volume. Kept below 1 so it sits under the sound effects.</summary>
        public const float MaxVolume = 0.6f;

        private const float FadeInSeconds = 2.5f;

        private static MusicPlayer instance;

        private AudioSource source;
        private DeviceSettings watched;
        private float fade;

        /// <summary>The one music player, or null before the game starts.</summary>
        public static MusicPlayer Instance => instance;

        public AudioSource Source => source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartWithTheGame()
        {
            if (instance != null)
            {
                return;
            }

            var clip = Resources.Load<AudioClip>(TrackPath);
            if (clip == null)
            {
                Debug.LogWarning($"MusicPlayer: no music at Resources/{TrackPath}, so the game stays quiet.");
                return;
            }

            var go = new GameObject("Music");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MusicPlayer>();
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
            watched.Changed += Apply;
        }

        private void OnDisable()
        {
            if (watched != null)
            {
                watched.Changed -= Apply;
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
