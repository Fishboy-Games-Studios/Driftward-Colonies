# Releasing a version

The steps to cut a version of Driftward Colonies, in order. AGENTS.md has the rules; this is the checklist. An agent follows it only when a developer asks for a release.

## 1. Pick the version

Versions are `<major>.<minor>.<patch>`. Stay on `0.x` until the game launches in the stores.

| Bump | When |
|---|---|
| minor (`0.1.0` → `0.2.0`) | New features, or a build going to testers |
| patch (`0.2.0` → `0.2.1`) | Fixes only |
| pre-release (`0.2.0-beta.1`) | A test build you don't want marked as the latest release |

## 2. Bump it in Player Settings

In **Edit > Project Settings > Player**, change three numbers. **Version** applies to every platform; the other two are in the Android and iOS tabs under **Other Settings**:

| Setting | In `ProjectSettings.asset` | Rule |
|---|---|---|
| **Version** | `bundleVersion` | The new version, without the `v` |
| **Bundle Version Code** (Android) | `AndroidBundleVersionCode` | Whole number, +1 on every upload to Google Play |
| **Build** (iOS) | `buildNumber: iPhone` | +1 on every upload to App Store Connect |

The stores reject an upload whose code or build number isn't higher than the last one, even for the same version.

Change them in the editor, not by hand in the `.asset` file, and check that `ProjectSettings/ProjectSettings.asset` is the only file that changed.

## 3. Open a PR for the bump

Like any change: a branch such as `will/chore/DRIFT-40-release-0-2-0`, a commit `DRIFT-40 [chore]: Bump version to 0.2.0`, and a PR. All checks green, merged by a developer.

## 4. Smoke test the build

On a real device, built from the merged `main` with the build profiles (`unity build --profile Android ...`, see AGENTS.md):

- [ ] Fresh install starts, shows the intro and the tutorial
- [ ] Airplane mode: the game plays, and ads and purchases fail without breaking anything
- [ ] Close and reopen: the save loads, offline earnings pay out
- [ ] Settings shows the new version
- [ ] Settings has no Playtest tools card, which means the build isn't a development build
- [ ] Updating over the last released version keeps the colony
- [ ] No errors in the device log (`adb logcat -s Unity` on Android, Xcode's console on iOS)

## 5. Tag `main`

Only when a developer asks for the tag.

```bash
git switch main
git pull
git tag v0.2.0
git push origin v0.2.0
```

Pushing the tag runs the Release workflow, which publishes a GitHub Release with notes grouped by PR type. Read the notes; edit the release on GitHub if a PR landed in the wrong section.

## 6. Upload to the stores

**Not set up yet.** Still to do before the first store release:

- Google Play Console app, upload keystore and Play App Signing. The keystore never goes in the repo
- App Store Connect app, distribution certificate and provisioning profile
- Store listings, privacy policy URL and data-safety / privacy answers (they depend on the ad SDK, which isn't chosen yet)
- Builds on CI (DRIFT-9), so uploads come from a known build, not a developer's machine

Update this section as each one is set up.
