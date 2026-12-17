using System;
using System.Collections.Generic;
using Driftward.Daily;
using Driftward.Onboarding;
using Driftward.Drift;
using Driftward.Minigames;
using Driftward.Research;
using Driftward.Save;
using UnityEngine;

namespace Driftward.Economy
{
    /// <summary>
    /// Connects the money math (ColonyEconomyModel) to Unity: it adds
    /// earnings every frame, loads the save when the game starts, pays out
    /// what the colony earned while the game was closed, and saves progress.
    ///
    /// Put this on one GameObject in the scene (for example an empty object
    /// called "Colony") and drag the BuildingCatalog asset into its slot.
    /// The HUD reads its numbers and calls TryBuyBuilding().
    /// </summary>
    public class ColonyEconomy : MonoBehaviour, ICrystalWallet
    {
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

        [Tooltip("Save to the device and load on start. Turn off to always start fresh.")]
        [SerializeField] private bool useSaveFile = true;

        [Tooltip("Seconds between automatic saves while playing.")]
        [SerializeField, Min(1f)] private float autoSaveInterval = 30f;

        private ColonyEconomyModel model;
        private DriftProgress drift;
        private ResearchLab research;
        private DailyRewards daily;
        private Tutorial tutorial = new Tutorial();
        private readonly StoryIntro intro = new StoryIntro();
        private float secondsUntilAutoSave;

        /// <summary>This colony's Research Lab. Null when no Research Settings asset is set.</summary>
        public ResearchLab Research => research;

        /// <summary>The daily gift and missions. Null when no Daily Settings asset is set. Lasts across drifts.</summary>
        public DailyRewards Daily => daily;

        /// <summary>The first-time tutorial. Lasts across drifts; done for good once finished or skipped.</summary>
        public Tutorial Tutorial => tutorial;

        /// <summary>The story shown the very first time the game opens, before the tutorial. Never comes back once seen.</summary>
        public StoryIntro Intro => intro;

        /// <summary>Raised when a research item finishes, with that item.</summary>
        public event Action<ResearchItem> ResearchFinished;

        /// <summary>Planets, past colonies and the council. Null when no Drift Settings asset is set.</summary>
        public DriftProgress Drift => drift;

        /// <summary>Raised after a drift, once the new colony exists.</summary>
        public event Action Drifted;

        public double Credits => model.Credits;
        public double CreditsPerSecond => model.CreditsPerSecond;

        /// <summary>The money math, for reading building counts, prices and output.</summary>
        public ColonyEconomyModel Model => model;

        /// <summary>Credits earned while the game was closed, paid out at start. 0 if none.</summary>
        public double LastOfflineEarnings { get; private set; }

        /// <summary>How long the game was closed before this start. Zero if there was no save.</summary>
        public TimeSpan LastOfflineDuration { get; private set; }

        // Unity calls Awake once, when the object is created, before the first frame.
        private void Awake()
        {
            if (catalog == null)
            {
                Debug.LogWarning("ColonyEconomy has no Building Catalog, so there is nothing to buy.", this);
            }

            drift = driftSettings != null ? new DriftProgress(driftSettings) : null;
            secondsUntilAutoSave = autoSaveInterval;
            ColonySaveData save = useSaveFile ? SaveSystem.Load(SaveSystem.DefaultPath) : null;
            drift?.ReadFrom(save);
            daily = dailySettings != null ? new DailyRewards(dailySettings) : null;
            daily?.ReadFrom(save);
            tutorial.ReadFrom(save);
            intro.ReadFrom(save);
            ObserveClock();
            model = NewColony();
            research?.ReadFrom(save);
            RefreshResearchModifiers();

            if (save != null)
            {
                model.LoadFrom(save);
                TimeSpan away = DateTime.UtcNow - save.SavedAtUtc;
                LastOfflineDuration = away > TimeSpan.Zero ? away : TimeSpan.Zero;
                LastOfflineEarnings = model.ApplyOfflineEarnings(away);
                daily?.Record(MissionKind.EarnCredits, LastOfflineEarnings);
                // Colonists keep studying while away, up to the same limit as earnings.
                double studySeconds = Math.Min(Math.Max(0, away.TotalSeconds), model.MaxOfflineHours * 3600.0);
                if (research?.Advance(studySeconds, model.Modifiers.ResearchSpeedMultiplier) != null)
                {
                    RefreshResearchModifiers();
                }
                if (LastOfflineEarnings > 0)
                {
                    Debug.Log($"Welcome back! Your colony earned {LastOfflineEarnings:0} credits while you were away.");
                }
            }
        }

        private ColonyEconomyModel NewColony()
        {
            research = researchSettings != null ? new ResearchLab(researchSettings) : null;
            ColonyModifiers modifiers = drift?.Modifiers();
            PlanetRules planet = drift?.Planet;
            return catalog != null
                ? new ColonyEconomyModel(settings, catalog.Buildings, catalog.Rules, modifiers, planet)
                : new ColonyEconomyModel(settings, null, null, modifiers, planet);
        }

        /// <summary>
        /// Leaves this colony behind and starts a new one on the next planet
        /// with the chosen leaders on its council. Crystals come along;
        /// credits, buildings, terraforming and boosts start over.
        /// Returns false if the colony can't drift yet.
        /// </summary>
        public bool TryDrift(IEnumerable<Leader> chosen)
        {
            if (drift == null || !drift.Drift(model, chosen, research?.DoneCount ?? 0))
            {
                return false;
            }

            // Research and the community building start over with the new colony.
            int crystals = model.Crystals;
            model = NewColony();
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
            daily?.Record(MissionKind.EarnCredits, model.BoostedCreditsPerSecond * Time.deltaTime);
            model.Tick(Time.deltaTime);
            ResearchItem finished = research?.Advance(Time.deltaTime, model.Modifiers.ResearchSpeedMultiplier);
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
                ObserveClock();
                SaveNow();
            }
        }

        // Phones "pause" an app when the player switches away, and may close
        // it without warning after that, so this is the important save.
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveNow();
            }
            else
            {
                // Back from the background: maybe a new day.
                ObserveClock();
            }
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }

        /// <summary>
        /// Buys one of the building at this position in the catalog, if the
        /// player can afford it. Returns true if it was bought.
        /// </summary>
        public bool TryBuyBuilding(int index)
        {
            bool bought = model.TryBuy(index);
            if (bought)
            {
                daily?.Record(MissionKind.BuyBuildings);
                tutorial.RecordBuy();
                SaveNow();
            }

            return bought;
        }

        /// <summary>Pays for and applies one of a building's two upgrades. Returns true if it was chosen.</summary>
        public bool TryChooseUpgrade(int index, int choice)
        {
            bool chosen = model.TryChooseUpgrade(index, choice);
            if (chosen)
            {
                SaveNow();
            }

            return chosen;
        }

        /// <summary>Raised after a playtest jump to another planet, once the new colony exists.</summary>
        public event Action PlanetJumped;

        /// <summary>
        /// For playtesting: starts a fresh colony on this planet in the set
        /// order, so each planet type can be tried without drifting there.
        /// Crystals, past colonies and the council are kept.
        /// </summary>
        public void PlaytestJumpToPlanet(int planetIndex)
        {
            if (drift == null)
            {
                return;
            }

            int crystals = model.Crystals;
            drift.JumpToPlanet(planetIndex);
            model = NewColony();
            RefreshResearchModifiers();
            model.AddCrystals(crystals);
            SaveNow();
            PlanetJumped?.Invoke();
        }

        /// <summary>For playtesting: adds credits, to reach later buildings and upgrades quickly.</summary>
        public void PlaytestGiftCredits(double credits)
        {
            model.AddCredits(credits);
            SaveNow();
        }

        /// <summary>Pays for and starts the next terraforming project. Returns true if it started.</summary>
        public bool TryStartProject()
        {
            bool started = model.TryStartProject();
            if (started)
            {
                daily?.Record(MissionKind.StartProject);
                SaveNow();
            }

            return started;
        }

        /// <summary>Pays for and starts studying a research item. Returns true if it started.</summary>
        public bool TryStartResearch(ResearchItem item)
        {
            bool started = research != null && research.TryStart(item, model);
            if (started)
            {
                daily?.Record(MissionKind.StudyResearch);
                SaveNow();
            }

            return started;
        }

        /// <summary>Builds the chosen community building in this colony. Returns true if built.</summary>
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

        /// <summary>
        /// Applies finished research and special buildings to the colony.
        /// Council research (Town Meetings) makes every leader's bonus bigger.
        /// </summary>
        private void RefreshResearchModifiers()
        {
            model.SetExtraModifiers(ResearchModifiers(research, drift));
        }

        /// <summary>What research adds to a colony, council perks included. Static so the balance sim can use it.</summary>
        public static ColonyModifiers ResearchModifiers(ResearchLab lab, DriftProgress drift)
        {
            ColonyModifiers extra = lab?.Modifiers() ?? new ColonyModifiers();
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

        /// <summary>Adds Crystals (from a minigame) and saves.</summary>
        public void AddCrystals(int crystals, string reason)
        {
            // Leaders such as the Explorer change what minigames pay.
            model.AddCrystals((int)Math.Round(crystals * model.Modifiers.CrystalMultiplier));
            if (reason != null && reason.StartsWith("minigame:", StringComparison.Ordinal))
            {
                // A round pays exactly once, so this counts each minigame played.
                daily?.Record(MissionKind.PlayMinigames);
            }

            SaveNow();
        }

        /// <summary>Spends Crystals on a Sunny Spell. Returns true if bought.</summary>
        public bool TryBuySunnySpell()
        {
            bool bought = model.TryBuySunnySpell();
            if (bought)
            {
                daily?.Record(MissionKind.BuyBoost);
                SaveNow();
            }

            return bought;
        }

        /// <summary>Spends Crystals on a Time Skip. Returns the credits it paid, 0 if not bought.</summary>
        public double TryBuyTimeSkip()
        {
            double credits = model.TryBuyTimeSkip();
            if (credits > 0)
            {
                daily?.Record(MissionKind.BuyBoost);
                SaveNow();
            }

            return credits;
        }

        /// <summary>Tells the daily clock the time; a new day brings a new gift and new missions.</summary>
        public void ObserveClock()
        {
            DateTime now = DateTime.UtcNow;
            daily?.Observe(now, TimeZoneInfo.Local.GetUtcOffset(now));
        }

        /// <summary>Claims today's login gift. Returns the Crystals paid, 0 if none.</summary>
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

        /// <summary>Claims one of today's finished missions. Returns the Crystals paid, 0 if none.</summary>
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

        /// <summary>Writes progress to the device now.</summary>
        public void SaveNow()
        {
            if (!useSaveFile || model == null)
            {
                return;
            }

            try
            {
                ColonySaveData data = model.ToSaveData(DateTime.UtcNow);
                drift?.WriteTo(data);
                research?.WriteTo(data);
                daily?.WriteTo(data);
                tutorial.WriteTo(data);
                intro.WriteTo(data);
                SaveSystem.Save(data, SaveSystem.DefaultPath);
            }
            catch (Exception e)
            {
                // A failed save shouldn't crash the game; it will try again later.
                Debug.LogWarning($"Couldn't save progress: {e.Message}");
            }
        }

        /// <summary>Raised after ResetProgress, once the fresh colony exists.</summary>
        public event Action ProgressReset;

        /// <summary>
        /// Erases all progress and starts over from the first colony on the
        /// first planet: buildings, credits, Crystals, past colonies, the
        /// council, research and the daily streak. The save file is deleted
        /// and a fresh one written. Device settings such as volume are kept,
        /// because they're stored apart from the save.
        /// </summary>
        public void ResetProgress()
        {
            if (useSaveFile)
            {
                SaveSystem.Delete(SaveSystem.DefaultPath);
            }

            drift = driftSettings != null ? new DriftProgress(driftSettings) : null;
            daily = dailySettings != null ? new DailyRewards(dailySettings) : null;
            tutorial = new Tutorial();
            ObserveClock();
            model = NewColony();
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
        private void DeleteSaveFile()
        {
            SaveSystem.Delete(SaveSystem.DefaultPath);
            Debug.Log("Save file deleted. Press Play to start fresh.");
        }
    }
}
