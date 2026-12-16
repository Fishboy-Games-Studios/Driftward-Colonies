using UnityEngine;

namespace Driftward.Settings
{
    /// <summary>
    /// Put this next to an AudioSource to have it follow the Music or Sound
    /// volume from the Settings screen. The source's own volume in the
    /// Inspector is treated as its loudest level.
    /// </summary>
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
            watched.Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
            if (watched != null)
            {
                watched.Changed -= Apply;
                watched = null;
            }
        }

        private void Apply()
        {
            if (source != null && watched != null)
            {
                source.volume = baseVolume * watched.Volume(channel);
            }
        }
    }
}
