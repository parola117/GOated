# Audio: checklist (task 0.1)

Owner: **Coleg**. You find, edit and name the files. They go in the folders below.

## What we need

| File | Folder | Specs | Search on Pixabay / freesound |
|---|---|---|---|
| `beat_travis.ogg` | `Artists/TravisScott/Audio/` | 30–60 s, stereo, **optional**: background music during the lyric quiz, loops | "dark trap beat", "hip hop instrumental" |
| `voice_hint_travis.ogg` | `Artists/TravisScott/Audio/` | 3–6 s, mono, recorded by you | — (see below) |
| `sfx_correct.ogg` | `Audio/SFX/` | < 0.5 s, mono, correct answer | "correct", "ding" |
| `sfx_wrong.ogg` | `Audio/SFX/` | < 0.5 s, mono, wrong answer or time ran out | "error", "record scratch" |
| `sfx_tick.ogg` | `Audio/SFX/` | < 0.2 s, mono, the timer's last 3 seconds | "clock tick" |
| `sfx_catch_success.ogg` | `Audio/SFX/` | 1–2 s | "success fanfare", "win" |
| `sfx_catch_fail.ogg` | `Audio/SFX/` | ~1 s | "fail", "lose" |
| `sfx_coins.ogg` | `Audio/SFX/` | < 1 s | "coin" |
| `sfx_level_up.ogg` | `Audio/SFX/` | 1–2 s | "level up" |
| `sfx_shelly_pop.ogg` | `Audio/SFX/` | < 0.3 s | "pop", "bubble" |
| `sfx_reveal.ogg` | `Audio/SFX/` | 1–3 s, for the moment the name appears | "whoosh reveal", "riser" |

**Format:** `.ogg` (small, Unity handles it well). SFX in mono, the beats in stereo, 44.1 kHz.

## Steps in Audacity (free)
1. **Import** the downloaded file.
2. **Trim** the beat so it loops cleanly (the end joins up with the start). You no longer need the BPM: the quiz doesn't depend on rhythm.
3. *Effect → Normalize* (−1 dB), so every file has the same volume.
4. *File → Export → Export as OGG*, quality 5.
5. Fill in the table below.

## Voice hint
Don't use the original song. Record a line yourself with your phone, e.g. *"Sunt din Houston și am un parc de distracții..."* or *"Mergem la... Utopia?"*. In Audacity: *Noise Reduction* → *Normalize* → export mono.

## Original songs (e.g. FE!N) for the live demo only
- Put them **only** in `Artists/TravisScott/Audio/local_only/`. That folder is in `.gitignore`, so it **never gets committed**.
- In the Inspector, temporarily drag that clip into `ArtistData.beatClip` on the presentation phone. **Don't commit the change** to `TravisScott.asset`, otherwise the asset points to a missing file for everyone else.
- Check the hackathon rules on copyrighted content.

## License table (fill it in for every file)

| File | Source (link) | License | Notes |
|---|---|---|---|
| beat_travis.ogg | | Pixabay Content License | |
| sfx_correct.ogg | | | |
| sfx_wrong.ogg | | | |
| sfx_tick.ogg | | | |
| sfx_catch_success.ogg | | | |
| sfx_catch_fail.ogg | | | |
| sfx_coins.ogg | | | |
| sfx_level_up.ogg | | | |
| sfx_shelly_pop.ogg | | | |
| sfx_reveal.ogg | | | |
| voice_hint_travis.ogg | recorded by us | own | |
