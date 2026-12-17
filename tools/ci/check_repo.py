#!/usr/bin/env python3
"""Repo checks that need git and Python, but not Unity.

Checks every tracked file for the mistakes AGENTS.md warns about:
  - a file or folder under Assets/ with no .meta, or a .meta with nothing beside it
  - a file name with characters other than letters, numbers, dashes,
    underscores, spaces and dots
  - two paths that differ only by letter case
  - merge conflict markers left in a text file
  - a file .gitattributes sends to Git LFS that was committed without LFS

Run from anywhere inside the repo:
  python3 tools/ci/check_repo.py      (macOS, Linux)
  python tools/ci/check_repo.py       (Windows)

Exits 1 and lists every problem if any check fails.
"""

import os
import re
import subprocess
import sys
from collections import defaultdict

# Unity's own TextMesh Pro import uses "Fonts & Materials", which we can't rename.
NAME_EXEMPT_PREFIXES = ("Assets/TextMesh Pro/",)
NAME_PATTERN = re.compile(r"^[A-Za-z0-9 _.\-]+$")
CONFLICT_MARKER = re.compile(rb"^(<{7}|>{7})( |$)", re.MULTILINE)


def git(*args):
    return subprocess.run(
        ["git", *args], check=True, capture_output=True
    ).stdout


def unity_ignores(path):
    """Unity makes no .meta for hidden files and folders, or names ending in ~."""
    return any(part.startswith(".") or part.endswith("~") for part in path.split("/"))


def check_meta(files):
    problems = []
    file_set = set(files)
    folders = set()
    for path in files:
        parts = path.split("/")
        for i in range(2, len(parts)):
            folders.add("/".join(parts[:i]))

    for path in files:
        if not path.startswith("Assets/") or unity_ignores(path):
            continue
        if path.endswith(".meta"):
            target = path[: -len(".meta")]
            if target not in file_set and target not in folders:
                problems.append((path, ".meta with no file or folder beside it"))
        elif path + ".meta" not in file_set:
            problems.append((path, "file has no .meta"))

    for folder in sorted(folders):
        if folder.startswith("Assets/") and not unity_ignores(folder):
            if folder + ".meta" not in file_set:
                problems.append((folder, "folder has no .meta"))
    return problems


def check_names(files):
    problems = []
    for path in files:
        if path.startswith(NAME_EXEMPT_PREFIXES):
            continue
        for part in path.split("/"):
            if not NAME_PATTERN.match(part):
                problems.append(
                    (path, f"'{part}' uses characters other than letters, numbers, - _ space and .")
                )
                break
    return problems


def check_case(files):
    seen = defaultdict(set)
    for path in files:
        parts = path.split("/")
        for i in range(1, len(parts) + 1):
            prefix = "/".join(parts[:i])
            seen[prefix.lower()].add(prefix)
    problems = []
    for variants in seen.values():
        if len(variants) > 1:
            names = sorted(variants)
            problems.append((names[0], "differs only by letter case from " + ", ".join(names[1:])))
    return problems


def lfs_attributed(files):
    """Paths whose .gitattributes filter is lfs."""
    proc = subprocess.run(
        ["git", "check-attr", "-z", "--stdin", "filter"],
        input="\0".join(files).encode("utf-8"),
        check=True,
        capture_output=True,
    )
    fields = proc.stdout.split(b"\0")
    result = set()
    for i in range(0, len(fields) - 2, 3):
        if fields[i + 2] == b"lfs":
            result.add(fields[i].decode("utf-8"))
    return result


def check_lfs(files, lfs_files):
    pointers = set(
        line for line in git("lfs", "ls-files", "--name-only").decode("utf-8").splitlines() if line
    )
    return [(path, "should be in Git LFS but was committed as a normal file") for path in sorted(lfs_files - pointers)]


def check_conflicts(files, lfs_files):
    problems = []
    for path in files:
        if path in lfs_files or not os.path.isfile(path):
            continue
        with open(path, "rb") as handle:
            data = handle.read()
        if b"\0" in data[:8000]:
            continue  # binary
        if CONFLICT_MARKER.search(data):
            problems.append((path, "contains merge conflict markers"))
    return problems


def report(title, problems):
    if not problems:
        print(f"ok    {title}")
        return 0
    print(f"FAIL  {title} ({len(problems)})")
    in_actions = os.environ.get("GITHUB_ACTIONS") == "true"
    for path, message in problems:
        print(f"        {path}: {message}")
        if in_actions:
            print(f"::error file={path}::{message}")
    return len(problems)


def main():
    os.chdir(git("rev-parse", "--show-toplevel").decode("utf-8").strip())
    files = [f for f in git("ls-files", "-z").decode("utf-8").split("\0") if f]
    lfs_files = lfs_attributed(files)

    failures = 0
    failures += report("every Assets/ file and folder has a .meta", check_meta(files))
    failures += report("file names use only allowed characters", check_names(files))
    failures += report("no paths differ only by letter case", check_case(files))
    failures += report("no merge conflict markers", check_conflicts(files, lfs_files))
    failures += report("LFS files are stored in LFS", check_lfs(files, lfs_files))

    if failures:
        print(f"\n{failures} problem(s). See AGENTS.md, 'Rules that are easy to break'.")
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
