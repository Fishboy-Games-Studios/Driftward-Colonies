/*
╔═ MemoryStore.cs ══════════════════════════════════════════════════════════════════════
║  settings · device
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DeviceSettings  →  fallback when given no store
║      SettingsTests   →  test store
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;

namespace Driftward.Settings
{
    /*
    ┏━ MemoryStore ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  keeps settings in memory only, for tests and the editor
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ISettingsStore
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      values   Dictionary<string, float>
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      tests   lives for the test
    */
    public sealed class MemoryStore : ISettingsStore
    {
        private readonly Dictionary<string, float> values = new Dictionary<string, float>();

        public float GetFloat(string key, float fallback) => values.TryGetValue(key, out float stored) ? stored : fallback;
        public void SetFloat(string key, float value) => values[key] = value;
        public void Save() { }
    }
}
