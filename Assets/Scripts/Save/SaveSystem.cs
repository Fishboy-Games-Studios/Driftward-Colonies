/*
╔═ SaveSystem.cs ═══════════════════════════════════════════════════════════════════════
║  save · save file
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  Load in Awake, Save in SaveNow, RemoveSave in StartOver
║      UIShots  →  FileName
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
    ┃      FileName           const string   "colony_save.json"
    ┃      UnreadableSuffix   const string   ".unreadable", copy of a broken save
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Save(ColonySaveData, string)   →  void
    ┃      Load(string)                   →  ColonySaveData
    ┃      GetNewerCopyPath(string, int)  →  string
    ┃      RemoveSave(string)             →  void
    */
    public static class SaveSystem
    {
        public const string FileName = "colony_save.json";

        public const string UnreadableSuffix = ".unreadable";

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
        │  reads the save; keeps a copy of one it can't trust
        ├─ out ───────────────────────────────────────────
        │      ColonySaveData   null if missing or unreadable
        ├─ example ───────────────────────────────────────
        │      "{oops"  →  null, copy in colony_save.json.unreadable
        │      version 12 of 11  →  loaded, copy in .v12
        */
        public static ColonySaveData Load(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            ColonySaveData data = null;
            string problem = null;
            try
            {
                data = ColonySaveData.ReadJson(File.ReadAllText(path));
            }
            catch (Exception exception)
            {
                problem = exception.Message;
            }

            if (data == null || data.version < 1)
            {
                // The game starts fresh and its next save replaces this file,
                // so keep the old one where a developer can still recover it.
                SaveCopy(path, path + UnreadableSuffix);
                Debug.LogWarning($"Couldn't read save file at {path}, starting fresh. A copy is in {path + UnreadableSuffix}. {problem}");
                return null;
            }

            if (data.version > ColonySaveData.CurrentVersion)
            {
                // Saved by a newer build, such as a test build, then opened in an
                // older one. Fields this build doesn't know are lost on the next
                // save, so keep the original too.
                SaveCopy(path, GetNewerCopyPath(path, data.version));
                Debug.LogWarning($"Save file is version {data.version}, newer than this build's {ColonySaveData.CurrentVersion}. " +
                    $"Loading what this build understands; the original is in {GetNewerCopyPath(path, data.version)}.");
            }

            return data;
        }

        public static string GetNewerCopyPath(string path, int version) => $"{path}.v{version}";

        private static void SaveCopy(string path, string copyPath)
        {
            try
            {
                File.Copy(path, copyPath, overwrite: true);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Couldn't keep a copy of the save at {copyPath}. {exception.Message}");
            }
        }

        public static void RemoveSave(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
