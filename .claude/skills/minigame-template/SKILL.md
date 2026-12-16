---
name: minigame-template
description: The standard structure for Driftward Colonies pop-up minigames, short 10 to 20 second games that pay out Crystals and offer a rewarded ad to double the payout. Gives the folder layout, the shared classes, the reward and ad rules, and the tests every minigame needs. Use whenever a developer asks to add, design, build, change or rebalance a minigame, mini-game, bonus game or pop-up game, or the shared minigame code. Invoke as /minigame-template <minigame idea>.
---

# minigame-template

Every minigame is built the same way, so they share one popup, one timer, one reward path and one ad path. A new minigame only writes its own gameplay.

For the overall order of work (design note, ticket, branch, tests, PR), follow the feature-recipe skill. This skill is what goes in the "build" step.

## What a minigame is

| | |
|---|---|
| Length | 10 to 20 seconds of play, set per minigame |
| Controls | One thumb, portrait, tap or swipe. No text entry, no tilt |
| Outcome | A score from 0 to 1. No losing: a bad round still pays the minimum |
| Reward | Crystals, from `minReward` at score 0 up to `maxReward` at score 1 |
| Double | After the round, the player may watch a rewarded ad to double that payout, once |
| Offline | Plays and pays offline. With no ad available, the Double button is hidden and nothing else changes |
| Trigger | Pops up on top of the colony; the colony keeps earning while it's open |

**Not decided. Ask, don't pick one** (from AGENTS.md and for minigames):

- Which ad SDK. Code only talks to `IRewardedAds`; nothing imports an SDK until a ticket picks one.
- What premium (no-ads) players get instead of Double: always doubled, never, or a daily limit.
- How often minigames appear (a timer, a tap on something in the colony, a goal reward) and any daily cap.
- The Crystal amounts. Propose them in the design note; don't invent them in code.

## Files

```
Assets/Scripts/Minigames/                 shared code, written once
  MinigameDefinition.cs                   ScriptableObject: id, name, duration, rewards, prefab
  MinigameBase.cs                         MonoBehaviour every minigame inherits
  MinigameReward.cs                       pure C#: score → Crystals, doubling
  MinigameRunner.cs                       opens the popup, runs the timer, pays out, offers Double
  IRewardedAds.cs                         ad interface plus NoAds (always unavailable)
  ICrystalWallet.cs                       where Crystals go
Assets/Scripts/Minigames/<Name>/          one folder per minigame
  <Name>Minigame.cs                       inherits MinigameBase; only this game's play
Assets/Data/Minigames/<Name>.asset        its MinigameDefinition
Assets/Prefabs/Minigames/<Name>.prefab    its popup content, under the shared popup frame
Assets/Tests/Editor/Minigames/
  MinigameRewardTests.cs                  shared, written once
  <Name>MinigameTests.cs                  this game's scoring rules
```

All of it stays in the `Driftward` assembly (`Assets/Scripts/Driftward.asmdef`) and the `Driftward.Minigames` namespace. Every new file and folder gets its `.meta` from Unity: run the unity-check skill's `compile`, which imports them. Never write a `.meta` by hand.

## The first minigame builds the shared code

If `Assets/Scripts/Minigames/MinigameBase.cs` doesn't exist yet, the first minigame's ticket also writes the shared files. Start from the sketches in this skill's `templates/` folder. They are reference text, not files to copy unchanged: check them against the current code (how Crystals are stored, the save format, the UI style) and adapt.

- **Crystals.** If no Crystal currency exists in `Assets/Scripts/Economy/` and the save data, ask before adding one: it changes the save format (`ColonySaveData.CurrentVersion` goes up, with a migration).
- **Popup frame.** One shared prefab, `Assets/Prefabs/Minigames/MinigamePopup.prefab`: dimmed background, title, timer bar, a content slot for the minigame's prefab, and the result panel (Crystals won, Collect, Double). Keep scene and prefab edits small, and list each in the PR.

## Writing a minigame

A minigame overrides three things and nothing else:

```csharp
public sealed class MeteorTapMinigame : MinigameBase
{
    protected override void OnBegin() { /* spawn the first things to tap */ }
    protected override void OnTick(float secondsLeft) { /* move things, spawn more */ }
    protected override float Score() => Mathf.Clamp01(hits / (float)targetHits);
}
```

- Call nothing in `MinigameRunner` and never touch the wallet. The runner ends the round when the timer runs out, or when the game calls `Finish()` early.
- Keep scoring in a plain method or a small pure C# class so it can be tested without a scene.
- Use unscaled time (`Time.unscaledDeltaTime`) in case the game is paused behind the popup.
- Low-poly and readable at phone size: targets at least about 120 px on a 1080 px wide screen.
- No new package or SDK (AGENTS.md).

## Tests

Every minigame PR has EditMode tests (`Assets/Tests/Editor/Minigames/`), run with the unity-check skill:

- `MinigameRewardTests` (shared): score 0 pays `minReward`, score 1 pays `maxReward`, scores outside 0 to 1 are clamped, Double pays exactly twice, and Double can only be used once per round.
- `<Name>MinigameTests`: the scoring rule for a perfect, an average and a bad round.
- A `MinigameDefinition` check: duration between 10 and 20 seconds, `minReward` at least 1 and not above `maxReward`.

Then a screenshot of the popup in a sandbox scene (unity-check `screenshot`), looked at before it goes in the PR.

## Done means

- Plays start to finish in 10 to 20 seconds and pays Crystals at any score.
- Double appears only when `IRewardedAds.IsReady`, pays once, and nothing breaks when the ad fails or is closed early (the player keeps the base payout).
- Works with the network off.
- The PR's "How it was tested" lists the test counts and the screenshot.
