using System;

namespace BeachPleaseGo.Progression
{
// The C# classes for balance.json. The field names must match the JSON keys exactly.
// Loading: JsonUtility.FromJson<BalanceData>(textAsset.text)

[Serializable] public class BalanceData
{
    public Rewards rewards;
    public HypeConfig hype;
    public CatchFlowConfig catchFlow;
    public RoadLevel[] roadLevels;
    public ShopItem[] shopItems;
    public string discountCodePrefix;
    public Leaderboard leaderboard;
    public Community community;
    public Dashboard organizerDashboard;
}

[Serializable] public class Rewards
{
    public int catchXp, catchCoins, minigameReplayXp, minigameReplayCoins, shareXp, shareMaxPerDay;
    public float shareHypeBonus, dailyLoginHypeBonus;
}

[Serializable] public class HypeConfig { public float start, min, max, decayPerInactiveDay; }

[Serializable] public class CatchFlowConfig
{
    public int rounds, questionsPerRound, correctToWinRound, secondsPerQuestion;
    public bool shuffleOptions;

    // Used if balance.json is missing or doesn't have the "catchFlow" section.
    public static CatchFlowConfig Default() => new CatchFlowConfig
    {
        rounds = 2, questionsPerRound = 3, correctToWinRound = 2, secondsPerQuestion = 10, shuffleOptions = true
    };

    public bool IsValid => rounds > 0 && questionsPerRound > 0 && correctToWinRound > 0
                           && correctToWinRound <= questionsPerRound && secondsPerQuestion > 0;
}

[Serializable] public class RoadLevel { public int level, xpRequired, amount; public string rewardType, label; }
[Serializable] public class ShopItem { public string id, name, category, sponsor; public int price; }
[Serializable] public class Leaderboard { public string title; public FakePlayer[] fakePlayers; }
[Serializable] public class FakePlayer { public string name; public int weeklyXp; }
[Serializable] public class Community { public string title, revealLine; public int current, target, perPlayerCatch, debugFillAmount; }
[Serializable] public class Dashboard { public int totalCatches, tiktokShares; public string mostHuntedArtist, peakHour; public SpotCount[] catchesPerSpot; }
[Serializable] public class SpotCount { public string spotId; public int catches; }
}
