using System;

// SHARED (Scripts/Core): changes only by mutual agreement, see CONTRACT.md.
// Emit with GameEvents.X(...), listen with GameEvents.OnX += ...

public static class GameEvents
{
    public static event Action<ArtistData> OnArtistCaught;
    public static event Action<string> OnSpotDiscovered;
    public static event Action<string> OnLiveEventStarted;

    public static void ArtistCaught(ArtistData artist) => OnArtistCaught?.Invoke(artist);
    public static void SpotDiscovered(string spotId) => OnSpotDiscovered?.Invoke(spotId);
    public static void LiveEventStarted(string eventId) => OnLiveEventStarted?.Invoke(eventId);
}
