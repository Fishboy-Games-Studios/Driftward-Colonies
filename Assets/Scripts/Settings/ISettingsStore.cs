/*
╔═ ISettingsStore.cs ═══════════════════════════════════════════════════════════════════
║  settings · device
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DeviceSettings  →  reads and writes the volumes
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Settings
{
    /*
    ┏━ ISettingsStore ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  stores device settings: PlayerPrefs on phones, memory in tests
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetFloat(string, float)   →  float
    ┃      SetFloat(string, float)   →  void
    ┃      Save()                    →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      PlayerPrefsStore, MemoryStore
    */
    public interface ISettingsStore
    {
        float GetFloat(string key, float fallback);
        void SetFloat(string key, float value);
        void Save();
    }
}
