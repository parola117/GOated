# Plan – Vlad (Persoana A): AR, scanarea sălii și vânătoarea de artiști

Branch: **`Vlad`**
Coleg: Persoana B → [PLAN_Coleg.md](PLAN_Coleg.md) (gameplay, progresie, UI, conținut) · Reguli comune: [CONTRACT.md](CONTRACT.md)

## Rezumat

**Tu ești responsabil de tot ce ține de lumea reală și de AR:** scanarea sălii de la Romexpo, apariția artiștilor în AR în spoturi fixe, harta sălii cu poziția jucătorului, evenimentele live și buildul pe telefon.

**Stare:**
- ✅ Unity 6000.3.25f1 + Android instalat, trimis colegilor pe stick.
- ✅ Google Cloud: proiect, ARCore API, ecran OAuth, colegii adăugați.
- ✅ Telefon (Galaxy A56, ARCore + Depth): testul AR merge în sală.
- ✅ Pachetul ARCore Extensions reparat (eroarea `UnityEditor.iOS`).
- ✅ Contractul în cod (`Scripts/Core`) + AdminScan + Hunt + meniul temporar + meniul de configurare `BeachPleaseGO`.
- ⬜ Client OAuth Android cu SHA-1-ul laptopului.
- ⬜ Build cu scenele noi + prima scanare a scenei din sală.
- ⬜ Anchor ID-ul pus în `Resources/spawnpoints.json`.

**Ce urmează:**
1. Scena **AdminScan**: testare în sală (scanezi și salvezi spotul de pe scenă cu Cloud Anchors).
2. Scena **Hunt**: testare (Travis apare pe scenă, tap → provocarea de captură a colegului).
3. Planul de rezervă: plasarea manuală a artistului pe scenă (fără postere).
4. Harta sălii cu poziția jucătorului.
5. Evenimentele live.
6. Raid co-op (stretch).
7. Buildurile și pregătirea demo-ului.

---

## Decizii, foldere, `ArtistData` și API-ul dintre bucăți

Toate sunt într-un singur loc: **[CONTRACT.md](CONTRACT.md)**. Nu le copia aici.

---

## Detaliat – Faza 0: acum, fără Unity

### 0.1 Unity pentru amândoi
- Descarcă **Unity 6000.3.25f1** + **Android Build Support (OpenJDK, SDK & NDK)** pe cea mai rapidă conexiune pe care o găsești (de exemplu hotspot de pe telefon).
- Copiază folderul `C:\Program Files\Unity\Hub\Editor\6000.3.25f1` arhivat pe stick și dă-l colegului (vezi [TUTORIAL_INSTALARE.md](TUTORIAL_INSTALARE.md), secțiunea 2.3b).

### 0.2 Repo-ul (cu ajutorul lui Claude)
- Scoatem din git `build_BackUpThisFolder_ButDontShipItWithYourGame/` (~800 MB) și `IRVA_AR_BurstDebugInformation_DoNotShip/` și le punem în `.gitignore`.
- Adăugăm în `.gitattributes` (Git LFS): `*.glb`, `*.gltf`, `*.png`, `*.jpg`, `*.wav`, `*.mp3`, `*.ogg`, `*.psd`.
- Creăm structura de foldere de mai sus, iar Claude scrie scheletul contractului (`Scripts/Core`).
- Commit pe `main` → apoi creați `Vlad` și `feature/gameplay-ui`.

### 0.3 Google Cloud și telefonul
- Proiect Google Cloud `BeachPleaseGO`, ARCore API activat, ecranul de consimțământ OAuth, colegul adăugat ca Editor.
- OAuth client Android pentru `com.goated.beachpleasego` cu SHA-1-ul tău (după primul build). Colegul își face și el unul.
- Telefonul: Google Play Services for AR, Developer Mode, USB debugging.

### 0.4 Recunoașterea sălii (cel mai important lucru de făcut acum)
Mergi prin sală și alege **5–6 spoturi** unde vor apărea artiștii.
- Alege locuri cu **elemente fixe și cu textură**: bannere, stâlpi cu afișe, colțuri de perete cu obiecte, standuri care nu se mută. Evită pereții albi goi, sticla, oglinzile și locurile prin care trec mulți oameni.
- **Fotografiază** fiecare spot din 2–3 unghiuri.
- **Măsoară** (aproximativ, în pași) poziția fiecărui spot față de un punct de referință, de exemplu intrarea: X și Y în metri.
- Fă o **schiță a sălii văzută de sus** (pe hârtie e ok): pereți, stâlpi, intrări, mese, spoturile numerotate. O fotografiezi și o dai colegului ca s-o deseneze curat.
- Spotul principal pentru demo: **scena din sala cu pereți negri**. Travis apare pe scenă.

### 0.5 Tabelul de spoturi și evenimente (`Assets/_Project/Resources/spawnpoints.json`)
| spotId | nume | x (m) | y (m) | artistId | descriere |
|---|---|---|---|---|---|
| spot_01 | Intrare | 0 | 0 | — (tutorial, artist anunțat) | lângă bannerul X |
| spot_02 | Main Stage | 12 | 4 | travis_scott | lângă scena hackathonului |
| … | | | | | |

Evenimente live (`live_events`): `eventId`, `spotId`, `artistId`, `oraStart`, `oraStop`, `text`. Exemplu: „Travis Scott e pe Main Stage între 15:00 și 15:15, iar cine îl prinde atunci primește un autograf ediție limitată”. Pentru demo adăugăm și un **buton de debug** care pornește evenimentul imediat.

---

## Detaliat – după ce ai Unity

Prioritate: **MUST** = trebuie la demo · **SHOULD** = foarte util · **COULD** = dacă rămâne timp.

### R1. Verificarea proiectului (MUST)
- Deschizi proiectul, treci pe Android, faci build cu scena L3 existentă pe telefon. Așa știm că tot lanțul merge.
- Setezi ARCore Extensions: **Keyless** și Cloud Anchors activat.

### R2. Scena AdminScan (MUST) – „scanarea sălii”
Pornește de la L3 și de la sample-ul Persistent Cloud Anchors.
- Alegi spotul din listă (spot_01 … spot_06) → filmezi zona → indicatorul de calitate a hărții ajunge la verde → **Host**.
- Anchor ID-ul se salvează lângă spotId în `spawnpoints.json` pe telefon. Un buton exportă/afișează JSON-ul, ca să-l poți pune și în proiect.
- E un mod ascuns pentru organizatori, accesibil din meniu cu un cod sau cu apăsare lungă pe logo.
- **Refaci scanarea în dimineața demo-ului.**

### R3. Scena Hunt (MUST) – vânătoarea
- La pornire, Shelly spune: „Mișcă telefonul încet ca să văd sala!”.
- Faci resolve pe anchor-urile din `spawnpoints.json`. Când un spot e găsit, pe el apare artistul:
  - dacă `isSecret` și nu e prins: **siluetă neagră** + particule/aură;
  - dacă e prins: modelul 3D animat (idle).
- Folosește un placeholder (capsulă cu numele „Travis Scott” deasupra) până vine modelul de la coleg.
- **Hint-uri:** dacă jucătorul nu găsește nimic 20 de secunde, apare `Shelly.Say("hint_...")` cu o săgeată pe margine spre cel mai apropiat spot (calculată din poziția pe hartă).
- **Tap pe artist** → `CatchFlow.Begin(artist, onFinished)`. La succes, silueta se transformă în model 3D, cu animația de dans și confetti. La eșec, artistul „fuge” (dispare 30 de secunde).
- Emite `GameEvents.SpotDiscovered(spotId)` prima dată când e găsit un spot.

### R4. Plasarea manuală, ca plan de rezervă (MUST)
- Fără postere (decizie de echipă).
- Dacă resolve-ul Cloud Anchor nu reușește în ~15 secunde, Shelly spune: „Atinge scena ca să-l chemi pe Travis!”. Jucătorul atinge podeaua scenei (plan detectat), iar artistul apare acolo.
- Logica de spawn trebuie să fie **aceeași** pentru ambele surse, ca anchor-ul să fie doar „de unde vine poziția”.
- Placeholder până vine modelul: **capsulă cu numele deasupra** („Travis Scott”), cu eticheta orientată mereu spre cameră.

### R5. Harta sălii (SHOULD)
- Ecran 2D cu imaginea hărții (de la coleg) și spoturile marcate. Spoturile descoperite sunt colorate, cele nedescoperite au semnul „?”.
- Punctul jucătorului: după ce un anchor e recunoscut, știi unde e jucătorul în sală (poziția spotului din tabel). Apoi îl urmărești cu poziția camerei AR față de acel punct.
- Se deschide ca mini-hartă în colțul ecranului Hunt; tap pe ea → hartă pe tot ecranul.

### R6. Evenimente live (SHOULD)
- `LiveEventManager` citește `live_events` și, în intervalul de timp, schimbă artistul de la spot (de exemplu adaugă o aură specială și un autograf „ediție limitată”).
- Emite `GameEvents.LiveEventStarted`, iar Shelly anunță evenimentul (partea colegului).
- Butonul de debug pornește evenimentul instant, pentru demo.

### R7. Raid co-op (COULD)
- Variantă realistă pentru demo: 2 telefoane fac resolve pe **același** anchor și văd același artist în același loc (asta merge deja cu Cloud Anchors).
- Sincronizarea capturii între telefoane cere server, deci o simulăm: „2/3 jucători prezenți” cu boți, sau un buton pe al doilea telefon.

### R8. Build și demo (MUST)
- Faci build de la fiecare merge în `main`, pe telefon.
- scrcpy pentru proiectare la pitch.
- Scenariul de demo (îl repetați amândoi): deschidere → Shelly → găsești spotul → siluetă → provocarea → reveal Travis Scott → recompense → colecție → share TikTok.
- Plan de rezervă la demo: plasarea manuală (tap pe scenă) + buton de debug „spawn în fața mea”.

---

## Ce primești de la coleg și când
| Ce | Când îți trebuie | Ce folosești până atunci |
|---|---|---|
| Prefab-ul `CatchFlow` (overlay-ul cu provocarea) | R3 | un buton „Win/Lose” de test |
| Modelul Travis Scott + silueta | R3 | capsulă cu numele deasupra |
| Prefab-ul Shelly (UI) | R3 | `Debug.Log` |
| Imaginea hărții | R5 | un dreptunghi gri |

## Ce îi dai colegului
- Schița sălii + fotografiile spoturilor (Faza 0.4) → el desenează harta.
- Lista de spoturi și evenimente (Faza 0.5) → el scrie dialogurile lui Shelly pentru fiecare spot și eveniment.
