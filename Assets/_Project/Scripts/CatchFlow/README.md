# CatchFlowQuiz: the capture challenge (task C1)

Owner: **Coleg**. Flow: **silhouette → quiz round 1 → voice → quiz round 2 → name reveal → rewards**.

## How it connects to Vlad's app
Vlad's code already does this when the player taps the artist in AR (`HuntController.StartCatch`):
```csharp
CatchFlow.Begin(view.Artist, success => { view.Refresh(); /* ... */ });
```
`CatchFlow` (in `Core/`, Vlad's) calls whoever is registered in `CatchFlow.Handler`. **`CatchFlowQuiz` registers itself there automatically when the app starts** (`RuntimeInitializeOnLoadMethod`), creates its own object and keeps it between scenes.

So you **don't need to change any scene** and Vlad doesn't need to change any code: once the quiz is in the project, tapping Travis opens the quiz instead of the instant catch.

On success the quiz calls `PlayerProgress.MarkCaught` + `AddRewards`, `GameEvents.RaiseArtistCaught` and `onFinished(true)`. After that, Vlad's `ArtistView` does the 3D reveal (texture, animation, sound).
On failure: `GameEvents.RaiseCatchFailed` and `onFinished(false)`.

## Files

| File | What it does |
|---|---|
| `CatchFlowQuiz.cs` | The whole quiz: questions from `Resources/lyrics.json`, timer, 4 options, rounds, reveal, rewards. **Builds its UI from code** (Canvas, sorting order 100, on top of Vlad's UI) |
| `QuizData.cs` | The classes for `lyrics.json` + the rule for which questions are "usable" (not TODO) |
| `CatchFlowTestLauncher.cs` | For testing only: a screen with a "Pornește captura" button, without AR |
| `../Shelly/ShellyLines.cs` | Turns line ids (`lyric_correct`, `catch_success`, ...) into text from `Resources/dialogues.json` and passes them to `Core.Shelly` |
| `../UI/UIFactory.cs` | Helpers for building UI from code |
| `../Progression/PlayerProgress.cs` | XP, coins, Hype, caught artists (keeps the API Vlad uses) |
| `../Progression/GameDataModels.cs` | The classes for `balance.json` |

The data (`lyrics.json`, `balance.json`, `dialogues.json`) lives in **`Assets/_Project/Resources/`**, so it gets into the build.

## Test 1: just the quiz, in the editor (no phone, no AR)
1. Open the project in Unity 6000.3.25f1. Wait for the import and check the **Console**: no red errors.
2. **File → New Scene → Basic** → save it as `Assets/_Project/Scenes/Test_CatchFlow.unity`.
3. **GameObject → Create Empty** → **Add Component → Catch Flow Test Launcher**. (Optional: tick *Reset Progress On Play*.)
4. Game window at a phone resolution (e.g. **1080x1920 Portrait**) → **Play** → **Pornește captura**.

You don't need to add `CatchFlowQuiz` by hand: it's created automatically.

## Test 2: the full app, on the phone
Build following `GHID_ECHIPA.md` (scenes `MainMenu`, `Hunt`, `AdminScan`) → **Vânătoare** → tap Travis → the quiz should appear instead of the instant catch.

## What you should see
- „Etapa 1/3 · Silueta”: a "?" in place of the silhouette, a question, 4 buttons and a bar that empties in 10 s (red in the last 3 s).
- A correct answer = green button, a wrong one = red + the correct one is shown.
- Round won → „Etapa 2/3 · Vocea” → round 2.
- Success → the name with a "pop" animation, screen shake, +XP / +Beach Coins → **Continuă** → back in AR, where Travis "jumps for joy".
- Fail → „A scăpat...” → **Închide**.

## Known issues / to check on first run
- The code **hasn't been compiled in Unity yet**. If you get errors in the Console, send them over.
- **Diacritics:** if ă, î, ș, ț show up as squares, the TMP font doesn't have them (fix: a font with Romanian support via *Window → TextMeshPro → Font Asset Creator*).
- If `lyrics.json` is missing or has no complete questions, the artist is caught directly (so the demo isn't blocked), with a warning in the Console.
