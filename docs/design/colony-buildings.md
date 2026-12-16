# Colony buildings: the resource chain

Status: second playable version (round 2 added crews, the Fusion Reactor, the Spaceport and the goal line), in the `MoneyLoopTest` sandbox scene. Every number below is a starting value for tuning. They all live in `Assets/Data/BuildingCatalog.asset`, so you can change them in the Inspector without touching code.

## The idea

The colony earns **credits**, the only thing you save up. Most buildings don't earn credits directly. They make things other buildings need, every second:

```
Life support
  Solar Panel                     -> Power
  Ice Extractor   Power           -> Water
  Hydroponics     Power, Water    -> Food
  Hab Dome        Power, Water, Food  -> Colonists (workers) + credits

Industry (every building here needs a crew of Colonists)
  Ore Drill       Power           -> Ore
  Cargo Launcher  Power, Ore      -> credits
  Fusion Reactor  Ore             -> lots of Power   (feeds back into everything)
  Spaceport       Power, Food     -> lots of credits (the end goal)
```

The two halves of the colony depend on each other:

- **Colonists are workers.** Hab Domes house them. The Ore Drill needs a crew of 6, the Cargo Launcher and Fusion Reactor 10 each, the Spaceport 15. Build industry faster than housing and it slows down.
- **The Fusion Reactor closes a loop.** It turns Ore into a lot of Power, and Ore Drills need Power. Once you have one, Solar Panels stop being the only answer to a Power shortage. Spend Ore on the Reactor, or ship it with the Launcher?
- **The Spaceport is this planet's end goal.** It needs everything at once: Power, Food from the farms, and the biggest crew. It's also the natural place to hang "travel to the next planet" later.

Power, Water, Food, Colonists and Ore are **flows**. They are never stored. Each second, the game compares how much is made with how much is needed.

- **Satisfaction** of a resource = made ÷ needed, at most 100%.
- A building runs at the satisfaction of its **scarcest input**. That is its efficiency, shown as "Running at 83%".
- What it makes and what it earns are both multiplied by that efficiency.
- A shortage spreads down the chain. Too little Power slows the Ice Extractors, so there's less Water. Less Water slows the Farms, so there's less Food. Less Food slows the Hab Domes, which earn fewer credits. One more Solar Panel fixes the whole line.
- What a building **uses** is always its full amount, whatever its efficiency. Slowing down doesn't reduce its demand.
- A loop (Reactor ↔ Drill) settles at the best level it can sustain. If a loop can't feed itself (say a Reactor making less Power than its drills use, with no Solar Panels), it winds down to zero. There's a test for each case.

**Helping the player read the chain:**

- Each row has a **"Needed by"** line, for example "Needed by: Ice Extractor, Hydroponics Farm +3 more". Locked buildings stay secret and are only counted. Buildings that earn credits say "Earns credits".
- A **goal line** under the resource bar suggests one next step, in this order:
  1. fix the worst shortage ("Power is running short. Build a Solar Panel.")
  2. try a new building, or work toward the next unlock, if it's affordable within about 2 minutes
  3. otherwise build whatever earns the most credits per credit, or finish the next x2 bonus if it's within 5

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
| Ore Drill | 3,000 | 14% | 3 Power, 6 Colonists | 5 Ore |
| Cargo Launcher | 25,000 | 15% | 5 Power, 10 Ore, 10 Colonists | 150 credits (15 per Ore) |
| Fusion Reactor | 60,000 | 15% | 5 Ore, 10 Colonists | 150 Power |
| Spaceport | 300,000 | 15% | 50 Power, 40 Food, 15 Colonists | 500 credits |

### Round 2: what changed, and why

| Change | Why |
|---|---|
| The Ore Drill needs 6 Colonists and the Cargo Launcher 10 | Colonists did nothing before. Small crews (2 and 3) were never short in the sim, because Hab Domes are bought for their credits anyway. 6 and 10 make housing matter (Colonists are short about 6% of the time) without long stalls |
| New: Fusion Reactor (60K, 5 Ore + 10 crew → 150 Power) | Gives Ore a second use and a choice. With 10 Ore it starved the Cargo Launchers, and Ore stayed short for up to 11 minutes. At 5 Ore the longest Ore shortage is under 4 minutes |
| New: Spaceport (300K, 500 credits/sec) | Without it, growth flattened after about 1.5 hours and waits reached 7 minutes. At 3M it was a 12–14 minute save-up. At 300K the longest wait in 2 hours is about 3 minutes |
| The simulator's shortage fixer now picks the cheapest Power per unit, not the cheapest building | Otherwise it bought the 100th Solar Panel instead of a Reactor |

### Round 1: what changed from the first draft, and why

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

`Assets/Tests/Editor/Balance/BalanceSimulator.cs` plays two simulated hours using the real economy code, one second at a time, with three bot players:

- **Greedy:** saves up for whatever adds the most credits/sec per credit spent. It counts the support buildings needed to keep a new building running, and works toward the next unlock when nothing else pays yet.
- **Guided:** a new player who just does what the goal line says.
- **Cheapest:** buys the cheapest thing it can afford, whenever it can. It's a careless player who ignores the goal line.

To run it: Window > General > Test Runner > EditMode > `BalanceSimTests` > right-click > Run. It's marked Explicit, so it never runs with the normal tests. It prints a report to the Console and to `Temp/balance_report.txt`.

### Targets and results (Greedy player)

| Target | First draft | Round 1 | Round 2 (now) |
|---|---|---|---|
| First Hab Dome in about 1–2 min | 2m22s | 1m49s | **1m49s** ✓ |
| Ore Drill unlocked around 5–10 min | 2m46s | 2m26s | 2m26s ✗ (see below) |
| First Ore Drill bought | 6m10s | 11m27s | 11m27s |
| First Cargo Launcher around 15–25 min | 7m13s | 14m41s | **14m41s** ≈ |
| First Fusion Reactor | – | – | 24m24s |
| First Spaceport | – | – | 31m37s |
| No long flat stretch (wait between purchases) | 4m22s | 6m52s | **3m24s** over the full 2 hours |
| Shortages come up often and are fixed by 1–2 purchases | Ore short 50%, longest 16m43s | Ore short 9%, longest 59s | Ore short 16%, longest 3m41s, below 80% for only 1 minute in total. Colonists short 6%, longest 1m23s. Power, Water, Food never stay short more than 1m21s |
| Credits/sec at 1 / 5 / 15 / 30 / 60 / 120 min | 3 / 193 / 1.4K / 4.3K / 5.2K / 15.6K | 3 / 55 / 393 / 1.9K / 8.1K / 12.6K | 3 / 55 / 393 / 1.5K / 8.0K / **21.4K** |
| First milestone (25 / 50 of something) | 6m25s / 27m44s | 9m59s / 75m04s | 9m59s / 46m03s |

The first 15 minutes are unchanged from round 1: crews only start to matter once the colony has several drills and launchers.

### The goal line works

| | First Hab Dome | First Cargo Launcher | First Spaceport | Credits/sec at 15 / 60 / 120 min | Longest wait |
|---|---|---|---|---|---|
| Cheapest (ignores the goal) | 13m53s | 100m11s | never | 7 / 251 / 939 | 1m20s |
| Guided (follows the goal) | **1m49s** | **18m33s** | **43m07s** | 91 / 5.6K / 20.6K | 3m08s |
| Greedy (plays well) | 1m49s | 14m41s | 31m37s | 393 / 8.0K / 21.4K | 3m24s |

A player who only follows the goal line ends up nearly as strong as one who plans well. That fixes round 1's "a careless player stalls early".

The goal's 2-minute patience matters. With no limit, the guided player saved for 18 minutes for an Ore Drill unlock while earning 23 credits/sec.

### Things to know

- **The Ore Drill shows up early (about 2.5 min) but takes until about 11 min to afford.** Three Hab Domes come quickly once food is flowing, and unlocking is by count, not by money. Pushing the unlock to 5–10 min would mean unlocking at 5 instead of 3. I tried that: it also slows the first Hab Dome to about 3 minutes. I kept 3. A locked-but-visible goal is a fair reason to keep playing, and the goal line won't push the player toward it until it's within about 2 minutes.
- **The Spaceport comes at about 30–45 minutes,** then it's the main source of growth. Milestones 100 and 200 are still never reached in 2 hours. That's the place for a next planet, upgrades or prestige.
- **Past 2 hours the game slows down gently.** In a 4-hour run, waits between purchases grow to about 6–7 minutes by hour 4, and the first 100-building bonus arrives around 3.5 hours. That's normal for an idle game, since offline earnings carry players between sessions. It's still the point where new content should start.
- **Ore is the most contested resource,** shared by the Launchers and Reactors. That's on purpose, but if playtesters find Ore shortages annoying, lower the Reactor's Ore use or raise the Drill's output.
- **The Greedy bot's Ore is short 16% of the time, but mostly only slightly.** It's below 80% for about a minute in total over 2 hours.

### Future ideas (not built)

These came up while designing round 2. They're worth deciding on together:

- **Oxygen** as a fourth life-support resource: an Oxygen Generator turns Water and Power into Oxygen, and Hab Domes need it.
- **Stored materials:** Metal from the Ore Drill that piles up like credits and is spent on bigger buildings, as a second cost besides credits. That adds a choice: sell Ore with the Cargo Launcher, or keep it to build with. It's a bigger change, since every resource today is a per-second flow.
- **Buildings on the map:** show each building on the top-down view instead of only as a list row.

## Save files

The save format is now version 2. It stores credits and a count per building, by id (`solar_panel`, `hab_dome` and so on), so names can change and the list can be reordered safely.

Old version 1 saves had a single upgrade instead of buildings. Those upgrades don't map onto the new chain, since a Solar Panel on its own earns nothing. So the player gets back every credit they spent on upgrades (10, then 15% more each level), on top of their saved credits, and starts the chain with the HQ. That's simpler than guessing which buildings to give them, and no one loses value.
