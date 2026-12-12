using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The player's progress, saved locally as JSON in Application.persistentDataPath/progress.json.
// Simple version (part of C2): captures, XP, coins, Hype. Hype decay comes later.

[Serializable] public class CaughtEntry
{
    public string artistId;
    public string date;
    public bool liveEvent;
}

[Serializable] public class PlayerProgressData
{
    public List<CaughtEntry> caught = new List<CaughtEntry>();
    public int xp;
    public int coins;
    public float hype = 1f;
    public string lastActiveDate = "";
    public string lastShareDate = "";
}

public static class PlayerProgress
{
    public const float MinHype = 1f;
    public const float MaxHype = 2f;
    const string FileName = "progress.json";

    static PlayerProgressData data;

    /// <summary>Fired after every change (for the HUD, collection, etc.).</summary>
    public static event Action OnChanged;

    public static PlayerProgressData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    public static void Load()
    {
        data = null;
        try
        {
            if (File.Exists(FilePath))
                data = JsonUtility.FromJson<PlayerProgressData>(File.ReadAllText(FilePath));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[PlayerProgress] Couldn't read the save, starting over. {e.Message}");
        }

        if (data == null) data = new PlayerProgressData();
        if (data.caught == null) data.caught = new List<CaughtEntry>();
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
        }
        catch (Exception e)
        {
            Debug.LogError($"[PlayerProgress] Couldn't save. {e.Message}");
        }
        OnChanged?.Invoke();
    }

    public static bool IsCaught(string artistId) => Data.caught.Exists(c => c.artistId == artistId);

    public static void MarkCaught(string artistId, bool liveEvent = false)
    {
        if (string.IsNullOrEmpty(artistId) || IsCaught(artistId)) return;
        Data.caught.Add(new CaughtEntry
        {
            artistId = artistId,
            date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            liveEvent = liveEvent
        });
        Save();
    }

    /// <summary>
    /// Adds XP and coins multiplied by Hype. Returns how much was actually added (x = XP, y = coins).
    /// </summary>
    public static Vector2Int AddRewards(int xp, int coins)
    {
        float hype = Mathf.Clamp(Data.hype, MinHype, MaxHype);
        var added = new Vector2Int(Mathf.RoundToInt(xp * hype), Mathf.RoundToInt(coins * hype));
        Data.xp += added.x;
        Data.coins += added.y;
        Data.lastActiveDate = DateTime.Today.ToString("yyyy-MM-dd");
        Save();
        return added;
    }

    public static void ResetProgress()
    {
        data = new PlayerProgressData();
        Save();
    }
}
