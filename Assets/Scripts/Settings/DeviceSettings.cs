using System;
using System.Collections.Generic;
using UnityEngine;

namespace Driftward.Settings
{
    /// <summary>The two volume channels. Sounds are taps, rewards and pop-ups.</summary>
    public enum AudioChannel
    {
        Music,
        Sound,
    }

    /// <summary>Where device settings are kept. PlayerPrefs on the phone; a dictionary in tests.</summary>
    public interface ISettingsStore
    {
        float GetFloat(string key, float fallback);
        void SetFloat(string key, float value);
        void Save();
    }

    /// <summary>Stores settings in Unity's PlayerPrefs, which live on the device and outside the save file.</summary>
    public sealed class PlayerPrefsStore : ISettingsStore
    {
        public float GetFloat(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
        public void Save() => PlayerPrefs.Save();
    }

    /// <summary>Keeps settings in memory only. For tests and the editor.</summary>
    public sealed class MemoryStore : ISettingsStore
    {
        private readonly Dictionary<string, float> values = new Dictionary<string, float>();

        public float GetFloat(string key, float fallback) => values.TryGetValue(key, out float v) ? v : fallback;
        public void SetFloat(string key, float value) => values[key] = value;
        public void Save() { }
    }

    /// <summary>
    /// Settings that belong to this device rather than to the colony: music
    /// and sound volume. They're kept apart from the save file, so resetting
    /// progress or loading another save never changes them. Audio sources
    /// follow them through AudioVolumeHook.
    /// </summary>
    public sealed class DeviceSettings
    {
        public const string MusicKey = "driftward.musicVolume";
        public const string SoundKey = "driftward.soundVolume";
        public const float DefaultMusic = 0.8f;
        public const float DefaultSound = 1f;

        /// <summary>How much one tap of + or - changes a volume.</summary>
        public const float Step = 0.1f;

        private static DeviceSettings current;

        private readonly ISettingsStore store;

        public DeviceSettings(ISettingsStore store)
        {
            this.store = store ?? new MemoryStore();
            MusicVolume = Clamp(this.store.GetFloat(MusicKey, DefaultMusic));
            SoundVolume = Clamp(this.store.GetFloat(SoundKey, DefaultSound));
        }

        /// <summary>The settings for this device, loaded from PlayerPrefs the first time they're asked for.</summary>
        public static DeviceSettings Current
        {
            get => current ??= new DeviceSettings(new PlayerPrefsStore());
            set => current = value;
        }

        /// <summary>Raised when a volume changes, so audio can follow.</summary>
        public event Action Changed;

        public float MusicVolume { get; private set; }
        public float SoundVolume { get; private set; }

        public float Volume(AudioChannel channel) => channel == AudioChannel.Music ? MusicVolume : SoundVolume;

        /// <summary>Sets a volume from 0 to 1 and stores it on the device.</summary>
        public void SetVolume(AudioChannel channel, float volume)
        {
            volume = Clamp(volume);
            if (Mathf.Approximately(volume, Volume(channel)))
            {
                return;
            }

            if (channel == AudioChannel.Music)
            {
                MusicVolume = volume;
                store.SetFloat(MusicKey, volume);
            }
            else
            {
                SoundVolume = volume;
                store.SetFloat(SoundKey, volume);
            }

            store.Save();
            Changed?.Invoke();
        }

        /// <summary>One step up or down, snapped to whole tenths.</summary>
        public void Nudge(AudioChannel channel, int steps) =>
            SetVolume(channel, Mathf.Round((Volume(channel) + steps * Step) * 10f) / 10f);

        private static float Clamp(float v) => float.IsNaN(v) ? 0 : Mathf.Clamp01(v);
    }
}
