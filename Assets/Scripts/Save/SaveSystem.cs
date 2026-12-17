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
    ┃      FileName           const string   "colony_save.json"
    ┃      UnreadableSuffix   const string   ".unreadable", copy of a broken save
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Save(ColonySaveData, string)   →  void
    ┃      Load(string)                   →  ColonySaveData
    ┃      NewerCopyPath(string, int)     →  string
    ┃      Delete(string)                 →  void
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
        │      version 12 of 10  →  loaded, copy in .v12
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
                data = JsonUtility.FromJson<ColonySaveData>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                problem = e.Message;
            }

            if (data == null || data.version < 1)
            {
                // The game starts fresh and its next save replaces this file,
                // so keep the old one where a developer can still recover it.
                KeepCopy(path, path + UnreadableSuffix);
                Debug.LogWarning($"Couldn't read save file at {path}, starting fresh. A copy is in {path + UnreadableSuffix}. {problem}");
                return null;
            }

            if (data.version > ColonySaveData.CurrentVersion)
            {
                // Saved by a newer build, such as a test build, then opened in an
                // older one. Fields this build doesn't know are lost on the next
                // save, so keep the original too.
                KeepCopy(path, NewerCopyPath(path, data.version));
                Debug.LogWarning($"Save file is version {data.version}, newer than this build's {ColonySaveData.CurrentVersion}. " +
                    $"Loading what this build understands; the original is in {NewerCopyPath(path, data.version)}.");
            }

            return data;
        }

        public static string NewerCopyPath(string path, int version) => $"{path}.v{version}";

        private static void KeepCopy(string path, string copyPath)
        {
            try
            {
                File.Copy(path, copyPath, overwrite: true);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Couldn't keep a copy of the save at {copyPath}. {e.Message}");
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
