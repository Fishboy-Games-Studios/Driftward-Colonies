#!/usr/bin/env bash
# DRIFT-29: register Unity's Smart Merge (UnityYAMLMerge) as this clone's
# merge driver for scenes, prefabs and other Unity YAML (see .gitattributes).
#
#   tools/setup-smart-merge.sh                    # finds the editor in ProjectVersion.txt
#   tools/setup-smart-merge.sh /path/to/Unity.app # or use this editor
#
# macOS. On Windows run tools/setup-smart-merge.ps1. Safe to run again after
# upgrading Unity. Without it, git falls back to a normal text merge.
set -euo pipefail

root=$(git rev-parse --show-toplevel)
version=$(sed -n 's/^m_EditorVersion: //p' "$root/ProjectSettings/ProjectVersion.txt" | tr -d '\r')
editor=${1:-}

if [ -z "$editor" ]; then
  unity_cli=$(command -v unity || true)
  if [ -z "$unity_cli" ] && [ -x "$HOME/.unity/bin/unity" ]; then unity_cli="$HOME/.unity/bin/unity"; fi
  if [ -n "$unity_cli" ]; then
    editor=$(UNITY_NO_BANNER=1 "$unity_cli" editors -i --format tsv --no-header 2>/dev/null \
      | awk -F '\t' -v v="$version" '$1 == v { print $4; exit }')
  fi
fi
if [ -z "$editor" ] && [ -d "/Applications/Unity/Hub/Editor/$version/Unity.app" ]; then
  editor="/Applications/Unity/Hub/Editor/$version/Unity.app"
fi
if [ -z "$editor" ]; then
  echo "Couldn't find Unity $version. Install it with Unity Hub, or pass the path to Unity.app." >&2
  exit 1
fi

merge_tool=""
for candidate in "$editor/Contents/Helpers/UnityYAMLMerge" "$editor/Contents/Tools/UnityYAMLMerge"; do
  if [ -x "$candidate" ]; then merge_tool=$candidate; break; fi
done
if [ -z "$merge_tool" ]; then
  echo "No UnityYAMLMerge inside $editor." >&2
  exit 1
fi

# UnityYAMLMerge takes <base> <theirs> <mine> <output>; git's %A is mine and the output.
git config --local merge.unityyamlmerge.name "Unity Smart Merge"
git config --local merge.unityyamlmerge.driver "'$merge_tool' merge -h -p --force --fallback none %O %B %A %A"
git config --local merge.unityyamlmerge.recursive binary

echo "Smart Merge set up for this clone with Unity $version:"
echo "  $merge_tool"
