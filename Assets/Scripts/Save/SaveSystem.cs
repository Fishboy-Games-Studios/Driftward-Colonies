using System;
using System.IO;
using UnityEngine;

namespace Driftward.Save
{
    /// <summary>
    /// Reads and writes the save file on the device. No internet needed.
    /// The file lives in Application.persistentDataPath, a folder Unity
    /// gives every app that survives updates.
    /// </summary>
    public static class SaveSystem
    {
        public const string FileName = "colony_save.json";

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>
        /// Writes the save. It writes to a temporary file first and then swaps
        /// it in, so a crash halfway through can't leave a broken save.
        /// </summary>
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

        /// <summary>
        /// Reads the save, or returns null if there isn't one or it can't be read.
        /// </summary>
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

        /// <summary>Deletes the save, for starting over while testing.</summary>
        public static void Delete(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
