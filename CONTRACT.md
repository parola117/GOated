# Contract între colegi: BeachPleaseGo

> **O singură sursă.** Planurile individuale ([PLAN_Vlad.md](PLAN_Vlad.md), [PLAN_Coleg.md](PLAN_Coleg.md)) trimit aici și nu copiază conținutul.
> Orice schimbare de aici se face doar **de comun acord**, într-un PR separat pe `main`.

Scheletul de cod pentru contract e deja scris în `Assets/_Project/Scripts/Core/` (plus stub-ul `Scripts/Progression/PlayerProgress.cs`).

## Decizii luate

- **Fără rarități.** Artiștii sunt **anunțați** (`isSecret = false`, deblocați din start) sau **secreți** (`isSecret = true`, descoperiți prin captură: captura = reveal).
- Demo-ul rulează **doar în sala de la Romexpo** (sala cu pereți negri). Travis Scott apare **pe scenă**.
- **Fără postere.** Locul e găsit cu **Cloud Anchors**. Plan de rezervă: **plasarea manuală** (tap pe podeaua scenei).
- **Doar Android.** **Stocare locală** (JSON pe telefon), fără server. Leaderboard-ul și progresul comunității sunt simulate.
- **Doar tooluri gratuite.**
- Mini-jocul din MVP: **`LyricComplete`** (completezi versurile).
- Mascota-ghid: **Shelly** (stil Duolingo, 2D în UI).
- Fără nume, artă, sunete sau UI din Pokémon.

## Cine ce face

| Persoană | Rol | Branch |
|---|---|---|
| **Vlad** (A) | AR, scanarea sălii, vânătoarea, spawn-urile, build-urile | `Vlad` |
| **Coleg** (B) | Captura, progresia, UI-ul, Shelly, share-ul, sunetele, textele | `feature/gameplay-ui` |
| **Bianca** | Modelul 3D Travis Scott și grafica 2D (Shelly, siluetă, portret, autograf, filtru, hartă) | — (livrează fișiere) |

## Foldere și proprietari

```
Assets/_Project/
  Scripts/Core/          comun – ArtistData, GameEvents, CatchFlow, Shelly, SaveSystem (doar de comun acord)
  Scripts/AR/            Vlad (Cloud Anchors, AdminScan, spoturi)
  Scripts/Hunt/          Vlad (vânătoarea, artistul în AR, meniul temporar)
  Scripts/Map/           Vlad
  Scripts/CatchFlow/     Coleg
  Scripts/Progression/   Coleg (PlayerProgress.cs e un stub: extinde-l, păstrează metodele publice)
  Scripts/UI/            Coleg
  Scripts/Shelly/        Coleg
  Scripts/Share/         Coleg
  Editor/                Vlad (meniul BeachPleaseGO: configurare ARCore + creare scene)
  Resources/spawnpoints.json   Vlad (spoturile + Anchor ID-urile)
  Artists/<Nume>/        asset-uri de la Bianca, integrate de Coleg
    Resources/Artists/<Nume>.asset   ArtistData (trebuie să stea într-un folder Resources/Artists)
  Shelly/                sprite-uri de la Bianca, integrate de Coleg
  Map/                   desenată de Bianca, folosită de Vlad
  Data/                  dialogues.json, balance.json, lyrics.json (Coleg)
  Scenes/
    MainMenu.unity       Coleg (acum există un meniu temporar, generat din cod)
    Hunt.unity           Vlad
    AdminScan.unity      Vlad
    Filter.unity         Coleg
    Test_CatchFlow.unity Coleg (doar pentru test)
```

**Regula de aur:** o scenă are un singur proprietar. Colegul livrează UI-ul ca **prefab-uri**, iar Vlad le pune în `Hunt.unity`.

**Scenele lui Vlad** (`MainMenu`, `Hunt`, `AdminScan`) se generează din meniul Unity **BeachPleaseGO → 2. Creează scenele**. Nu le edita de mână: se pierde la următoarea regenerare.

> ⚠️ **Fișierele `.json` citite de aplicație pe telefon** trebuie să stea într-un folder `Resources/` (citite cu `Resources.Load<TextAsset>("nume")`) sau să fie referite direct dintr-un câmp `TextAsset` al unui script. Un fișier din `Data/` care nu e referit nicăieri **nu intră în build**.

## `ArtistData` (ScriptableObject)

Se creează din **Assets → Create → BeachPleaseGO → Artist Data**.

| Câmp | Tip | Exemplu |
|---|---|---|
| `id` | string | `travis_scott` (același ca `artistId` din `spawnpoints.json`) |
| `displayName` | string | `Travis Scott` |
| `isSecret` | bool | `true` = siluetă / „???” până la captură · `false` = anunțat, deblocat din start |
| `silhouette` | Sprite | siluetă neagră |
| `portrait` | Sprite | poză pentru colecție |
| `autograph` | Sprite | autograful virtual |
| `modelPrefab` | GameObject | modelul 3D (`.glb` importat cu glTFast sau `.fbx`). Gol = placeholder: **capsulă de 1,8 m cu numele deasupra** |
| `modelHeight` | float | 1.8: modelul e scalat automat la înălțimea asta, cu picioarele pe podea |
| `modelYawOffset` | float | 0 sau 180, dacă modelul stă cu spatele la jucător |
| `idleAnimation` | AnimationClip | opțional: animația în buclă. Cu importul glTFast pe **Legacy** nu trebuie completat, se folosește automat primul clip al modelului |
| `placeholderColor` | Color | culoarea capsulei cât timp nu există model |
| `voiceHint` | AudioClip | indiciu audio pentru etapa „voce” |
| `beatClip` | AudioClip | opțional: muzica de fundal din timpul quiz-ului |
| `beatBpm` | float | tempo-ul pentru `beatClip` |
| `minigame` | enum | `LyricComplete` (singurul în MVP) · `DJCrossfader`, `RhymePick` (stretch) |
| `xpReward`, `coinReward` | int | 100, 50 |
| `perkDescription` | string | stretch |

Întrebările cu versuri **nu** stau în `ArtistData`, ci în `lyrics.json`, căutate după `id`.

## API-ul dintre bucăți

| Apel | Cine îl emite | Cine îl folosește |
|---|---|---|
| `CatchFlow.Begin(ArtistData artist, Action<bool> onFinished)` | Vlad (tap pe artist în AR) | Coleg. Overlay UI peste camera AR, **în aceeași scenă** (o scenă nouă ar reseta sesiunea AR) |
| `CatchFlow.Handler = (artist, onFinished) => { … }` | Coleg (overlay-ul se înregistrează la pornire) | — Fără handler, artistul e prins instant (stub, pentru teste) |
| `GameEvents.RaiseArtistCaught(ArtistData)` / evenimentul `ArtistCaught` | Coleg (captură reușită) | toată lumea |
| `GameEvents.RaiseCatchFailed(ArtistData)` / `CatchFailed` | Coleg | toată lumea |
| `GameEvents.RaiseSpotDiscovered(string spotId)` / `SpotDiscovered` | Vlad | Coleg (misiuni, Shelly) |
| `GameEvents.RaiseLiveEventStarted(string eventId)` / `LiveEventStarted` | Vlad | Coleg (Shelly, bonus XP) |
| `Shelly.Say(string id)` / `Shelly.Say(string text, ShellyMood mood)` | oricine | Coleg (UI-ul ascultă `Shelly.LineRequested` și `Shelly.TextRequested`) |
| `PlayerProgress.IsCaught(id)`, `MarkCaught(id)`, `AddRewards(xp, coins)` | Coleg (implementare) | oricine |
| `SaveSystem.Save(fileName, data)` / `Load<T>(fileName)` | oricine | JSON în `Application.persistentDataPath` |

## Git

- `main` e mereu funcțional. PR-uri **des**, după fiecare bucată care merge. Înainte de PR: `git merge main`.
- Dați commit **și la `.meta`**. Nu dați commit la `Library/`, `Builds/`, `Temp/`, `Logs/`, `UserSettings/`.
- Editați doar folderele și scenele voastre.
- **Build-urile pentru telefon le face Vlad**, de pe laptopul lui: clientul OAuth din Google Cloud e legat de SHA-1-ul lui. Cine face build de pe alt laptop își trimite SHA-1-ul lui Vlad, care îi creează un client OAuth.
