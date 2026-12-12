using UnityEngine;

// SHARED (Scripts/Core): changes only by mutual agreement, see CONTRACT.md.

public enum MinigameType
{
    LyricComplete
}

[CreateAssetMenu(fileName = "ArtistData", menuName = "BeachPleaseGo/Artist Data")]
public class ArtistData : ScriptableObject
{
    [Header("Identity")]
    public string id = "travis_scott";
    public string displayName = "Travis Scott";
    [Tooltip("true = shown as a silhouette until caught · false = announced, unlocked from the start")]
    public bool isSecret = true;

    [Header("Graphics (from Bianca)")]
    public Sprite silhouette;
    public Sprite portrait;
    public GameObject modelPrefab;

    [Header("Audio")]
    [Tooltip("Played between round 1 and round 2 (the \"voice\" stage)")]
    public AudioClip voiceHint;
    [Tooltip("Optional: background music during the quiz")]
    public AudioClip beatClip;

    [Header("Capture")]
    public MinigameType minigame = MinigameType.LyricComplete;
    public int xpReward = 100;
    public int coinReward = 50;

    [TextArea] public string perkDescription;
}
