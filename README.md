# Driftward Colonies

An incremental mobile game about building colonies on different planets. Made with Unity for iOS and Android.

## Setup

1. Install [Git LFS](https://git-lfs.com) and run `git lfs install` **before cloning**. Art and audio are stored in LFS, and without it you get small text files instead.
2. Clone this repo.
3. In Unity Hub, install the editor version listed in `ProjectSettings/ProjectVersion.txt` (currently 6.7 LTS, `6000.7.0f1`), with iOS and Android Build Support.
4. Add the cloned folder to Unity Hub and open it.
5. Set up Unity's Smart Merge for scenes and prefabs, from the repo root: `tools/setup-smart-merge.sh` on macOS, or `tools\setup-smart-merge.ps1` in PowerShell on Windows. Run it again after upgrading Unity.

## Windows

Unity's Android builds create file paths longer than Windows allows by default, so do these once before cloning:

1. Turn on long paths in an administrator PowerShell, then restart:
   ```powershell
   New-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Control\FileSystem" -Name LongPathsEnabled -Value 1 -PropertyType DWORD -Force
   ```
2. Let git use them too:
   ```powershell
   git config --global core.longpaths true
   ```
3. Clone to a short path such as `C:\dev\Driftward-Colonies`, not under `Documents` or OneDrive.

Git for Windows includes Git LFS. iOS builds need a Mac, so on Windows install only Android Build Support. The Unity CLI installs with:

```powershell
irm https://unity.com/install.ps1 | iex
```

## Contributing

Branch, commit and PR naming rules are in [AGENTS.md](AGENTS.md). They apply to people and agents alike.
