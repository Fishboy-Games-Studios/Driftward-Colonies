/*
╔═ ColonyEconomy.cs ════════════════════════════════════════════════════════════════════
║  game logic · economy
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      "Colony" object  →  FullGame and MoneyLoopTest scenes
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using Driftward.Daily;
using Driftward.Onboarding;
using Driftward.Drift;
using Driftward.Minigames;
using Driftward.Research;
using Driftward.Save;
using UnityEngine;
using UnityEngine.Serialization;

namespace Driftward.Economy
{
    /*
    ┏━ ColonyEconomy ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  runs the colony model each frame, pays offline time, saves
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour, ICrystalWallet
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      settings              EconomySettings    tuned in the Inspector
    ┃      catalog               BuildingCatalog    buildings, prices, output
    ┃      driftSettings         DriftSettings      null turns drifting off
    ┃      researchSettings      ResearchSettings   null turns research off
    ┃      dailySettings         DailySettings      null turns daily rewards off
    ┃      shouldUseSaveFile     bool               true
    ┃      autoSaveInterval      float              30 s, min 1
    ┃      LastOfflineEarnings   double             0 if no save, latest return
    ┃      LastOfflineDuration   TimeSpan           zero if no save, latest return
    ┃      Resumed               event Action       after background time is paid
    ┃      Drift                 DriftProgress      null without Drift Settings
    ┃      Drifted               event Action       after the new colony exists
    ┃      PlanetJumped          event Action       after a playtest jump
    ┃      Research              ResearchLab        null without Research Settings
    ┃      ResearchFinished      event Action<ResearchItem>
    ┃      Daily                 DailyRewards       null without Daily Settings, lasts across drifts
    ┃      ProgressReset         event Action       after StartOver
    ┃      Tutorial              Tutorial           lasts across drifts, done for good once ended
    ┃      Intro                 StoryIntro         first launch, or a playtest replay
    ┃      Now                   DateTime           UTC, plus playtest skips
    ┃      PlaytestClockOffset   TimeSpan           zero outside playtests
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TryBuyBuilding(int)                               →  bool
    ┃      TryStartProject()                                 →  bool
    ┃      TryStartResearch(ResearchItem)                    →  bool
    ┃      TryDrift(IEnumerable<Leader>)                     →  bool
    ┃      AddCrystals(int, string)                          →  void
    ┃      GetResearchModifiers(ResearchLab, DriftProgress)  →  ColonyModifiers
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      "Colony" scene object   lives for the scene
    */
    public class ColonyEconomy : MonoBehaviour, ICrystalWallet
    {
        private const string PlaytestClockKey = "Driftward.PlaytestClockOffsetTicks";

        private const double SecondsPerHour = 3600.0;

        // [SerializeField] makes a private field show up in the Inspector,
        // so the numbers can be tuned in Unity without editing code.
        [SerializeField] private EconomySettings settings = new EconomySettings();

        [Tooltip("The buildings the player can buy, and their prices and output.")]
        [SerializeField] private BuildingCatalog catalog;

        [Tooltip("When drifting unlocks, the set order of planets, the past-colony bonus and the council.")]
        [SerializeField] private DriftSettings driftSettings;

        [Tooltip("The Research Lab's items, study times and special buildings.")]
        [SerializeField] private ResearchSettings researchSettings;

        [Tooltip("Daily missions and the daily login gift.")]
        [SerializeField] private DailySettings dailySettings;

        [FormerlySerializedAs("useSaveFile")]
        [Tooltip("Save to the device and load on start. Turn off to always start fresh.")]
        [SerializeField] private bool shouldUseSaveFile = true;

        [Tooltip("Seconds between automatic saves while playing.")]
        [SerializeField, Min(1f)] private float autoSaveInterval = 30f;

        private ColonyEconomyModel model;
        private DriftProgress drift;
        private ResearchLab research;
        private DailyRewards daily;
        private Tutorial tutorial = new Tutorial();
        private readonly StoryIntro intro = new StoryIntro();
        private float secondsUntilAutoSave;

        public ResearchLab Research => research;

        public DailyRewards Daily => daily;

        public Tutorial Tutorial => tutorial;

        public StoryIntro Intro => intro;

        public event Action<ResearchItem> ResearchFinished;

        public DriftProgress Drift => drift;

        public event Action Drifted;

        public double Credits => model.Credits;
        public double CreditsPerSecond => model.CreditsPerSecond;

        public ColonyEconomyModel Model => model;

        public double LastOfflineEarnings { get; private set; }

        public TimeSpan LastOfflineDuration { get; private set; }

        // Unity calls Awake once, when the object is created, before the first frame.
        private void Awake()
        {
            if (catalog == null)
            {
                Debug.LogWarning("ColonyEconomy has no Building Catalog, so there is nothing to buy.", this);
            }

            drift = driftSettings != null ? new DriftProgress(driftSettings) : null;
            playtestClockOffset = shouldUseSaveFile && Debug.isDebugBuild ? LoadPlaytestClockOffset() : TimeSpan.Zero;
            secondsUntilAutoSave = autoSaveInterval;
            ColonySaveData save = shouldUseSaveFile ? SaveSystem.Load(SaveSystem.DefaultPath) : null;
            drift?.ReadFrom(save);
            daily = dailySettings != null ? new DailyRewards(dailySettings) : null;
            daily?.ReadFrom(save);
            tutorial.ReadFrom(save);
            intro.ReadFrom(save);
            UpdateClock();
            model = CreateColony();
            research?.ReadFrom(save);
            RefreshResearchModifiers();

            if (save != null)
            {
                model.LoadFrom(save);
                TimeSpan away = Now - save.SavedAtUtc;
                LastOfflineDuration = away > TimeSpan.Zero ? away : TimeSpan.Zero;
                LastOfflineEarnings = ApplyTimeAway(away);
                if (LastOfflineEarnings > 0)
                {
                    Debug.Log($"Welcome back! Your colony earned {LastOfflineEarnings:0} credits while you were away.");
                }
            }
        }

        /*
        ┌─ ColonyEconomy ─────────────────────────────────
        │  catches the colony up on time away, capped like offline
        ├─ out ───────────────────────────────────────────
        │      double   credits earned
        ├─ example ───────────────────────────────────────
        │      10/s, away 2 h, cap 8 h  →  72000
        */
        private double ApplyTimeAway(TimeSpan away)
        {
            double earned = model.ApplyOfflineEarnings(away);
            daily?.AddMissionProgress(MissionKind.EarnCredits, earned);
            TickStudyWhileAway(away);
            return earned;
        }

        // Colonists keep studying while away, up to the same limit as earnings.
        private void TickStudyWhileAway(TimeSpan away)
        {
            double studySeconds = Math.Min(Math.Max(0, away.TotalSeconds), model.MaxOfflineHours * SecondsPerHour);
            if (research?.TickStudy(studySeconds, model.Modifiers.ResearchSpeedMultiplier) != null)
            {
                RefreshResearchModifiers();
            }
        }

        private ColonyEconomyModel CreateColony()
        {
            research = researchSettings != null ? new ResearchLab(researchSettings) : null;
            ColonyModifiers modifiers = drift?.GetModifiers();
            PlanetRules planet = drift?.Planet;
            return catalog != null
                ? new ColonyEconomyModel(settings, catalog.Buildings, catalog.Rules, modifiers, planet)
                : new ColonyEconomyModel(settings, null, null, modifiers, planet);
        }

        /*
        ┌─ ColonyEconomy ─────────────────────────────────
        │  starts a new colony on the next planet; only Crystals carry over
        ├─ example ───────────────────────────────────────
        │      Village colony, 3 leaders picked  →  true, fresh colony with council
        */
        public bool TryDrift(IEnumerable<Leader> chosen)
        {
            if (drift == null || !drift.TryDrift(model, chosen, research?.DoneCount ?? 0))
            {
                return false;
            }

            // Research and the community building start over with the new colony.
            int crystals = model.Crystals;
            model = CreateColony();
            RefreshResearchModifiers();
            model.AddCrystals(crystals);
            SaveNow();
            Drifted?.Invoke();
            return true;
        }

        // Unity calls Update once every frame. Time.deltaTime is the seconds
        // since the last frame, so earnings per second are the same on a
        // fast phone and a slow one.
        private void Update()
        {
            daily?.AddMissionProgress(MissionKind.EarnCredits, model.BoostedCreditsPerSecond * Time.deltaTime);
            model.Tick(Time.deltaTime);
            ResearchItem finished = research?.TickStudy(Time.deltaTime, model.Modifiers.ResearchSpeedMultiplier);
            if (finished != null)
            {
                RefreshResearchModifiers();
                SaveNow();
                ResearchFinished?.Invoke(finished);
            }

            secondsUntilAutoSave -= Time.unscaledDeltaTime;
            if (secondsUntilAutoSave <= 0)
            {
                secondsUntilAutoSave = autoSaveInterval;
                UpdateClock();
                SaveNow();
            }
        }

        // Phones "pause" an app when the player switches away, and may close
        // it without warning after that, so this is the important save.
        // check:allow one-thing Unity's signature; paused picks leaving or returning
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveNow();
                pausedAtUtc = Now;
            }
            else
            {
                // Back from the background: maybe a new day.
                UpdateClock();
                ApplyTimeInBackground();
            }
        }

        // When the app was last sent to the background, or null while it's in front.
        private DateTime? pausedAtUtc;

        public event Action Resumed;

        /*
        ┌─ ColonyEconomy ─────────────────────────────────
        │  pays time spent in the background like time away
        ├─ example ───────────────────────────────────────
        │      3/s, 2 h in the background  →  +21600 credits
        */
        private void ApplyTimeInBackground()
        {
            if (pausedAtUtc == null)
            {
                return;
            }

            // Unity caps a frame's time at a fraction of a second, so without
            // this the colony would earn nothing while the app sat in memory.
            TimeSpan away = Now - pausedAtUtc.Value;
            pausedAtUtc = null;
            LastOfflineDuration = away > TimeSpan.Zero ? away : TimeSpan.Zero;
            LastOfflineEarnings = ApplyTimeAway(away);
            SaveNow();
            Resumed?.Invoke();
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }

        public bool TryBuyBuilding(int index)
        {
            bool bought = model.TryBuy(index);
            if (bought)
            {
                daily?.AddMissionProgress(MissionKind.BuyBuildings);
                tutorial.TryAdvanceOnBuy();
                SaveNow();
            }

            return bought;
        }

        public bool TryChooseUpgrade(int index, int choice)
        {
            bool chosen = model.TryChooseUpgrade(index, choice);
            if (chosen)
            {
                SaveNow();
            }

            return chosen;
        }

        public event Action PlanetJumped;

        /*
        ┌─ ColonyEconomy ─────────────────────────────────
        │  starts a fresh colony on that planet, for playtesting
        ├─ example ───────────────────────────────────────
        │      2  →  new colony; Crystals and council kept
        */
        public void SkipToPlanet(int planetIndex)
        {
            if (drift == null)
            {
                return;
            }

            int crystals = model.Crystals;
            drift.SetPlanetIndex(planetIndex);
            model = CreateColony();
            RefreshResearchModifiers();
            model.AddCrystals(crystals);
            SaveNow();
            PlanetJumped?.Invoke();
        }

        public void AddPlaytestCredits(double credits)
        {
            model.AddCredits(credits);
            SaveNow();
        }

        public void AddPlaytestCrystals(int crystals)
        {
            model.AddCrystals(crystals);
            SaveNow();
        }

        /*
        ┌─ ColonyEconomy ─────────────────────────────────
        │  moves the playtest clock on, as if the player left that long
        ├─ out ───────────────────────────────────────────
        │      double   credits earned, offline cap applied
        ├─ example ───────────────────────────────────────
        │      10/s, 1 day, cap 8 h  →  288000, and a new day
        */
        public double SkipPlaytestTime(TimeSpan time)
        {
            if (time <= TimeSpan.Zero)
            {
                return 0;
            }

            playtestClockOffset += time;
            SavePlaytestClockOffset(playtestClockOffset);
            double earned = ApplyTimeAway(time);
            UpdateClock();
            SaveNow();
            return earned;
        }

        public void ShowIntroAgain()
        {
            intro.ShowAgain();
            SaveNow();
        }

        // ─── playtest clock ──────────────────────────────────────────────

        // Skipping time moves this clock forward instead of the device's. With a
        // save file it's kept between launches, so daily rewards don't see the
        // clock jump back. Only the editor and development builds ever read it.
        private TimeSpan playtestClockOffset;

        public DateTime Now => DateTime.UtcNow + playtestClockOffset;

        public TimeSpan PlaytestClockOffset => playtestClockOffset;

        private static TimeSpan LoadPlaytestClockOffset() =>
            long.TryParse(PlayerPrefs.GetString(PlaytestClockKey, "0"), out long ticks) && ticks > 0 ? new TimeSpan(ticks) : TimeSpan.Zero;

        private void SavePlaytestClockOffset(TimeSpan offset)
        {
            if (!shouldUseSaveFile)
            {
                return;
            }

            if (offset > TimeSpan.Zero)
            {
                PlayerPrefs.SetString(PlaytestClockKey, offset.Ticks.ToString());
            }
            else
            {
                PlayerPrefs.DeleteKey(PlaytestClockKey);
            }

            PlayerPrefs.Save();
        }

        public bool TryStartProject()
        {
            bool started = model.TryStartProject();
            if (started)
            {
                daily?.AddMissionProgress(MissionKind.StartProject);
                SaveNow();
            }

            return started;
        }

        public bool TryStartResearch(ResearchItem item)
        {
            bool started = research != null && research.TryStart(item, model);
            if (started)
            {
                daily?.AddMissionProgress(MissionKind.StudyResearch);
                SaveNow();
            }

            return started;
        }

        public bool TryChooseCommunityBuilding(string id)
        {
            bool built = research != null && research.TryChooseCommunityBuilding(id);
            if (built)
            {
                RefreshResearchModifiers();
                SaveNow();
            }

            return built;
        }

        private void RefreshResearchModifiers()
        {
            model.SetExtraModifiers(GetResearchModifiers(research, drift));
        }

        /*
        ┌─ ColonyEconomy ─────────────────────────────────
        │  sums what research adds, council perks included; static for the sim
        ├─ example ───────────────────────────────────────
        │      no lab, no council  →  no changes
        */
        public static ColonyModifiers GetResearchModifiers(ResearchLab lab, DriftProgress drift)
        {
            ColonyModifiers extra = lab?.GetModifiers() ?? new ColonyModifiers();
            double councilPerk = extra.CouncilBonus;
            if (drift != null && councilPerk != 0)
            {
                foreach (Leader leader in drift.Council)
                {
                    extra.Add(leader.Bonus, councilPerk);
                }
            }

            return extra;
        }

        public void AddCrystals(int crystals, string reason)
        {
            // Leaders such as the Explorer change what minigames pay.
            model.AddCrystals((int)Math.Round(crystals * model.Modifiers.CrystalMultiplier));
            if (reason != null && reason.StartsWith("minigame:", StringComparison.Ordinal))
            {
                // A round pays exactly once, so this counts each minigame played.
                daily?.AddMissionProgress(MissionKind.PlayMinigames);
            }

            SaveNow();
        }

        public bool TryBuySunnySpell()
        {
            bool bought = model.TryBuySunnySpell();
            if (bought)
            {
                daily?.AddMissionProgress(MissionKind.BuyBoost);
                SaveNow();
            }

            return bought;
        }

        /*
        ┌─ ColonyEconomy ─────────────────────────────────
        │  spends Crystals on a Time Skip, saving when bought
        ├─ out ───────────────────────────────────────────
        │      double   credits paid, 0 if not bought
        ├─ example ───────────────────────────────────────
        │      45 Crystals, 10/s, 30 min skip  →  18000
        */
        public double TryBuyTimeSkip()
        {
            double credits = model.TryBuyTimeSkip();
            if (credits > 0)
            {
                daily?.AddMissionProgress(MissionKind.BuyBoost);
                SaveNow();
            }

            return credits;
        }

        public void UpdateClock()
        {
            DateTime now = Now;
            daily?.UpdateClock(now, TimeZoneInfo.Local.GetUtcOffset(now));
        }

        public int ClaimDailyGift()
        {
            int crystals = daily?.ClaimGift() ?? 0;
            if (crystals > 0)
            {
                model.AddCrystals(crystals);
                SaveNow();
            }

            return crystals;
        }

        public int ClaimMission(int index)
        {
            int crystals = daily?.ClaimMission(index) ?? 0;
            if (crystals > 0)
            {
                model.AddCrystals(crystals);
                SaveNow();
            }

            return crystals;
        }

        public void SaveNow()
        {
            if (!shouldUseSaveFile || model == null)
            {
                return;
            }

            try
            {
                ColonySaveData data = model.CreateSaveData(Now);
                drift?.WriteTo(data);
                research?.WriteTo(data);
                daily?.WriteTo(data);
                tutorial.WriteTo(data);
                intro.WriteTo(data);
                SaveSystem.Save(data, SaveSystem.DefaultPath);
            }
            catch (Exception exception)
            {
                // A failed save shouldn't crash the game; it will try again later.
                Debug.LogWarning($"Couldn't save progress: {exception.Message}");
            }
        }

        public event Action ProgressReset;

        /*
        ┌─ ColonyEconomy ─────────────────────────────────
        │  erases all progress, save file included; volume settings are kept
        ├─ example ───────────────────────────────────────
        │      colony 4 with council  →  colony 1, first planet, fresh save
        */
        public void StartOver()
        {
            if (shouldUseSaveFile)
            {
                SaveSystem.RemoveSave(SaveSystem.DefaultPath);
            }

            drift = driftSettings != null ? new DriftProgress(driftSettings) : null;
            daily = dailySettings != null ? new DailyRewards(dailySettings) : null;
            tutorial = new Tutorial();
            if (playtestClockOffset != TimeSpan.Zero)
            {
                // A fresh start goes back to the real clock.
                playtestClockOffset = TimeSpan.Zero;
                SavePlaytestClockOffset(playtestClockOffset);
            }

            UpdateClock();
            model = CreateColony();
            RefreshResearchModifiers();
            LastOfflineEarnings = 0;
            LastOfflineDuration = TimeSpan.Zero;
            secondsUntilAutoSave = autoSaveInterval;
            SaveNow();
            ProgressReset?.Invoke();
        }

        // The ⋮ menu on this component in the Inspector gets a "Delete Save File"
        // item, handy for starting over while testing.
        [ContextMenu("Delete Save File")]
        private void RemoveSaveFile()
        {
            SaveSystem.RemoveSave(SaveSystem.DefaultPath);
            Debug.Log("Save file deleted. Press Play to start fresh.");
        }
    }
}
