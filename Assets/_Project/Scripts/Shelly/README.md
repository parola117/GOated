# Selly: the "omniscient" guide in the room

Owner: **Coleg**. Selly is a 3D model that **stands in the room, in the Hunt scene, and says everything that goes through `Core.Shelly`**: Vlad's lines ("Mișcă telefonul încet...", "Atinge-l ca să-l prinzi") and the quiz lines ("Corect!", "L-ai prins!").

## Files
| File | What it does |
|---|---|
| `SellyPresence.cs` | Shows up **automatically** when the `Hunt` scene starts (no scene changes needed). Stands on the floor, ~2.2 m from the player and slightly to the left, always turns towards the player, "breathes" and bounces while talking. The line appears in a bubble above his head; if he isn't in the frame, it shows up at the bottom of the screen with an arrow (◀ / ▶) towards him |
| `ShellyLines.cs` | Turns line ids from `Resources/dialogues.json` into text (random variant) and passes them to `Core.Shelly` |
| `../../Shelly/Resources/Shelly/selly.glb` | The model (Tripo AI, ~6.5 MB). Loaded with `Resources.Load("Shelly/selly")` |

## ⚠️ One-time setup: the meshopt package
The model is compressed with **meshopt** (`EXT_meshopt_compression`). glTFast can only read it if the package that decompresses it is installed:

1. In Unity: **Window → Package Manager**.
2. **+** (top left) → **Install package by name...**
3. Name: `com.unity.meshopt.decompress` → **Install** (leave the version empty, Unity picks the compatible one).
4. Commit `Packages/manifest.json` and `Packages/packages-lock.json`, so the whole team gets it.

Without the package the model doesn't import: you get an error in the Console, and Selly shows up as a **capsule** (the code keeps working).

Alternative without the package: re-export the model without compression (e.g. from Blender: Import glTF → Export glTF, without "Compression") and replace `selly.glb`.

## How you test it
- **In the editor:** open `Assets/_Project/Scenes/Hunt.unity` → Play. Without AR, Selly appears after ~6 s in front of the camera, to the left.
- **On the phone:** build following `GHID_ECHIPA.md` → **Vânătoare** → after AR starts, Selly appears next to you and starts talking.

## Settings (in `SellyPresence`)
`height` (1.75 m), `distance` (2.2 m), `sideAngle` (-40° = to the left), `turnSpeed`. The object is created from code, so to change them edit the default values in the script.

## Notes
- Selly **has no collider**, so taps go to Travis, not to him.
- The model has **no animations** (it's static from Tripo). The "breathing" and the bounce while talking are done from code. If Bianca rigs it in Mixamo, we can add idle/talk animations.
- The image of a real person: fine for the hackathon demo, but a public launch needs his consent.
