# Colony buildings: the resource chain

Status: first playable version, in the `MoneyLoopTest` sandbox scene. Every number below is a starting value for tuning. They all live in `Assets/Data/BuildingCatalog.asset`, so you can change them in the Inspector without touching code.

## The idea

The colony earns **credits**, the only thing you save up. Most buildings don't earn credits directly. They make things other buildings need, every second:

```
Solar Panel ──Power──┬──> Ice Extractor ──Water──┬──> Hydroponics Farm ──Food──> Hab Dome ──> credits
                     │                           └──────────────────────────────> (Hab Dome)
                     ├──> Ore Drill ──Ore──> Cargo Launcher ──> credits
                     └──> everything else
```

Power, Water, Food, Colonists and Ore are **flows**. They are never stored. Each second, the game compares how much is made with how much is needed.

- **Satisfaction** of a resource = made ÷ needed, at most 100%.
- A building runs at the satisfaction of its **scarcest input**. That is its efficiency, shown as "Running at 83%".
- What it makes and what it earns are both multiplied by that efficiency.
- A shortage spreads down the chain. Too little Power slows the Ice Extractors, so there's less Water. Less Water slows the Farms, so there's less Food. Less Food slows the Hab Domes, which earn fewer credits. One more Solar Panel fixes the whole line.
- What a building **uses** is always its full amount, whatever its efficiency. Slowing down doesn't reduce its demand.

**Unlocking:** each building appears once you own 3 of the one above it. Until then it shows as "???" with what's needed. The Solar Panel is always available.

**Milestones:** owning 25, 50, 100 and 200 of one building each doubles its output, up to x16 at 200. Each row shows "Next bonus at N" with a progress bar.

**Offline earnings:** credits/sec × time away, capped at 8 hours. Rates only change when you buy something, so this is exact. The "Welcome back" popup shows after at least a minute away.

**Planets later:** a roster is just a `BuildingCatalog` asset, so another planet could use its own catalog with its own buildings and numbers. Nothing about planets is built yet.

## The numbers

Amounts are per building, per second, at 100%. A new game starts with **50 credits**.

| Building | Cost | Each costs more by | Uses | Makes |
|---|---|---|---|---|
| Colony HQ (start with 1, can't buy) | – | – | – | 3 credits |
| Solar Panel | 10 | 12% | – | 4 Power |
| Ice Extractor | 20 | 13% | 2 Power | 3 Water |
| Hydroponics Farm | 45 | 13% | 2 Power, 2 Water | 3 Food |
| Hab Dome | 120 | 15% | 1 Power, 1 Water, 2 Food | 4 Colonists, 4 credits |
| Ore Drill | 3,000 | 14% | 3 Power | 5 Ore |
| Cargo Launcher | 25,000 | 15% | 5 Power, 10 Ore | 150 credits (15 per Ore) |

### What changed from the first draft, and why

| Number | First draft | Now | Why |
|---|---|---|---|
| Ice Extractor cost | 25 | 20 | Reach the first Hab Dome sooner |
| Hydroponics Farm cost | 60 | 45 | Same |
| Hab Dome cost | 150 | 120 | Same |
| Hab Dome growth | 14% | 15% | Slows the later Hab Domes a little, so they don't run away |
| Hab Dome colonists / credits | 5 colonists, 2 credits each = 10/sec | 4 colonists, 1 credit each = 4/sec | At 10/sec a Hab Dome paid for itself in 15 seconds and the game ran away: Cargo Launchers by minute 7 |
| Ore Drill cost | 2,000 | 3,000 | Pushes Cargo Launchers back toward minute 15 |
| Ore Drill output | 2 Ore | 5 Ore | Ore was short half the time, once for 16 minutes straight. Now 2 drills feed a launcher, so one or two purchases fix a shortage |
| Cargo Launcher cost | 10,000 | 25,000 | Same as the Ore Drill change |

Unchanged: the chain itself, the HQ's 3 credits/sec, the Solar Panel, unlocking at 3, milestones at 25/50/100/200, and the launcher's 15 credits per Ore.

## How it was tested

`Assets/Tests/Editor/Balance/BalanceSimulator.cs` plays two simulated hours using the real economy code, one second at a time, with two bot players:

- **Greedy:** saves up for whatever adds the most credits/sec per credit spent. It counts the support buildings needed to keep a new building running, and works toward the next unlock when nothing else pays yet.
- **Cheapest:** buys the cheapest thing it can afford, whenever it can. It's a careless player.

To run it: Window > General > Test Runner > EditMode > `BalanceSimTests` > right-click > Run. It's marked Explicit, so it never runs with the normal tests. It prints a report to the Console and to `Temp/balance_report.txt`.

### Targets and results (Greedy player)

| Target | First draft | Now |
|---|---|---|
| First Hab Dome in about 1–2 min | 2m22s | **1m49s** ✓ |
| Ore Drill unlocked around 5–10 min | 2m46s | 2m26s ✗ (see below) |
| First Ore Drill bought | 6m10s | 11m27s |
| First Cargo Launcher around 15–25 min | 7m13s | **14m41s** ≈ |
| No wait over ~3 min in the first hour | 2m05s | **3m02s** ≈ |
| Shortages come up often and are fixed by 1–2 purchases | Ore short 50% of the time, longest 16m43s | Ore short 9% of the time, longest **59s**. Power longest 22s, Food 17s |
| Credits/sec at 1 / 5 / 15 / 30 / 60 / 120 min | 3 / 193 / 1.4K / 4.3K / 5.2K / 15.6K | 3 / 55 / 393 / 1.9K / 8.1K / 12.6K |
| First milestone (25 of something) | 6m25s | 9m59s |

### Things to know

- **The Ore Drill shows up early (about 2.5 min) but takes until about 11 min to afford.** Three Hab Domes come quickly once food is flowing, and unlocking is by count, not by money. Pushing the unlock to 5–10 min would mean unlocking at 5 instead of 3. I tried that: it also slows the first Hab Dome to about 3 minutes. I kept 3. A locked-but-visible goal is a fair reason to keep playing.
- **A careless player can stall early.** The Cheapest bot keeps buying Solar Panels and Ice Extractors, because they're cheapest. They earn nothing on their own, so it doesn't get a Hab Dome until minute 14. A real player reads the rows, but a one-line hint like "Build a Hab Dome to earn credits" would make this hard to miss. That's worth a small ticket.
- **After about 1.5 hours growth flattens,** and waits stretch to around 7 minutes. That's the end of the current roster: there's nothing after the Cargo Launcher, and milestones 100 and 200 are never reached in 2 hours. More buildings, upgrades or planets would fill that gap.
- **Colonists are shown but nothing uses them yet.** The Hab Dome's credits are its colonists at work. They're there so a future building can need workers.

## Save files

The save format is now version 2. It stores credits and a count per building, by id (`solar_panel`, `hab_dome` and so on), so names can change and the list can be reordered safely.

Old version 1 saves had a single upgrade instead of buildings. Those upgrades don't map onto the new chain, since a Solar Panel on its own earns nothing. So the player gets back every credit they spent on upgrades (10, then 15% more each level), on top of their saved credits, and starts the chain with the HQ. That's simpler than guessing which buildings to give them, and no one loses value.
