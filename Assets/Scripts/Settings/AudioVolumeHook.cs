/*
╔═ AudioVolumeHook.cs ══════════════════════════════════════════════════════════════════
║  settings · audio
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      SettingsTests  →  no scene or prefab adds it yet
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Settings
{
    /*
    ┏━ AudioVolumeHook ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  scales an AudioSource by the Music or Sound setting
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour, needs AudioSource
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      channel      AudioChannel   Sound by default
    ┃      baseVolume   float          the source's own volume = loudest
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      added beside an AudioSource   lives with it
    */
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioVolumeHook : MonoBehaviour
    {
        [SerializeField] private AudioChannel channel = AudioChannel.Sound;

        private AudioSource source;
        private float baseVolume = 1f;
        private DeviceSettings watched;

        public AudioChannel Channel => channel;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            baseVolume = source.volume;
        }

        private void OnEnable()
        {
            watched = DeviceSettings.Current;
            watched.Changed += OnSettingsChanged;
            Apply();
        }

        private void OnDisable()
        {
            if (watched != null)
            {
                watched.Changed -= OnSettingsChanged;
                watched = null;
            }
        }

        private void OnSettingsChanged()
        {
            Apply();
        }

        private void Apply()
        {
            if (source != null && watched != null)
            {
                source.volume = baseVolume * watched.GetVolume(channel);
            }
        }
    }
}
