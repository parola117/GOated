using System;
using System.IO;
using UnityEngine;

namespace BeachPleaseGo.Core
{
    /// <summary>
    /// Local JSON storage in Application.persistentDataPath (no server for the demo).
    /// Every system saves its own file, e.g. "progress.json", "spawnpoints.json".
    /// </summary>
    public static class SaveSystem
    {
        public static string PathFor(string fileName) =>
            Path.Combine(Application.persistentDataPath, fileName);

        public static bool Exists(string fileName) => File.Exists(PathFor(fileName));

        public static void Save<T>(string fileName, T data)
        {
            try
            {
                File.WriteAllText(PathFor(fileName), JsonUtility.ToJson(data, true));
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Could not save {fileName}: {e.Message}");
            }
        }

        /// <summary>Returns the saved data, or null if missing or unreadable.</summary>
        public static T Load<T>(string fileName) where T : class
        {
            var path = PathFor(fileName);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<T>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Could not read {fileName}: {e.Message}");
                return null;
            }
        }

        public static void Delete(string fileName)
        {
            var path = PathFor(fileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
