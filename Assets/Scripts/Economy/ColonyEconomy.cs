/*
╔═ ColonyEconomy.cs ════════════════════════════════════════════════════════════════════
║  game logic · economy
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Colony object  →  MoneyLoopTest scene
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using Driftward.Save;
using UnityEngine;

namespace Driftward.Economy
{
    /*
    ┏━ ColonyEconomy ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  runs the money model each frame, pays offline time, saves
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      settings              EconomySettings   tuned in the Inspector
    ┃      useSaveFile           bool              true
    ┃      autoSaveInterval      float             30 s, min 1
    ┃      LastOfflineEarnings   double            0 if no save
    ┃      LastOfflineDuration   TimeSpan          zero if no save
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TryBuyUpgrade()   →  bool
    ┃      SaveNow()         →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      "Colony" scene object   lives for the scene
    */
    public class ColonyEconomy : MonoBehaviour
    {
        // [SerializeField] makes a private field show up in the Inspector,
        // so the numbers can be tuned in Unity without editing code.
        [SerializeField] private EconomySettings settings = new EconomySettings();

        [Tooltip("Save to the device and load on start. Turn off to always start fresh.")]
        [SerializeField] private bool useSaveFile = true;

        [Tooltip("Seconds between automatic saves while playing.")]
        [SerializeField, Min(1f)] private float autoSaveInterval = 30f;

        private ColonyEconomyModel model;
        private float secondsUntilAutoSave;

        public double Credits => model.Credits;
        public int UpgradeLevel => model.UpgradeLevel;
        public double ProductionPerSecond => model.ProductionPerSecond;
        public double UpgradeCost => model.UpgradeCost;
        public bool CanAffordUpgrade => model.CanAffordUpgrade;

        public double LastOfflineEarnings { get; private set; }

        public TimeSpan LastOfflineDuration { get; private set; }

        // Unity calls Awake once, when the object is created, before the first frame.
        private void Awake()
        {
            model = new ColonyEconomyModel(settings);
            secondsUntilAutoSave = autoSaveInterval;

            if (!useSaveFile)
            {
                return;
            }

            ColonySaveData save = SaveSystem.Load(SaveSystem.DefaultPath);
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

        public bool TryBuyUpgrade()
        {
            bool bought = model.TryBuyUpgrade();
            if (bought)
            {
                SaveNow();
            }

            return bought;
        }

        public void SaveNow()
        {
            if (!useSaveFile || model == null)
            {
                return;
            }

            try
            {
                SaveSystem.Save(model.ToSaveData(DateTime.UtcNow), SaveSystem.DefaultPath);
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
