using UnityEngine;

namespace BeachPleaseGo.Core
{
    public enum MinigameType
    {
        /// <summary>Finish-the-lyric quiz (the only one in the MVP; questions in Data/lyrics.json).</summary>
        LyricComplete = 0,
        DJCrossfader = 1,
        RhymePick = 2,
    }

    /// <summary>
    /// Everything the game needs to know about one artist.
    /// Create one per artist: Assets > Create > BeachPleaseGO > Artist Data,
    /// and keep it under a Resources/Artists folder so ArtistCatalog can find it.
    /// Shared contract: change fields only after agreeing with the whole team.
    /// </summary>
    [CreateAssetMenu(fileName = "ArtistData", menuName = "BeachPleaseGO/Artist Data")]
    public class ArtistData : ScriptableObject
    {
        [Header("Identity")]
        public string id = "travis_scott";
        public string displayName = "Travis Scott";

        [Tooltip("Secret artists are shown as a silhouette / '???' until caught (catch = reveal).")]
        public bool isSecret;

        [Header("Visuals")]
        public Sprite silhouette;
        public Sprite portrait;
        public Sprite autograph;

        [Tooltip("Animated 3D model (.glb/.fbx). Leave empty to use the placeholder capsule with the name above it.")]
        public GameObject modelPrefab;

        [Tooltip("The model is scaled automatically to this height (metres) and put with its feet on the floor.")]
        public float modelHeight = 1.8f;

        [Tooltip("Extra rotation around the vertical axis, if the model shows its back to the player (try 180).")]
        public float modelYawOffset;

        [Tooltip("Looping animation (e.g. idle/dance). Optional when the model is imported with Legacy animation: " +
                 "its first clip is played automatically.")]
        public AnimationClip idleAnimation;

        [Tooltip("Placeholder capsule colour, used while there is no model.")]
        public Color placeholderColor = new Color(1f, 0.55f, 0.1f);

        [Header("Audio")]
        public AudioClip voiceHint;
        public AudioClip beatClip;
        public float beatBpm = 120f;

        [Header("Gameplay")]
        public MinigameType minigame = MinigameType.LyricComplete;
        public int xpReward = 100;
        public int coinReward = 50;
        [TextArea] public string perkDescription;

        /// <summary>Builds an in-memory artist when no asset exists yet (placeholder for demos).</summary>
        public static ArtistData CreatePlaceholder(string artistId, string name)
        {
            var data = CreateInstance<ArtistData>();
            data.id = artistId;
            data.displayName = string.IsNullOrEmpty(name) ? artistId : name;
            data.name = data.displayName;
            return data;
        }
    }
}
