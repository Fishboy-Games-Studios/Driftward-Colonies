# GitHub repo settings

Settings that live on GitHub rather than in files. Only a repo admin can change them, so an agent never applies them on its own: it opens a PR that changes this page or the ruleset, and Will applies them after review.

Every command runs from the repo root with `gh` signed in as an admin. They're the same in bash and PowerShell unless shown twice.

## Protect `main`

`.github/rulesets/main.json` is the ruleset for the default branch:

| Rule | Why |
|---|---|
| Changes go through a PR | AGENTS.md: never commit directly to `main` |
| Required checks: Repo checks, Naming, Secret scan | The workflows in `.github/workflows/` |
| No force pushes, no deletion | Keeps history and tags safe |
| Admins can bypass, but only when merging a PR | For an emergency merge with a failing check. Both developers are admins, so a bypass that allowed direct pushes would protect nothing |
| Approving reviews required: **0** | Agents open PRs under the developer's own account. Raise to 1 when both developers agree |

The repo already has a ruleset called "Require PRs" from December 14. It's disabled and targets no branches, so it does nothing. Applying the file updates it in place.

**Apply or update** (bash):

```bash
id=$(gh api repos/{owner}/{repo}/rulesets --jq '.[] | select(.name=="Require PRs") | .id')
if [ -n "$id" ]; then
  gh api --method PUT "repos/{owner}/{repo}/rulesets/$id" --input .github/rulesets/main.json
else
  gh api --method POST repos/{owner}/{repo}/rulesets --input .github/rulesets/main.json
fi
```

PowerShell:

```powershell
$id = gh api repos/{owner}/{repo}/rulesets --jq '.[] | select(.name=="Require PRs") | .id'
if ($id) { gh api --method PUT "repos/{owner}/{repo}/rulesets/$id" --input .github/rulesets/main.json }
else     { gh api --method POST repos/{owner}/{repo}/rulesets --input .github/rulesets/main.json }
```

A required check only counts once it has run at least once, so apply the ruleset after the PR that adds the workflows has merged. When DRIFT-8 adds the Unity test workflow, add its job name to `required_status_checks` here and re-apply.

## Other settings

| Setting | State on Dec 17, 2026 | Command |
|---|---|---|
| Delete head branches after merge | Off | `gh api --method PATCH repos/{owner}/{repo} -F delete_branch_on_merge=true` |
| Secret scanning | Off | see below |
| Push protection (blocks a push that contains a secret) | Off | see below |
| Dependabot alerts | Off | `gh api --method PUT repos/{owner}/{repo}/vulnerability-alerts` |

Secret scanning and push protection are free for public repos:

```bash
echo '{"security_and_analysis":{"secret_scanning":{"status":"enabled"},"secret_scanning_push_protection":{"status":"enabled"}}}' \
  | gh api --method PATCH repos/{owner}/{repo} --input -
```

Check the current state of all of them:

```bash
gh api repos/{owner}/{repo} --jq '{delete_branch_on_merge, security_and_analysis}'
gh api repos/{owner}/{repo}/rulesets
```
