# Data: dialogues.json + balance.json + lyrics.json

Owner: **Coleg** (`feature/gameplay-ui`).

> **The JSON files are in `Assets/_Project/Resources/`**, not in this folder, so they get into the build. This README stays here as documentation. `spawnpoints.json` (also in `Resources/`) belongs to Vlad.

## Files

| File | What's in it | Used by |
|---|---|---|
| `dialogues.json` | `lines[]`: Shelly's lines (id, when, mood, 1–3 variants) · `missions[]`: the 3 simple missions | `ShellyLines.Say(id)` → `Core.Shelly`, the missions system |
| `lyrics.json` | the quiz questions for each artist: `lyric` (verse with a missing word) or `trivia` (a question about the artist), always with 4 options | `CatchFlowQuiz` |
| `balance.json` | rewards, Hype, CatchFlow parameters, the 10 levels of the Drumul spre Litoral road, the shop, the fake leaderboard, the community bar, the organizer dashboard | `PlayerProgress`, `CatchFlow`, the façade panels |

Changing the numbers or texts = editing the JSON only, no code changes.

## How to load them in Unity

The code loads them from `Resources` (the file name without `.json`):

```csharp
var text = Resources.Load<TextAsset>("balance").text;
BalanceData balance = JsonUtility.FromJson<BalanceData>(text);
```

### C# classes (the names must match the JSON keys **exactly**)

```csharp
using System;

[Serializable] public class DialogueFile { public DialogueLine[] lines; public Mission[] missions; }
[Serializable] public class DialogueLine { public string id, trigger, mood; public string[] variants; }
[Serializable] public class Mission { public string id, title, description, goal, startLine; public int target, rewardXp, rewardCoins; }

[Serializable] public class BalanceData {
    public Rewards rewards; public HypeConfig hype; public CatchFlowConfig catchFlow;
    public RoadLevel[] roadLevels; public ShopItem[] shopItems; public string discountCodePrefix;
    public Leaderboard leaderboard; public Community community; public Dashboard organizerDashboard;
}
[Serializable] public class Rewards { public int catchXp, catchCoins, minigameReplayXp, minigameReplayCoins, shareXp, shareMaxPerDay; public float shareHypeBonus, dailyLoginHypeBonus; }
[Serializable] public class HypeConfig { public float start, min, max, decayPerInactiveDay; }
[Serializable] public class CatchFlowConfig { public int rounds, questionsPerRound, correctToWinRound, secondsPerQuestion; public bool shuffleOptions; }
[Serializable] public class RoadLevel { public int level, xpRequired, amount; public string rewardType, label; }
[Serializable] public class ShopItem { public string id, name, category, sponsor; public int price; }
[Serializable] public class Leaderboard { public string title; public FakePlayer[] fakePlayers; }
[Serializable] public class FakePlayer { public string name; public int weeklyXp; }
[Serializable] public class Community { public string title, revealLine; public int current, target, perPlayerCatch, debugFillAmount; }
[Serializable] public class Dashboard { public int totalCatches, tiktokShares; public string mostHuntedArtist, peakHour; public SpotCount[] catchesPerSpot; }
[Serializable] public class SpotCount { public string spotId; public int catches; }

[Serializable] public class LyricsFile { public ArtistLyrics[] artists; }
[Serializable] public class ArtistLyrics { public string artistId; public LyricQuestion[] questions; }
[Serializable] public class LyricQuestion { public string type, song, question, before, answer, after; public string[] options; }
```

### `JsonUtility` gotchas
- It **can't read a top-level array** or a dictionary. That's why everything sits inside an object (`{ "lines": [...] }`).
- **Enums:** `mood` is a `string` in the JSON. Convert it with `Enum.Parse<ShellyMood>(line.mood, true)` (`ShellyMood { Normal, Happy, Sad, Surprised, Pointing }`).
- Missing or misspelled fields **don't throw an error**, they just stay `0` / `null`. If a value looks empty, check the spelling.
- Romanian diacritics work if the file is saved as **UTF-8** (and the TextMeshPro font has the ă, â, î, ș, ț glyphs).

## The rules behind the numbers (why these values)

- **One catch = 100 XP.** In the demo: Travis (100) + share (50) = 150 XP = level 2 → the "level up" moment is visible. The debug **+1000 XP** button shows the later levels.
- **Hype** multiplies XP and coins: `reward = round(base × hype)`. Sharing gives +0.5 (once per day), each inactive day takes away 0.25, clamped between 1.0 and 2.0.
- **CatchFlow (complete the lyric):** 2 rounds (silhouette → voice → name). A round = 3 questions, you need 2 correct, 10 s per question. The 6 questions come at random from `lyrics.json`, without repeats, so write **at least 6 per artist** (7 is safer). `shuffleOptions` shuffles the order of the 4 options, so the correct answer can sit first in the JSON.
- **Two question types:** `lyric` shows `question` + `before ____ after`, while `trivia` shows only `question` (`before`/`after` stay empty). Both have 4 options and the same timer, so the UI is the same.
- **Shop:** 50 coins per catch → the first skin (80) can be bought after 2 catches. The discount code is generated locally: `BPGO-` + 4 random characters (it's a façade, it isn't validated anywhere).
- **Leaderboard:** the real player is inserted into the list based on their XP for the week and then sorted.
- **Community bar:** +1 per catch, so it barely moves. The debug button adds 800 → reaches 5000 → reveals the headliner.

## TODO
- [ ] `hint_spot_1…5`: replace with real hints once Vlad's spot list arrives (the ids must match `spawnpoints.json`).
- [ ] `SPONSOR_TBD`: the sponsor's name for the drop in the shop.
- [ ] `lyrics.json`: replace the `TODO`s with real lines and delete the `EXEMPLU` question. Keep the fragments **short** (one line, not whole verses): lyrics are copyrighted.
