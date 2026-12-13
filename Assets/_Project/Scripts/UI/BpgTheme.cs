using UnityEngine;

namespace BeachPleaseGo.UI
{
    public enum BpgScreen
    {
        Map = 0,
        MainMenu = 1,
        MysteryEncounter = 2,
        ArtistRevealed = 3,
        Catalogue = 4,
        Quests = 5,
    }

    /// <summary>
    /// Cross-scene navigation state between MainMenu (Map/Menus/Catalogue/Quests) and Hunt (AR Camera Scan + Quiz).
    /// </summary>
    public static class BeachPleaseNavigation
    {
        public static BpgScreen NextMainMenuScreen = BpgScreen.Map;
        public static string HighlightArtistId = "travis_scott";
        public static bool ReturningFromSuccessfulCatch;

        public static void RequestScreen(BpgScreen screen, string artistId = null)
        {
            NextMainMenuScreen = screen;
            if (!string.IsNullOrEmpty(artistId))
            {
                HighlightArtistId = artistId;
            }
        }
    }

    /// <summary>
    /// Exact Beach Please Go design tokens ported from the finalized Figma file (393x852 -> 1080x2340).
    /// </summary>
    public static class BpgTheme
    {
        // Reference scale: Figma canvas is 393 x 852; 1080 / 393 = 2.7481
        public const float RefWidth = 1080f;
        public const float RefHeight = 2340f;
        public const float Scale = 2.7481f;

        public static float Px(float figmaPx) => figmaPx * Scale;

        // Deep nocturnal backgrounds & surfaces
        public static readonly Color MapBg = Hex("#0B0E1A");
        public static readonly Color SurfaceBase = Hex("#12172B");
        public static readonly Color SurfaceGlass = Hex("#13182B", 0.92f);
        public static readonly Color SurfaceGlassStrong = Hex("#101526", 0.96f);
        public static readonly Color SurfaceElevated = Hex("#1B223D");
        public static readonly Color SurfaceDark = Hex("#0D1221");
        public static readonly Color OverlayBackdrop = Hex("#070A15", 0.84f);
        public static readonly Color MenuBackdrop = Hex("#070A15", 0.78f);

        // Borders
        public static readonly Color BorderSubtle = Hex("#283354");
        public static readonly Color BorderBright = Hex("#39487A");
        public static readonly Color BorderIndigo = Hex("#33416E");
        public static readonly Color BorderPurple = Hex("#7862DB", 0.75f);
        public static readonly Color BorderQuestPurple = Hex("#4D478F");

        // Typography colors
        public static readonly Color TextPrimary = Hex("#F5F7FF");
        public static readonly Color TextSecondary = Hex("#A6B1D4");
        public static readonly Color TextMuted = Hex("#6E799E");
        public static readonly Color TextInverse = Hex("#0B0E1A");

        // Subtle nocturnal cobalt blue & royal purple
        public static readonly Color SubBlue = Hex("#4F8CE8");
        public static readonly Color SubBlueSoft = Hex("#78A9F5");
        public static readonly Color SubBlueDark = Hex("#121E38");
        public static readonly Color SubPurple = Hex("#7862DB");
        public static readonly Color SubPurpleSoft = Hex("#9D8CF2");
        public static readonly Color SubPurpleDark = Hex("#1A1636");
        public static readonly Color SubIndigo = Hex("#4F46E5");
        public static readonly Color SubIndigoSoft = Hex("#A5B4FC");
        public static readonly Color TealFound = Hex("#3D9A8B");
        public static readonly Color TealFoundText = Hex("#5BB8A8");
        public static readonly Color TealFoundDark = Hex("#122129");

        // Beach Please event accents (shifted yellows -> chartreuse yellow-green)
        public static readonly Color BpGreen = Hex("#90C73E");
        public static readonly Color BpLime = Hex("#BAF13C");
        public static readonly Color BpChartreuse = Hex("#BFEF2E");
        public static readonly Color BpSonarLime = Hex("#A5EC2E");
        public static readonly Color BpSonarMid = Hex("#88EE22");
        public static readonly Color BpXpEnd = Hex("#8AF65C");
        public static readonly Color BpOliveDark = Hex("#142417");
        public static readonly Color BpLegendDark = Hex("#192111");
        public static readonly Color AvatarGreenTop = Hex("#7EA24E");
        public static readonly Color AvatarGreenBot = Hex("#88B549");

        // Feedback states
        public static readonly Color Danger = Hex("#FF5A5F");
        public static readonly Color BarTrack = Hex("#252F52");
        public static readonly Color EqMuted = Hex("#2D3759");

        public static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out var c))
            {
                c.a = alpha;
                return c;
            }
            return new Color(1f, 0f, 1f, alpha);
        }

        public static Color WithAlpha(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);
    }
}
