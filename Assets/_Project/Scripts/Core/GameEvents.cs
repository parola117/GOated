using System;

namespace BeachPleaseGo.Core
{
    /// <summary>
    /// Global game events, so the AR side (Vlad) and the gameplay/UI side (colleague)
    /// can react to each other without direct references.
    /// Shared contract: add events only after agreeing with the whole team.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>A catch challenge was won. Raised by the CatchFlow implementation.</summary>
        public static event Action<ArtistData> ArtistCaught;

        /// <summary>A catch challenge was lost or cancelled.</summary>
        public static event Action<ArtistData> CatchFailed;

        /// <summary>A spot was found in AR for the first time this session. Raised by Hunt.</summary>
        public static event Action<string> SpotDiscovered;

        /// <summary>A time-limited live event started. Raised by Hunt (LiveEventManager).</summary>
        public static event Action<string> LiveEventStarted;

        public static void RaiseArtistCaught(ArtistData artist) => ArtistCaught?.Invoke(artist);
        public static void RaiseCatchFailed(ArtistData artist) => CatchFailed?.Invoke(artist);
        public static void RaiseSpotDiscovered(string spotId) => SpotDiscovered?.Invoke(spotId);
        public static void RaiseLiveEventStarted(string eventId) => LiveEventStarted?.Invoke(eventId);
    }
}
