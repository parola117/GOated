using System;
using System.Collections.Generic;
using BeachPleaseGo.Core;
using UnityEngine;

namespace BeachPleaseGo.AR
{
    [Serializable]
    public class SpawnPoint
    {
        public string spotId = "spot_stage";
        public string displayName = "Scena";
        public string artistId = "travis_scott";
        public string artistName = "Travis Scott";

        [Tooltip("Filled in by AdminScan after hosting the Cloud Anchor.")]
        public string cloudAnchorId = "";
        public string hostedAtUtc = "";

        [Tooltip("Position on the 2D hall map, in metres from the entrance (for the map screen).")]
        public float mapX;
        public float mapY;
    }

    [Serializable]
    public class SpawnPointList
    {
        public List<SpawnPoint> spots = new List<SpawnPoint>();
    }

    /// <summary>
    /// The list of spots where artists appear.
    /// 1. Defaults come from Resources/spawnpoints.json (shipped with the app, shared via git).
    /// 2. Anchor IDs hosted on this phone (AdminScan) are saved locally and override the defaults.
    /// To give everyone the anchor: copy the ID from AdminScan into Resources/spawnpoints.json.
    /// </summary>
    public static class SpawnPointStore
    {
        private const string LocalFileName = "spawnpoints.json";
        private const string ResourceName = "spawnpoints";

        private static SpawnPointList _list;

        public static IReadOnlyList<SpawnPoint> Spots => List.spots;

        private static SpawnPointList List
        {
            get
            {
                if (_list == null)
                {
                    _list = LoadMerged();
                }

                return _list;
            }
        }

        public static SpawnPoint Get(string spotId) => List.spots.Find(s => s.spotId == spotId);

        public static void SetAnchor(string spotId, string cloudAnchorId)
        {
            var spot = Get(spotId);
            if (spot == null)
            {
                return;
            }

            spot.cloudAnchorId = cloudAnchorId;
            spot.hostedAtUtc = DateTime.UtcNow.ToString("u");
            SaveSystem.Save(LocalFileName, List);
        }

        /// <summary>Forgets the anchors hosted on this phone and goes back to the shipped defaults.</summary>
        public static void ResetLocal()
        {
            SaveSystem.Delete(LocalFileName);
            _list = null;
        }

        /// <summary>JSON of the current list, ready to paste into Resources/spawnpoints.json.</summary>
        public static string ToJson() => JsonUtility.ToJson(List, true);

        private static SpawnPointList LoadMerged()
        {
            var shipped = LoadShipped();
            var local = SaveSystem.Load<SpawnPointList>(LocalFileName);
            if (local == null)
            {
                return shipped;
            }

            foreach (var localSpot in local.spots)
            {
                if (string.IsNullOrEmpty(localSpot.cloudAnchorId))
                {
                    continue;
                }

                var shippedSpot = shipped.spots.Find(s => s.spotId == localSpot.spotId);
                if (shippedSpot != null)
                {
                    shippedSpot.cloudAnchorId = localSpot.cloudAnchorId;
                    shippedSpot.hostedAtUtc = localSpot.hostedAtUtc;
                }
                else
                {
                    shipped.spots.Add(localSpot);
                }
            }

            return shipped;
        }

        private static SpawnPointList LoadShipped()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            if (asset != null)
            {
                try
                {
                    var parsed = JsonUtility.FromJson<SpawnPointList>(asset.text);
                    if (parsed != null && parsed.spots != null && parsed.spots.Count > 0)
                    {
                        return parsed;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[SpawnPointStore] Resources/spawnpoints.json is invalid: {e.Message}");
                }
            }

            // Fallback: one spot on the stage with Travis Scott.
            var list = new SpawnPointList();
            list.spots.Add(new SpawnPoint());
            return list;
        }
    }
}
