/*
╔═ SaveSystem.cs ═══════════════════════════════════════════════════════════════════════
║  save · save file
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  load on start, save on pause and quit
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.IO;
using UnityEngine;

namespace Driftward.Save
{
    /*
    ┏━ SaveSystem ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  reads and writes the save file in persistentDataPath
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      FileName   const string   "colony_save.json"
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Save(ColonySaveData, string)   →  void
    ┃      Load(string)                   →  ColonySaveData
    ┃      Delete(string)                 →  void
    */
    public static class SaveSystem
    {
        public const string FileName = "colony_save.json";

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, FileName);

        /*
        ┌─ SaveSystem ────────────────────────────────────
        │  writes via a temp file so a crash can't break the save
        ├─ example ───────────────────────────────────────
        │      credits 120, "colony_save.json"  →  file swapped in whole
        */
        public static void Save(ColonySaveData data, string path)
        {
            string json = JsonUtility.ToJson(data);
            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, json);

            if (File.Exists(path))
            {
                File.Replace(tempPath, path, null);
            }
            else
            {
                File.Move(tempPath, path);
            }
        }

        /*
        ┌─ SaveSystem ────────────────────────────────────
        │  reads the save, or null if missing or unreadable
        ├─ example ───────────────────────────────────────
        │      no file at path  →  null
        */
        public static ColonySaveData Load(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<ColonySaveData>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Couldn't read save file at {path}, starting fresh. {e.Message}");
                return null;
            }
        }

        public static void Delete(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
