using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NeonBreach
{
    [Serializable] public class PerkLevel { public string id; public int lvl; }

    /// <summary>
    /// Permanent progress (Data Cores, Data Chest perks) and settings, saved to a JSON file so they survive
    /// closing the game. Fixes the browser version, which kept them only until the page was reloaded.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int cores;
        public List<PerkLevel> perks = new();
        public float musicVol = 0.5f, sfxVol = 0.7f;
        public bool muted;
        public int runs, bestKills, sectorsCleared;
    }

    public static class Save
    {
        public static SaveData Data = new();
        public static string PathOverride; // the hidden self-test saves into its own folder, never the real save

        public static string FilePath => PathOverride ?? System.IO.Path.Combine(Application.persistentDataPath, "neonbreach_save.json");

        public static int Perk(string id) { foreach (var p in Data.perks) if (p.id == id) return p.lvl; return 0; }

        public static void SetPerk(string id, int lvl)
        {
            foreach (var p in Data.perks) if (p.id == id) { p.lvl = lvl; return; }
            Data.perks.Add(new PerkLevel { id = id, lvl = lvl });
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath)) Data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) ?? new SaveData();
                else Data = new SaveData();
            }
            catch (Exception e) { Debug.LogWarning("Save file unreadable, starting fresh: " + e.Message); Data = new SaveData(); }
            Data.perks ??= new List<PerkLevel>();
        }

        public static void Write()
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FilePath));
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e) { Debug.LogWarning("Could not write save: " + e.Message); }
        }
    }
}
