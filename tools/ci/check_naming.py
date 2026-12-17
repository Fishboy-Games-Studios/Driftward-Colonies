#!/usr/bin/env python3
"""Checks a PR's branch name, title and commit messages against AGENTS.md.

  branch:  <dev>/<type>/<TICKET-ID>-<short-description>   (or no-ticket)
  title:   <TICKET-ID> [<type>]: <what changed>           (or [<type>]: ...)
  commits: <TICKET-ID> [<type>]: <what the commit does>   (or [<type>]: ...)

The title's type and ticket must match the branch's. Dev prefixes are read
from the developer table in AGENTS.md, so adding a developer there is enough.

In GitHub Actions it reads PR_BRANCH, PR_TITLE, PR_AUTHOR, BASE_SHA and
HEAD_SHA from the environment. Locally, pass them as flags:

  python3 tools/ci/check_naming.py --branch will/chore/DRIFT-1-x-y \\
      --title "DRIFT-1 [chore]: Do it" --base origin/main --head HEAD
"""

import argparse
import os
import re
import subprocess
import sys

TYPES = ("feature", "bug", "refactor", "art", "chore", "docs")
TYPE = "(" + "|".join(TYPES) + ")"
TICKET = r"[A-Z]+-\d+"
TITLE_RE = re.compile(rf"^(?:({TICKET}) )?\[{TYPE}\]: \S.*$")
DEV_ROW_RE = re.compile(r"^\|\s*`([a-z0-9-]+)`\s*\|\s*`[^`]+`\s*\|\s*$", re.MULTILINE)


def dev_prefixes(root):
    with open(os.path.join(root, "AGENTS.md"), encoding="utf-8") as handle:
        return DEV_ROW_RE.findall(handle.read())


def check_branch(branch, devs):
    pattern = re.compile(
        rf"^({'|'.join(map(re.escape, devs))})/{TYPE}/({TICKET}|no-ticket)-([a-z0-9]+(?:-[a-z0-9]+)*)$"
    )
    match = pattern.match(branch)
    if not match:
        return None, [
            f"branch '{branch}' should be <dev>/<type>/<TICKET-ID>-<short-description>, "
            f"with dev one of {', '.join(devs)} and type one of {', '.join(TYPES)}"
        ]
    words = match.group(4).split("-")
    if not 2 <= len(words) <= 5:
        return match, [f"branch '{branch}': short description should be 2 to 5 words, not {len(words)}"]
    return match, []


def check_title(title, branch_match):
    match = TITLE_RE.match(title)
    if not match:
        return [
            f"title '{title}' should be '<TICKET-ID> [<type>]: <what changed>', "
            f"or '[<type>]: <what changed>' with no ticket"
        ]
    if branch_match is None:
        return []
    problems = []
    title_ticket, title_type = match.group(1), match.group(2)
    branch_type, branch_ticket = branch_match.group(2), branch_match.group(3)
    if title_type != branch_type:
        problems.append(f"title type [{title_type}] doesn't match branch type '{branch_type}'")
    expected_ticket = None if branch_ticket == "no-ticket" else branch_ticket
    if title_ticket != expected_ticket:
        problems.append(
            f"title ticket '{title_ticket or 'none'}' doesn't match branch ticket '{branch_ticket}'"
        )
    return problems


def check_commits(base, head):
    out = subprocess.run(
        ["git", "log", "--no-merges", "--format=%h %s", f"{base}..{head}"],
        check=True,
        capture_output=True,
        text=True,
    ).stdout
    problems = []
    for line in out.splitlines():
        sha, subject = line.split(" ", 1)
        if subject.startswith('Revert "'):
            continue
        if not TITLE_RE.match(subject):
            problems.append(
                f"commit {sha} '{subject}' should be '<TICKET-ID> [<type>]: <what it does>' or '[<type>]: ...'"
            )
    return problems


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--branch", default=os.environ.get("PR_BRANCH"))
    parser.add_argument("--title", default=os.environ.get("PR_TITLE"))
    parser.add_argument("--author", default=os.environ.get("PR_AUTHOR", ""))
    parser.add_argument("--base", default=os.environ.get("BASE_SHA"))
    parser.add_argument("--head", default=os.environ.get("HEAD_SHA"))
    args = parser.parse_args()

    if args.author.endswith("[bot]"):
        print(f"skipped: PR by {args.author}")
        return 0

    root = subprocess.run(
        ["git", "rev-parse", "--show-toplevel"], check=True, capture_output=True, text=True
    ).stdout.strip()
    devs = dev_prefixes(root)
    if not devs:
        print("FAIL  couldn't read the developer table from AGENTS.md")
        return 1

    problems = []
    branch_match = None
    if args.branch:
        branch_match, branch_problems = check_branch(args.branch, devs)
        problems += branch_problems
    if args.title:
        problems += check_title(args.title, branch_match)
    if args.base and args.head:
        problems += check_commits(args.base, args.head)

    if not problems:
        print("ok    branch, title and commits follow AGENTS.md")
        return 0
    in_actions = os.environ.get("GITHUB_ACTIONS") == "true"
    print(f"FAIL  naming ({len(problems)})")
    for problem in problems:
        print(f"        {problem}")
        if in_actions:
            print(f"::error::{problem}")
    print("\nSee AGENTS.md: Branches, Commits and Pull requests.")
    return 1


if __name__ == "__main__":
    sys.exit(main())
