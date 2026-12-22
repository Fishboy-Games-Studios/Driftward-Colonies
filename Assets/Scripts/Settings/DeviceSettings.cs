/*
╔═ DeviceSettings.cs ═══════════════════════════════════════════════════════════════════
║  settings · device
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      SettingsPanel                 →  volume rows
║      MusicPlayer, AudioVolumeHook  →  follow the volumes
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using UnityEngine;

namespace Driftward.Settings
{
    /*
    ┏━ DeviceSettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds per-device music and sound volume, apart from the save
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MusicKey                   const string   "driftward.musicVolume"
    ┃      SoundKey                   const string   "driftward.soundVolume"
    ┃      DefaultMusic               const float    0.8
    ┃      DefaultSound               const float    1
    ┃      Step                       const float    0.1 per tap
    ┃      store                      ISettingsStore
    ┃      MusicVolume, SoundVolume   float          0 to 1
    ┃      Changed                    event Action
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Current                            →  DeviceSettings, loaded on first use
    ┃      GetVolume(AudioChannel)            →  float
    ┃      SetVolume(AudioChannel, float)     →  void
    ┃      AddVolumeSteps(AudioChannel, int)  →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DeviceSettings.Current, tests   lives for the app
    */
    public sealed class DeviceSettings
    {
        public const string MusicKey = "driftward.musicVolume";
        public const string SoundKey = "driftward.soundVolume";
        public const float DefaultMusic = 0.8f;
        public const float DefaultSound = 1f;

        public const float Step = 0.1f;
        private const float StepsPerWhole = 10f;

        private static DeviceSettings current;

        private readonly ISettingsStore store;

        public DeviceSettings(ISettingsStore store)
        {
            this.store = store ?? new MemoryStore();
            MusicVolume = Clamp(this.store.GetFloat(MusicKey, DefaultMusic));
            SoundVolume = Clamp(this.store.GetFloat(SoundKey, DefaultSound));
        }

        public static DeviceSettings Current
        {
            get => current ??= new DeviceSettings(new PlayerPrefsStore());
            set => current = value;
        }

        public event Action Changed;

        public float MusicVolume { get; private set; }
        public float SoundVolume { get; private set; }

        public float GetVolume(AudioChannel channel) => channel == AudioChannel.Music ? MusicVolume : SoundVolume;

        public void SetVolume(AudioChannel channel, float volume)
        {
            volume = Clamp(volume);
            if (Mathf.Approximately(volume, GetVolume(channel)))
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

        /*
        ┌─ DeviceSettings ────────────────────────────────
        │  moves a volume by steps, snapped to tenths
        ├─ example ───────────────────────────────────────
        │      Music 0.8, -1  →  0.7
        */
        public void AddVolumeSteps(AudioChannel channel, int steps) =>
            SetVolume(channel, Mathf.Round((GetVolume(channel) + steps * Step) * StepsPerWhole) / StepsPerWhole);

        private static float Clamp(float volume) => float.IsNaN(volume) ? 0 : Mathf.Clamp01(volume);
    }
}
