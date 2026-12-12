using System.Collections.Generic;
using BeachPleaseGo.Core;
using UnityEngine;

namespace BeachPleaseGo.AR
{
    /// <summary>
    /// Finds ArtistData assets by id. Assets must live in a "Resources/Artists" folder,
    /// e.g. Assets/_Project/Artists/TravisScott/Resources/Artists/TravisScott.asset.
    /// If an artist has no asset yet, a placeholder (capsule + name) is created.
    /// </summary>
    public static class ArtistCatalog
    {
        private static Dictionary<string, ArtistData> _byId;

        public static ArtistData Get(string artistId, string fallbackName)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<string, ArtistData>();
                foreach (var artist in Resources.LoadAll<ArtistData>("Artists"))
                {
                    if (!string.IsNullOrEmpty(artist.id))
                    {
                        _byId[artist.id] = artist;
                    }
                }
            }

            if (!_byId.TryGetValue(artistId, out var data))
            {
                data = ArtistData.CreatePlaceholder(artistId, fallbackName);
                _byId[artistId] = data;
            }

            return data;
        }
    }
}
