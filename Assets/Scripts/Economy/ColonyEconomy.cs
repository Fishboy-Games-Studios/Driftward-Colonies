using System;
using System.Collections.Generic;
using Driftward.Drift;
using Driftward.Minigames;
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

        [Tooltip("Save to the device and load on start. Turn off to always start fresh.")]
        [SerializeField] private bool useSaveFile = true;

        [Tooltip("Seconds between automatic saves while playing.")]
        [SerializeField, Min(1f)] private float autoSaveInterval = 30f;

        private ColonyEconomyModel model;
        private DriftProgress drift;
        private float secondsUntilAutoSave;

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
            model = NewColony();

            if (save != null)
            {
                model.LoadFrom(save);
                TimeSpan away = DateTime.UtcNow - save.SavedAtUtc;
                LastOfflineDuration = away > TimeSpan.Zero ? away : TimeSpan.Zero;
                LastOfflineEarnings = model.ApplyOfflineEarnings(away);
                if (LastOfflineEarnings > 0)
                {
                    Debug.Log($"Welcome back! Your colony earned {LastOfflineEarnings:0} credits while you were away.");
                }
            }
        }

        private ColonyEconomyModel NewColony()
        {
            ColonyModifiers modifiers = drift?.Modifiers();
            return catalog != null
                ? new ColonyEconomyModel(settings, catalog.Buildings, catalog.Rules, modifiers)
                : new ColonyEconomyModel(settings, null, null, modifiers);
        }

        /// <summary>
        /// Leaves this colony behind and starts a new one on the next planet
        /// with the chosen leaders on its council. Crystals come along;
        /// credits, buildings, terraforming and boosts start over.
        /// Returns false if the colony can't drift yet.
        /// </summary>
        public bool TryDrift(IEnumerable<Leader> chosen)
        {
            if (drift == null || !drift.Drift(model, chosen))
            {
                return false;
            }

            int crystals = model.Crystals;
            model = NewColony();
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

        /// <summary>
        /// Buys one of the building at this position in the catalog, if the
        /// player can afford it. Returns true if it was bought.
        /// </summary>
        public bool TryBuyBuilding(int index)
        {
            bool bought = model.TryBuy(index);
            if (bought)
            {
                SaveNow();
            }

            return bought;
        }

        /// <summary>Pays for and starts the next terraforming project. Returns true if it started.</summary>
        public bool TryStartProject()
        {
            bool started = model.TryStartProject();
            if (started)
            {
                SaveNow();
            }

            return started;
        }

        /// <summary>Adds Crystals (from a minigame) and saves.</summary>
        public void AddCrystals(int crystals, string reason)
        {
            // Leaders such as the Explorer change what minigames pay.
            model.AddCrystals((int)Math.Round(crystals * model.Modifiers.CrystalMultiplier));
            SaveNow();
        }

        /// <summary>Spends Crystals on a Sunny Spell. Returns true if bought.</summary>
        public bool TryBuySunnySpell()
        {
            bool bought = model.TryBuySunnySpell();
            if (bought)
            {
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
                SaveNow();
            }

            return credits;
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
