# DRIFT-29: register Unity's Smart Merge (UnityYAMLMerge) as this clone's
# merge driver for scenes, prefabs and other Unity YAML (see .gitattributes).
#
#   tools\setup-smart-merge.ps1                                # finds the editor in ProjectVersion.txt
#   tools\setup-smart-merge.ps1 "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor"
#
# Windows. On macOS run tools/setup-smart-merge.sh. Safe to run again after
# upgrading Unity. Without it, git falls back to a normal text merge.
param([string]$Editor = "")
$ErrorActionPreference = "Stop"

$root = (git rev-parse --show-toplevel).Trim()
$version = (Select-String -Path "$root/ProjectSettings/ProjectVersion.txt" -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()

if (-not $Editor) {
    $unityCli = (Get-Command unity -ErrorAction SilentlyContinue).Source
    if (-not $unityCli -and (Test-Path "$HOME\.unity\bin\unity.exe")) { $unityCli = "$HOME\.unity\bin\unity.exe" }
    if ($unityCli) {
        $env:UNITY_NO_BANNER = "1"
        foreach ($line in (& $unityCli editors -i --format tsv --no-header 2>$null)) {
            $cols = $line -split "`t"
            if ($cols[0] -eq $version) { $Editor = $cols[3]; break }
        }
    }
}
if (-not $Editor -and (Test-Path "C:\Program Files\Unity\Hub\Editor\$version\Editor")) {
    $Editor = "C:\Program Files\Unity\Hub\Editor\$version\Editor"
}
if (-not $Editor) {
    Write-Error "Couldn't find Unity $version. Install it with Unity Hub, or pass the path to its Editor folder."
}

# The CLI may report the folder or Unity.exe itself.
if ($Editor -like "*.exe") { $Editor = Split-Path $Editor }
$mergeTool = Join-Path $Editor "Data\Tools\UnityYAMLMerge.exe"
if (-not (Test-Path $mergeTool)) {
    Write-Error "No UnityYAMLMerge.exe at $mergeTool."
}

# Forward slashes keep git's shell happy. UnityYAMLMerge takes <base> <theirs> <mine> <output>.
$toolPath = $mergeTool -replace '\\', '/'
git config --local merge.unityyamlmerge.name "Unity Smart Merge"
git config --local merge.unityyamlmerge.driver "'$toolPath' merge -h -p --force --fallback none %O %B %A %A"
git config --local merge.unityyamlmerge.recursive binary

Write-Host "Smart Merge set up for this clone with Unity ${version}:"
Write-Host "  $mergeTool"
