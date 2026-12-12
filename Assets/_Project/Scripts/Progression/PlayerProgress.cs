using System;
using System.Collections.Generic;
using BeachPleaseGo.Core;
using UnityEngine;

namespace BeachPleaseGo.Progression
{
    [Serializable]
    public class CaughtEntry
    {
        public string artistId;
        public string date;
        public bool liveEvent;
    }

    [Serializable]
    public class PlayerProgressData
    {
        // Used by Vlad's code (Hunt, MainMenu): keep these names.
        public List<string> caughtArtistIds = new List<string>();
        public int xp;
        public int coins;

        // Gameplay additions (collection, Hype, TikTok).
        public List<CaughtEntry> caughtDetails = new List<CaughtEntry>();
        public float hype = 1f;
        public string lastActiveDate = "";
        public string lastShareDate = "";
    }

    /// <summary>
    /// The player's progress, saved locally (progress.json) through SaveSystem.
    /// Public API used by Hunt/CatchFlow: IsCaught, MarkCaught, AddRewards, ResetAll, Save, Data.
    /// </summary>
    public static class PlayerProgress
    {
        public const float MinHype = 1f;
        public const float MaxHype = 2f;
        private const string FileName = "progress.json";

        private static PlayerProgressData _data;

        /// <summary>Fired after every save (HUD, collection, menu).</summary>
        public static event Action Changed;

        public static PlayerProgressData Data
        {
            get
            {
                if (_data == null)
                {
                    _data = SaveSystem.Load<PlayerProgressData>(FileName) ?? new PlayerProgressData();
                    if (_data.caughtArtistIds == null) _data.caughtArtistIds = new List<string>();
                    if (_data.caughtDetails == null) _data.caughtDetails = new List<CaughtEntry>();
                    if (_data.hype < MinHype) _data.hype = MinHype;
                }

                return _data;
            }
        }

        public static float Hype => Mathf.Clamp(Data.hype, MinHype, MaxHype);

        public static bool IsCaught(string artistId) => Data.caughtArtistIds.Contains(artistId);

        public static void MarkCaught(string artistId) => MarkCaught(artistId, false);

        public static void MarkCaught(string artistId, bool liveEvent)
        {
            if (string.IsNullOrEmpty(artistId) || IsCaught(artistId))
            {
                return;
            }

            Data.caughtArtistIds.Add(artistId);
            Data.caughtDetails.Add(new CaughtEntry
            {
                artistId = artistId,
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                liveEvent = liveEvent
            });
            Save();
        }

        /// <summary>
        /// Adds XP and coins multiplied by Hype. Returns what was actually added (x = XP, y = coins).
        /// </summary>
        public static Vector2Int AddRewards(int xp, int coins)
        {
            var added = new Vector2Int(Mathf.RoundToInt(xp * Hype), Mathf.RoundToInt(coins * Hype));
            Data.xp += added.x;
            Data.coins += added.y;
            Data.lastActiveDate = DateTime.Today.ToString("yyyy-MM-dd");
            Save();
            return added;
        }

        public static void ResetAll()
        {
            _data = new PlayerProgressData();
            Save();
        }

        public static void Save()
        {
            SaveSystem.Save(FileName, Data);
            Changed?.Invoke();
        }
    }
}
