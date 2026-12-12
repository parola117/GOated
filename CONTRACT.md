# Contract între colegi: BeachPleaseGo

> **O singură sursă.** Planurile individuale ([PLAN_Coleg.md](PLAN_Coleg.md), PLAN_Romeo.md) trimit aici și nu copiază conținutul.
> Orice schimbare de aici se face doar **de comun acord**, într-un PR separat pe `main`.

Scheletul de cod pentru contract (`Scripts/Core/`) se pune pe `main` **înainte** să ne despărțim pe branch-uri.

## Cine ce face

| Persoană | Rol | Branch |
|---|---|---|
| **Romeo** (A) | AR, scanarea sălii, vânătoarea, spawn-urile | `feature/ar-hunt` |
| **Coleg** (B) | Captura, progresia, UI-ul, Shelly, share-ul, sunetele, textele | `feature/gameplay-ui` |
| **Bianca** | Modelul 3D Travis Scott și grafica 2D (Shelly, siluetă, portret, filtru, hartă, postere) | — (livrează fișiere) |

## Foldere și proprietari

```
Assets/_Project/
  Scripts/Core/          comun – ArtistData, GameEvents, SaveSystem (doar de comun acord)
  Scripts/AR/            Romeo
  Scripts/Hunt/          Romeo
  Scripts/Map/           Romeo
  Scripts/CatchFlow/     Coleg
  Scripts/Progression/   Coleg
  Scripts/UI/            Coleg
  Scripts/Shelly/        Coleg
  Scripts/Share/         Coleg
  Artists/<Nume>/        asset-uri de la Bianca, integrate de Coleg (ArtistData.asset, audio)
  Shelly/                sprite-uri de la Bianca, integrate de Coleg
  Map/                   desenată de Bianca, folosită de Romeo
  Data/                  spawnpoints.json (Romeo) · dialogues.json + balance.json (Coleg)
  Scenes/
    MainMenu.unity       Coleg
    Hunt.unity           Romeo
    AdminScan.unity      Romeo
    Filter.unity         Coleg
    Test_CatchFlow.unity Coleg (doar pentru test)
```

**Regula de aur:** o scenă are un singur proprietar. Coleg livrează UI-ul ca **prefab-uri**, iar Romeo le pune în `Hunt.unity`.

## `ArtistData` (ScriptableObject)

| Câmp | Tip | Exemplu |
|---|---|---|
| `id` | string | `travis_scott` |
| `displayName` | string | `Travis Scott` |
| `isSecret` | bool | `true` = siluetă până la captură · `false` = anunțat, deblocat din start (apare direct în colecție) |
| `silhouette` | Sprite | siluetă neagră |
| `portrait` | Sprite | poză pentru colecție |
| `modelPrefab` | GameObject | modelul 3D animat (sau un billboard ca placeholder) |
| `voiceHint` | AudioClip | indiciu audio pentru etapa „voce” |
| `beatClip` | AudioClip | opțional: muzica de fundal din timpul quiz-ului |
| `minigame` | enum | `LyricComplete` (singurul în MVP) |

Întrebările cu versuri **nu** stau în `ArtistData`, ci în `Data/lyrics.json`, căutate după `id`.
| `xpReward`, `coinReward` | int | 100, 50 |
| `perkDescription` | string | stretch |

## API-ul dintre bucăți

| Apel | Cine îl emite | Cine îl folosește |
|---|---|---|
| `CatchFlow.Begin(ArtistData artist, Action<bool> onFinished)` | Romeo (tap pe artist în AR) | Coleg. Overlay UI peste camera AR, **în aceeași scenă**, pentru că o scenă nouă ar reseta sesiunea AR |
| `GameEvents.ArtistCaught(ArtistData)` | Coleg (captură reușită) | toată lumea |
| `GameEvents.SpotDiscovered(string spotId)` | Romeo | Coleg (misiuni, Shelly) |
| `GameEvents.LiveEventStarted(string eventId)` | Romeo | Coleg (Shelly, bonus XP) |
| `Shelly.Say(string id)` / `Shelly.Say(string text, ShellyMood mood)` | oricine | Coleg |
| `PlayerProgress.IsCaught(id)`, `PlayerProgress.AddRewards(xp, coins)` | Coleg (implementare) | oricine |

## Git

- `main` e mereu funcțional. PR-uri **des**, după fiecare bucată care merge. Înainte de PR: `git merge main`.
- Dați commit **și la `.meta`**. Nu dați commit la `Library/`, `Builds/`, `Temp/`, `Logs/`, `UserSettings/`.
- Editați doar folderele și scenele voastre.
