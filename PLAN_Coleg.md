# Plan – Coleg (Persoana B): captura, progresia, UI-ul și conținutul

Branch: **`feature/gameplay-ui`** · Contract comun: **[CONTRACT.md](CONTRACT.md)** · Context: [Instructor.md](Instructor.md)

## Pe scurt

Ești responsabil de **tot ce se întâmplă după ce artistul e găsit**: captura (reveal + quiz-ul cu versuri), recompensele, colecția, Shelly, share-ul pe TikTok și meniul. Plus **sunetele** și **textele**.
Nu faci tu: AR-ul și vânătoarea (Romeo), modelul 3D și grafica (Bianca).

Totul se împarte în trei niveluri:
- **Funcțional:** are logică reală și trebuie să meargă la demo.
- **Fațadă:** ecrane care arată reale, cu date hardcodate din `balance.json` și butoane de debug. Nu au logică în spate.
- **Stretch:** doar dacă rămâne timp.

---

## 1. Scenariul de demo (scris primul, decide prioritățile)

1. Pornești aplicația. Shelly face onboarding-ul (3 replici).
2. **Vânătoare** (Romeo): găsești silueta lui Travis Scott în sală.
3. **Captura:** siluetă → versuri, runda 1 → voce → versuri, runda 2 → **reveal cu nume**, confetti și vibrație.
4. Ecranul de recompense: XP și monede (x Hype).
5. **Colecția:** Travis apare cu portret.
6. **Filtrul** + share pe TikTok → Hype x2. Shelly te felicită.
7. **Drumul spre Litoral**, magazinul (cu un drop de sponsor), leaderboard-ul și bara comunității. Butonul de debug umple bara → reveal headliner.
8. *(opțional)* **Dashboard organizator**: ecranul de business pentru juriu.

> **Plan de rezervă:** dacă AR-ul cedează în sală, pasul 2 se sare. Captura pornește din meniu, din panoul de debug.

---

## 2. Toate task-urile

Status: ⬜ de făcut · 🟨 în lucru · ✅ gata

### Faza 0: acum, fără Unity

| # | Task | Nivel | Depinde de | Status |
|---|---|---|---|---|
| 0.1 | ~~**Sunetele**~~: nu mai e nevoie, demo-ul merge fără sunete (câmpurile din Inspector rămân goale) | — | — | ❌ renunțat |
| 0.2 | **Textele:** `dialogues.json` (Shelly + misiuni) | Funcțional | lista de spoturi de la Romeo (opțional) | ⬜ |
| 0.3 | **Balansul:** `balance.json` (XP, monede, Hype, niveluri, magazin, leaderboard fictiv) | Fațadă | — | ⬜ |
| 0.4 | **Scenariul de demo** (secțiunea 1), validat cu Romeo | — | — | ⬜ |
| 0.5 | **Versurile:** `lyrics.json`, minimum 6 întrebări pentru Travis | Funcțional | — | ⬜ |
| — | Machetele de UI | — | — | ✅ există |

### După ce ai Unity

| # | Task | Nivel | Depinde de | Status |
|---|---|---|---|---|
| C1 | `CatchFlow`: reveal în 3 etape + quiz-ul cu versuri | Funcțional | 0.5 (versuri) | 🟨 cod scris, netestat în Unity |
| C2 | `PlayerProgress` + `SaveSystem` (JSON local) | Funcțional | — | 🟨 versiune simplă (fără scăderea Hype) |
| C3 | Shelly: prefab, `Say()`, onboarding, reacții la evenimente | Funcțional | 0.2 | ⬜ |
| C4 | Colecția | Funcțional | C2 | ⬜ |
| C5 | Filtrul + share-ul pe TikTok | Funcțional | asset-urile de filtru de la Bianca | ⬜ |
| C6 | Meniul principal + HUD + navigarea | Funcțional | — | ⬜ |
| C7 | Panoul de debug pentru demo | Funcțional | C2 | ⬜ |
| C8 | Efectele de reveal: vibrație, screen shake, confetti, slow-mo | Funcțional | C1 | ⬜ |
| F1 | Drumul spre Litoral (10 niveluri) | Fațadă | 0.3 | ⬜ |
| F2 | Magazinul (skinuri, merch, un drop de sponsor) | Fațadă | 0.3 | ⬜ |
| F3 | Leaderboard-ul + bara comunității | Fațadă | 0.3 | ⬜ |
| F4 | Dashboard organizator | Fațadă | — | ⬜ |
| S1 | Variantă de quiz: scrii cuvântul în loc să-l alegi | Stretch | C1 | ⬜ |
| S2 | Perkuri / crew de 3 | Stretch | C2 | ⬜ |
| S3 | Raid co-op | Stretch | Romeo | ⬜ |

**Ordinea recomandată:** C1 → C2 → C6 → C3 → C4 → C7 → C5 → C8 → F1–F4 → S.

---

## 3. Dependențe

### Ce primești
| De la | Ce | Pentru | Până vine, folosești |
|---|---|---|---|
| Bianca | Modelul 3D Travis Scott (idle, dans, salut) | ArtistData | capsulă gri / billboard |
| Bianca | Shelly (5 expresii), silueta și portretul lui Travis | C1, C3, C4 | PNG-uri placeholder (forme simple + text) |
| Bianca | Asset-urile de filtru (ochelari, șapcă, ramă `#BeachPleaseGO`) | C5 | un pătrat colorat |
| Romeo | Lista de spoturi și evenimente | 0.2 (hint-urile lui Shelly) | texte generice |
| Romeo | `Hunt.unity` cu apelul `CatchFlow.Begin` | integrare | `Test_CatchFlow.unity` cu un buton |

### Ce dai
| Cui | Ce |
|---|---|
| Romeo | Prefab-urile `CatchFlow`, `Shelly` și panourile UI (colecție, magazin etc.) |
| Romeo | `ArtistData` pentru Travis Scott, cu asset-urile de la Bianca și audio-ul |

---

## 4. Detalii pe task

### 0.1 Sunetele
- Surse: **Pixabay Music / Sound Effects**, **freesound.org** (filtru CC0).
- Un **beat de fundal** de 30–60 s pentru quiz (opțional, rulează în buclă). Nu mai ai nevoie de BPM.
- Efecte: răspuns corect, răspuns greșit, tic-tac la ultimele 3 secunde, captură reușită, eșec, monede, level up, „pop”-ul lui Shelly.
- **Indiciul vocal:** **nu** folosi melodia originală (are drepturi de autor). Înregistrează un indiciu vorbit („Sunt din Houston și am un parc de distracții...”) sau un beat în stilul lui.

### 0.2 Textele (`dialogues.json`)
| id | când apare | expresie | text |
|---|---|---|---|
| `onboarding_1` | prima pornire | happy | „Salut! Sunt Shelly și te ajut să-i găsești pe artiștii de la Beach, Please!” |
| `scan_room` | începe Hunt | normal | „Mișcă telefonul încet ca să văd sala!” |
| `hint_artist_near` | 20 s fără descoperiri | pointing | „Simt un artist în apropiere... uită-te spre scenă!” |
| `catch_success` | captură reușită | happy | „L-ai prins! Uite cine era!” |
| `catch_fail` | eșec | sad | „A scăpat... mai încearcă!” |
| `live_event` | eveniment live | surprised | „Travis e pe Main Stage ACUM! Fugi!” |
| `mission_tiktok` | după prima captură | pointing | „Filmează-te cu filtrul și postează cu #BeachPleaseGO pentru Hype x2!” |

Scrie câte un hint pentru fiecare spot și **2–3 variante** pentru fiecare reacție, ca să nu se repete.

### 0.3 Balansul (`balance.json`, fațadă)
Valorile sunt doar pentru afișare, nu e nevoie de un sistem economic real.
- **XP:** pe captură, pe mini-joc rejucat, pe postare TikTok (maximum 1 pe zi).
- **Drumul spre Litoral:** 10 niveluri cu pragurile de XP și recompensele (monede, skin, reducere 5% → 10% → 15%, voucher de merch, tombola VIP la final).
- **Hype:** de la x1.0 la x2.0. Ce îl crește și cât scade pe zi fără activitate.
- **Magazinul:** 4–6 produse în Beach Coins (skin, reducere, merch, **un drop de sponsor**). Fără plăți cu bani reali.
- **Leaderboard fictiv:** 10 jucători inventați, cu jucătorul real intercalat. Bara comunității: 4.200 / 5.000 de capturi.

### C1. CatchFlow
Overlay UI (prefab) pornit cu `CatchFlow.Begin(artist, onFinished)`:
1. **Siluetă:** se vede doar silueta → runda 1 de versuri.
2. **Voce:** pornește `voiceHint` → runda 2 de versuri.
3. **Nume:** numele apare cu animație → `onFinished(true)`.

**Completează versurile:** pe ecran apare un vers dintr-o piesă a artistului, cu un cuvânt lipsă (`before ___ after`), și 4 butoane cu variante. Ai 10 secunde, timp în care o bară se golește.
- O rundă = **3 întrebări**, trebuie să răspunzi corect la **2**. Dacă nu reușești, urmează eșecul → `onFinished(false)`, iar artistul revine mai târziu (Encore).
- Cele 6 întrebări se aleg aleator din `lyrics.json` după `artist.id`, fără repetare. Variantele se amestecă (`shuffleOptions`).
- Feedback: butonul se face verde sau roșu, se aude `sfx_correct` / `sfx_wrong`, iar dacă greșești se arată și răspunsul corect timp de o secundă.
- Cifrele (întrebări pe rundă, câte trebuie corecte, secunde) se citesc din `balance.json → catchFlow`.
La succes: `PlayerProgress.AddRewards(...)`, `GameEvents.ArtistCaught(artist)`, apoi ecranul de recompense (XP, monede x Hype).
Testează în `Test_CatchFlow.unity`, cu un buton. Nu ai nevoie de AR.

### C2. Progresia și salvarea
- `SaveSystem`: JSON în `Application.persistentDataPath`, cu salvare automată la fiecare schimbare.
- `PlayerProgress`: artiștii prinși, XP-ul, nivelul, monedele, Hype-ul, data ultimei activități și data ultimei postări TikTok.

### C3. Shelly
- Prefab UI: personajul în colț + balonul de dialog + animații din cod (sare, se clatină, apare și dispare).
- `Shelly.Say(id)` citește `dialogues.json`, alege expresia și o variantă aleatoare.
- Onboarding la prima pornire, cu tap pentru replica următoare.
- Ascultă `GameEvents`: captură, eșec, eveniment live, spot nou.
- Misiuni: „Prinde primul artist”, „Postează pe TikTok”, „Descoperă 3 spoturi”.

### C4. Colecția
- Grilă de carduri: cei prinși au portret, cei secreți neprinși apar ca siluetă + „?”.
- Tap pe card → portretul mare, data capturii și o insignă dacă a fost prins la evenimentul live.

### C5. Filtrul + share-ul
- `Filter.unity`, pornit de la ARCore **Augmented Faces**, cu camera frontală.
- Poză cu `ScreenCapture`, iar clipul scurt e opțional.
- **Native Share** (plugin gratuit) → meniul de share Android, cu textul `#BeachPleaseGO`.
- După share: Hype și XP, cel mult o dată pe zi.

### C6. Meniul principal
- Butoane: Vânătoare, Colecție, Drumul spre Litoral, Magazin, Clasament, Filtru, plus HUD-ul cu XP, monede și Hype.
- Panourile sunt **prefab-uri**, ca Romeo să le poată deschide din Hunt fără să schimbe scena.

### C7. Panoul de debug (ascuns, de exemplu 5 tap-uri pe logo)
Pornește captura fără AR · „+1 zi” (Hype-ul scade) · umple bara comunității · +1000 XP · resetează progresul.

### C8. Efectele de reveal
`Handheld.Vibrate` la răspuns greșit · tic-tac + bara roșie la ultimele 3 secunde · screen shake la ultimul răspuns corect · slow-mo + confetti la apariția numelui · sunetul de captură.

### F4. Dashboard organizator (fațadă)
Un singur ecran cu date fictive: capturi pe spot, share-uri TikTok, cel mai vânat artist, ora de vârf. Argumentul pentru juriu: festivalul și sponsorii primesc date despre fani (challenge-ul 03, Brand Partnerships).

---

> Pentru demo e ok, dar pentru o lansare publică ar trebui acordul artistului sau al festivalului pentru imagine și nume.
