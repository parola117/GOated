using System;
using System.Collections.Generic;
using BeachPleaseGo.Core;

namespace BeachPleaseGo.Progression
{
    [Serializable]
    public class PlayerProgressData
    {
        public List<string> caughtArtistIds = new List<string>();
        public int xp;
        public int coins;
    }

    /// <summary>
    /// Minimal player progress (stub). Owned by the colleague (Progression folder):
    /// extend it with Hype, Beach Road level, TikTok dates, etc.
    /// Keep the public methods below, Hunt and CatchFlow use them.
    /// </summary>
    public static class PlayerProgress
    {
        private const string FileName = "progress.json";
        private static PlayerProgressData _data;

        public static PlayerProgressData Data
        {
            get
            {
                if (_data == null)
                {
                    _data = SaveSystem.Load<PlayerProgressData>(FileName) ?? new PlayerProgressData();
                }

                return _data;
            }
        }

        public static bool IsCaught(string artistId) => Data.caughtArtistIds.Contains(artistId);

        public static void MarkCaught(string artistId)
        {
            if (!IsCaught(artistId))
            {
                Data.caughtArtistIds.Add(artistId);
                Save();
            }
        }

        public static void AddRewards(int xp, int coins)
        {
            Data.xp += xp;
            Data.coins += coins;
            Save();
        }

        public static void ResetAll()
        {
            _data = new PlayerProgressData();
            Save();
        }

        public static void Save() => SaveSystem.Save(FileName, Data);
    }
}
