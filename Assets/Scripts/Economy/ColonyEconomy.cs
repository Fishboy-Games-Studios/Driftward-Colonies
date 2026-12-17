using System;
using System.Collections.Generic;
using Driftward.Drift;
using Driftward.Minigames;
using Driftward.Research;
using Driftward.Save;
using UnityEngine;

namespace Driftward.Economy
{
    /*
    ┏━ ColonyEconomy ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  runs the colony model each frame, pays offline time, saves
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour, ICrystalWallet
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      settings              EconomySettings   tuned in the Inspector
    ┃      catalog               BuildingCatalog   buildings, prices, output
    ┃      driftSettings         DriftSettings     null turns drifting off
    ┃      useSaveFile           bool              true
    ┃      autoSaveInterval      float             30 s, min 1
    ┃      LastOfflineEarnings   double            0 if no save
    ┃      LastOfflineDuration   TimeSpan          zero if no save
    ┃      Drift                 DriftProgress     null without Drift Settings
    ┃      Drifted               event Action      after the new colony exists
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TryBuyBuilding(int)             →  bool
    ┃      TryStartProject()               →  bool
    ┃      AddCrystals(int, string)        →  void
    ┃      TryBuySunnySpell()              →  bool
    ┃      TryBuyTimeSkip()                →  double
    ┃      TryDrift(IEnumerable<Leader>)   →  bool
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      "Colony" scene object   lives for the scene
    */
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

        [Tooltip("Save to the device and load on start. Turn off to always start fresh.")]
        [SerializeField] private bool useSaveFile = true;

        [Tooltip("Seconds between automatic saves while playing.")]
        [SerializeField, Min(1f)] private float autoSaveInterval = 30f;

        private ColonyEconomyModel model;
        private DriftProgress drift;
        private ResearchLab research;
        private float secondsUntilAutoSave;

        /// <summary>This colony's Research Lab. Null when no Research Settings asset is set.</summary>
        public ResearchLab Research => research;

        /// <summary>Raised when a research item finishes, with that item.</summary>
        public event Action<ResearchItem> ResearchFinished;

        /// <summary>Planets, past colonies and the council. Null when no Drift Settings asset is set.</summary>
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
            secondsUntilAutoSave = autoSaveInterval;
            ColonySaveData save = useSaveFile ? SaveSystem.Load(SaveSystem.DefaultPath) : null;
            drift?.ReadFrom(save);
            model = NewColony();
            research?.ReadFrom(save);
            RefreshResearchModifiers();

            if (save != null)
            {
                model.LoadFrom(save);
                TimeSpan away = DateTime.UtcNow - save.SavedAtUtc;
                LastOfflineDuration = away > TimeSpan.Zero ? away : TimeSpan.Zero;
                LastOfflineEarnings = model.ApplyOfflineEarnings(away);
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
            return catalog != null
                ? new ColonyEconomyModel(settings, catalog.Buildings, catalog.Rules, modifiers)
                : new ColonyEconomyModel(settings, null, null, modifiers);
        }

        /*
        ┌─ ColonyEconomy ─────────────────────────────────
        │  starts a new colony on the next planet; only Crystals carry over
        ├─ example ───────────────────────────────────────
        │      Village colony, 3 leaders picked  →  true, fresh colony with council
        */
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
                SaveNow();
            }

            return bought;
        }

        public bool TryStartProject()
        {
            bool started = model.TryStartProject();
            if (started)
            {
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
            SaveNow();
        }

        public bool TryBuySunnySpell()
        {
            bool bought = model.TryBuySunnySpell();
            if (bought)
            {
                SaveNow();
            }

            return bought;
        }

        /*
        ┌─ ColonyEconomy ─────────────────────────────────
        │  spends Crystals on a Time Skip and saves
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
                SaveNow();
            }

            return credits;
        }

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
                SaveSystem.Save(data, SaveSystem.DefaultPath);
            }
            catch (Exception e)
            {
                // A failed save shouldn't crash the game; it will try again later.
                Debug.LogWarning($"Couldn't save progress: {e.Message}");
            }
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
