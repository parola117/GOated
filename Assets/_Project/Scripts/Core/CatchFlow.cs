using System;
using BeachPleaseGo.Progression;
using UnityEngine;

namespace BeachPleaseGo.Core
{
    /// <summary>
    /// Entry point for the catch challenge (reveal + minigame).
    /// Hunt calls <see cref="Begin"/> when the player taps an artist.
    /// The colleague's CatchFlow overlay registers itself in <see cref="Handler"/>.
    /// Until then the default handler catches the artist instantly, so the AR side can be tested.
    /// </summary>
    public static class CatchFlow
    {
        /// <summary>
        /// Real implementation (the overlay UI). It must call onFinished(true/false) when done,
        /// and on success raise GameEvents.ArtistCaught and give the rewards.
        /// </summary>
        public static Action<ArtistData, Action<bool>> Handler;

        public static bool IsRunning { get; private set; }

        public static void Begin(ArtistData artist, Action<bool> onFinished)
        {
            if (artist == null || IsRunning)
            {
                return;
            }

            IsRunning = true;
            Action<bool> finish = success =>
            {
                IsRunning = false;
                onFinished?.Invoke(success);
            };

            if (Handler != null)
            {
                Handler(artist, finish);
                return;
            }

            // Default stub: instant catch.
            Debug.Log($"[CatchFlow] No challenge registered yet, auto-catching {artist.displayName}.");
            PlayerProgress.MarkCaught(artist.id);
            PlayerProgress.AddRewards(artist.xpReward, artist.coinReward);
            GameEvents.RaiseArtistCaught(artist);
            finish(true);
        }
    }
}
