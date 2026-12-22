/*
╔═ AudioChannel.cs ═════════════════════════════════════════════════════════════════════
║  settings · device
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      SettingsPanel, AudioVolumeHook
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
