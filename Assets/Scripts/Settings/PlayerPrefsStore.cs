/*
╔═ PlayerPrefsStore.cs ═════════════════════════════════════════════════════════════════
║  settings · device
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DeviceSettings.Current  →  the store on devices
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Settings
{
    /*
    ┏━ PlayerPrefsStore ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  keeps settings in PlayerPrefs, outside the save file
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ISettingsStore
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DeviceSettings.Current   lives for the app
    */
    public sealed class PlayerPrefsStore : ISettingsStore
    {
        public float GetFloat(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
        public void Save() => PlayerPrefs.Save();
    }
}
