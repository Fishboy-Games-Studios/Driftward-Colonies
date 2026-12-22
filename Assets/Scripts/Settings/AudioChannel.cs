/*
╔═ AudioChannel.cs ═════════════════════════════════════════════════════════════════════
║  settings · device
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      SettingsPanel                    →  Music and Sound rows
║      DeviceSettings, AudioVolumeHook  →  volume per channel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Settings
{
    /*
    ┏━ AudioChannel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names the two volume channels
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Music
    ┃      Sound   taps, rewards and pop-ups
    */
    public enum AudioChannel
    {
        Music,
        Sound,
    }
}
