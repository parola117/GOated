# CatchFlow: the capture challenge (task C1)

Owner: **Coleg**. Flow: **silhouette → quiz round 1 → voice → quiz round 2 → name reveal → rewards**.

## Files

| File | What it does |
|---|---|
| `CatchFlow.cs` | The whole capture: picks questions from `lyrics.json`, timer, 4 options, rounds, reveal, rewards. **Builds its UI from code**, no prefab needed |
| `QuizData.cs` | The classes for `lyrics.json` + the rule for which questions are "usable" (not TODO) |
| `CatchFlowTestLauncher.cs` | For testing only: a screen with a "Pornește captura" button, without AR |
| `../UI/UIFactory.cs` | Helpers for building UI from code (canvas, text, buttons). Reusable for the other panels |
| `../Progression/PlayerProgress.cs` | XP, coins, Hype, caught artists, saved to `progress.json` |
| `../Progression/GameDataModels.cs` | The classes for `balance.json` |
| `../Core/ArtistData.cs`, `../Core/GameEvents.cs` | **Shared code (proposal)**. Romeo has to agree before they go onto `main` |

## How you test it (first time, ~5 minutes)

1. Open the project in Unity 6000.3.25f1. Wait for the import to finish and check the **Console**: there should be no red errors.
   If you get the *Import TMP Essentials* window, press **Import TMP Essentials**.
2. **File → New Scene → Basic (Built-in)** (or whichever one has a camera) → **Create**.
   Save it at `Assets/_Project/Scenes/Test_CatchFlow.unity`.
3. **GameObject → Create Empty**, name it `CatchFlow`. **Add Component → Catch Flow**.
   In the Inspector, drag `Assets/_Project/Data/lyrics.json` into **Lyrics Json** and `balance.json` into **Balance Json**.
4. **GameObject → Create Empty**, name it `TestLauncher`. **Add Component → Catch Flow Test Launcher**.
   (Optional: tick *Reset Progress On Play* so you start from 0 every time.)
5. In the Game window choose a phone resolution (e.g. **1080x1920 Portrait**), then **Play** → **Pornește captura**.

## What you should see
- „Etapa 1/3 · Silueta”: a "?" in place of the silhouette, a question, 4 buttons and a bar that empties in 10 s.
- At the last 3 seconds the bar turns red. A correct answer = green button, a wrong one = red + the correct one is shown.
- Round won → „Etapa 2/3 · Vocea” (plays `voiceHint`, if set) → round 2.
- Success → the name "Travis Scott" with a "pop" animation, screen shake, +XP / +Beach Coins → **Continuă**.
- Fail → „A scăpat...” → **Închide**.

Note: while `lyrics.json` has only 3 complete questions (the TODOs are skipped automatically), the questions **repeat**, and you'll see a warning in the Console. That's normal until you add the rest.

## Integration with Romeo (later)
In `Hunt.unity` there has to be an object with `CatchFlow` (with the JSONs set). When the player taps the artist:

```csharp
CatchFlow.Begin(artistData, success =>
{
    if (success) { /* hide the 3D model, mark the spot as done */ }
    else         { /* the artist "runs away", comes back later */ }
});
```

## Connections with other parts
- **Shelly** (C3) will listen to `CatchFlow.OnDialogueCue` and say the lines with those ids: `catch_start`, `lyric_correct`, `lyric_wrong`, `lyric_timeout`, `catch_success`, `catch_fail`.
- **Sounds:** drag the `.ogg` files into the `Sfx ...` fields in the Inspector. They're optional, it works without them too.
- **Graphics from Bianca:** set `silhouette` and `portrait` in the `ArtistData`. If there's only a portrait, the code shows it colored black as a silhouette.

## Known issues / to check on first run
- The code **hasn't been compiled yet** (it was written without Unity). If you get errors in the Console, send them over and we'll fix them.
- **Diacritics:** if ă, î, ș, ț show up as squares, the default TMP font doesn't have them. The fix: a font with Romanian support (e.g. Roboto/Montserrat from Google Fonts) → *Window → TextMeshPro → Font Asset Creator*.
- `Handheld.Vibrate()` only works on the phone, not in the editor.
