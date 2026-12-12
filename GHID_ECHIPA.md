# Ghid pentru echipă: build, scanarea sălii și flow-ul aplicației

Ce găsești aici:
1. Cum aduci proiectul la zi și cum faci build pe telefon (cu toate setările).
2. Cum scanezi sala în modul **Admin**, ca Travis Scott să apară pe scenă.
3. Cum funcționează aplicația acum.
4. Probleme cunoscute și rezolvările lor.
5. Direcțiile de continuare.

> Regulile comune (cine ce face, foldere, `ArtistData`, API-ul dintre bucăți) sunt în **[CONTRACT.md](CONTRACT.md)**.
> Instalarea Unity de la zero: **[TUTORIAL_INSTALARE.md](TUTORIAL_INSTALARE.md)** și **[docs/TUTORIAL_STICK.md](docs/TUTORIAL_STICK.md)**.

---

## 0. Ce merge acum

- Aplicația pornește pe Android și are un meniu temporar: **Vânătoare**, **Admin: scanează scena**, **Reset progres** și **Uită anchor-ele**.
- **Admin:** scanezi scena din sală și o salvezi în Google Cloud (Cloud Anchor).
- **Vânătoare:** telefonul recunoaște scena și **Travis Scott (model 3D animat) apare singur pe scenă**. Plan de rezervă: plasarea manuală cu o țintă portocalie.
- Atingi Travis și pornește captura. Momentan e un **stub**: artistul e prins instant. Quiz-ul e următorul pas (secțiunea 5).

---

## 1. Aduci proiectul la zi

```bash
git fetch
git checkout <branch-ul tău>
git merge origin/main
```

Branch-urile sunt `Vlad` (AR) și `feature/gameplay-ui` (gameplay/UI). Dacă lucrul lui Vlad nu e încă în `main`, aduci și `origin/Vlad`.

**Prima deschidere după pull** durează câteva minute: Unity importă pachetele noi, inclusiv **glTFast**, pentru modelul `.glb`.

> ⚠️ Deschide proiectul **doar cu Unity 6000.3.25f1**. Altă versiune strică proiectul pentru toată echipa.

---

## 2. Setări o singură dată (pe fiecare laptop)

### 2.1 Platforma Android
**File → Build Profiles → Android → Switch Platform** (dacă nu e deja activ).

### 2.2 Player Settings, pentru build-uri rapide
**Edit → Project Settings → Player → fila Android (iconița robot) → Other Settings:**

| Setare | Valoare | De ce |
|---|---|---|
| **Package Name** | `com.goated.beachpleasego` | **Nu-l schimba.** E legat de Google Cloud |
| **Target Architectures** | doar **ARM64** (debifează **ARMv7**) | toate telefoanele noastre sunt pe 64 de biți; compilarea durează la jumătate |
| **IL2CPP Code Generation** | **Faster (smaller) builds** | mai puțin cod C++ de compilat |
| **C++ Compiler Configuration** | **Debug** pentru teste · **Release** pentru demo-ul final | Debug compilează mult mai repede |

Setările se salvează în `ProjectSettings`. Dacă le-a făcut deja cineva și le-a trimis pe git, le ai și tu.

### 2.3 Dezactivezi Jetifier (oprește o eroare roșie inutilă)
**Assets → External Dependency Manager → Android Resolver → Settings** → debifează **Use Jetifier** → **OK**.

### 2.4 Meniul `BeachPleaseGO` din bara de sus a Unity
| Opțiune | Când o rulezi |
|---|---|
| **1. Configurează ARCore (Keyless + Cloud Anchors)** | O dată, dacă nu e deja setat. Verificare: *Project Settings → XR Plug-in Management → ARCore Extensions* → *Android Authentication Strategy: Keyless* și *Cloud Anchors* bifat |
| **2. Creează scenele (MainMenu, Hunt, AdminScan)** | **Doar dacă scenele lipsesc.** Le recreează de la zero și pierzi tot ce ai modificat de mână în ele |
| **3. Creează fișa lui Travis Scott** | Dacă lipsește `Assets/_Project/Artists/TravisScott/Resources/Artists/TravisScott.asset` sau modelul nu apare |

### 2.5 Clientul OAuth (fără el, scanarea dă „Neautorizat”)
Google acceptă doar aplicațiile semnate de laptopurile înregistrate în proiectul Google Cloud `BeachPleaseGO`.

**Varianta simplă:** build-urile pentru telefon le face **Vlad**, care are deja clientul creat. Restul echipei folosește APK-ul primit de la el.

**Dacă vrei să faci build de pe laptopul tău:**
1. Faci un prim build (secțiunea 3), ca să apară fișierul `debug.keystore`.
2. Rulezi în PowerShell:
   ```powershell
   & "C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -list -v -keystore "$env:USERPROFILE\.android\debug.keystore" -alias androiddebugkey -storepass android -keypass android
   ```
3. Îi trimiți lui Vlad linia **SHA1: …**. El creează în Google Cloud (*Google Auth Platform → Clients → Create client → Android*) un client cu package `com.goated.beachpleasego` și SHA-1-ul tău.
4. Aștepți câteva minute până se activează.

---

## 3. Build și instalarea pe telefon

### 3.1 Build
1. **File → Build Profiles → Android.**
2. În **Scene List** trebuie bifate **doar**, în ordinea asta:
   1. `Assets/_Project/Scenes/MainMenu`
   2. `Assets/_Project/Scenes/Hunt`
   3. `Assets/_Project/Scenes/AdminScan`

   Scenele vechi din laborator (L1–L4) rămân debifate.
3. Apeși **Build** și alegi folderul `Builds` din proiect (e ignorat de git). Rezultatul e un fișier `.apk`.

**Cât durează:**
- **Primul** build pe un laptop: 15–40 de minute, pentru că Gradle descarcă bibliotecile Android. Nu-l opri; dacă îl oprești, o ia de la capăt.
- Build-urile următoare: câteva minute.

### 3.2 Copierea și instalarea pe telefon
**Varianta A, fără setări pe telefon:**
1. Conectezi telefonul la laptop prin USB. Pe telefon, din notificarea USB, alegi **Transfer fișiere**.
2. Copiezi `.apk`-ul din `Builds` în folderul **Download** al telefonului. Merge și prin Google Drive sau WhatsApp „către mine”.
3. Pe telefon: **Fișierele mele / Files → Download** → atingi `.apk`-ul.
4. Dacă îți cere permisiunea **„Instalare aplicații necunoscute”**, o accepți pentru aplicația de fișiere.
5. Dacă apare **Play Protect**: **Mai multe detalii → Instalează oricum**.
6. La o versiune nouă instalezi peste cea veche. Progresul și anchor-ele salvate local rămân.

**Varianta B, Build And Run direct prin cablu:**
1. Pe telefon activezi **Opțiuni dezvoltator**: *Setări → Despre telefon → Informații software → apeși de 7 ori pe Număr versiune*.
2. Activezi **Depanare USB**.
3. **Samsung:** *Setări → Securitate și confidențialitate → Blocare automată (Auto Blocker)* → **dezactivat**.
4. Conectezi telefonul și accepți „Permiteți depanarea USB”.
5. În Build Profiles: **Run Device → Refresh** → alegi telefonul → **Build And Run**.

### 3.3 Ce trebuie să aibă telefonul
- Să fie pe lista ARCore: https://developers.google.com/ar/devices
- **Google Play Services for AR**, instalat și actualizat din Play Store.
- **Internet** (Wi-Fi sau hotspot), necesar pentru Cloud Anchors.

---

## 4. Flow-ul aplicației și scanarea în modul Admin

### 4.1 Meniul principal
| Buton | Ce face |
|---|---|
| **Vânătoare** | modul de joc (scena `Hunt`) |
| **Admin: scanează scena** | modul organizatorului: salvezi locul unde apare artistul (scena `AdminScan`) |
| **Reset progres** | șterge artiștii prinși, XP-ul și monedele (pentru teste) |
| **Uită anchor-ele** | șterge anchor-ele salvate **pe acest telefon** și revine la cele din aplicație (`spawnpoints.json`) |

### 4.2 Scanarea scenei (Admin)
Se face **o singură dată**, ideal **în dimineața demo-ului**, cu lumina de la demo.

**Pregătire:**
- Lumina aprinsă și constantă: fără lumini care se mișcă, strobe sau ceață.
- Sala are pereți și podea negre, deci ARCore găsește puține detalii. Pune pe marginea scenei **câteva obiecte cu detalii**: bandă colorată, foi printate, o cutie, un rucsac. **Lasă-le acolo până la demo.**
- Șterge lentila camerei.

**Pașii:**
1. **Admin: scanează scena.** Planurile **galbene** pe care le vezi sunt suprafețele detectate. Apar **doar în Admin**, jucătorul nu le vede.
2. Stai **unde va sta publicul / juriul**, la 2–3 m de scenă. Miști telefonul încet stânga-dreapta până apar planurile galbene pe scenă.
3. **Atingi podeaua scenei** acolo unde vrei artistul. Apare Travis (sau capsula portocalie, dacă nu există model).
4. **Mergi încet într-un arc** (o jumătate de cerc, la 1–3 m), cu artistul mereu în cadru, 30–60 de secunde. **Contează să te deplasezi**, nu doar să rotești telefonul.
5. Urmărești **„Calitate hartă”** sus: *INSUFICIENTĂ → SUFICIENTĂ → BUNĂ*.
6. Apeși **HOST** când e *SUFICIENTĂ* sau *BUNĂ*. Dacă nu urcă peste *INSUFICIENTĂ*, apeși **HOST de două ori în 5 secunde** ca să încerci oricum.
7. Ții telefonul spre scenă până apare **„Salvat!”**. **Anchor ID**-ul (de forma `ua-…`) apare pe ecran și e copiat în clipboard.
8. Apeși **Testează**: te duce în Vânătoare, unde Travis trebuie să apară singur pe scenă.

**Butoanele din Admin:**
| Buton | Ce face |
|---|---|
| **Spot: Scena** | alege spotul pe care îl salvezi (din `spawnpoints.json`); acum e unul singur |
| **Resetează** | șterge artistul plasat, ca să-l pui din nou |
| **HOST** | salvează locul în Google Cloud și primește Anchor ID-ul |
| **Testează** | deschide Vânătoarea, ca să verifici recunoașterea |
| **Meniu** | înapoi la meniu |

### 4.3 Anchor-ul pe toate telefoanele
Telefonul care a scanat ține ID-ul salvat local. Ca să-l aibă **toate** telefoanele:
1. Pui ID-ul în **`Assets/_Project/Resources/spawnpoints.json`**, la `"cloudAnchorId"`.
2. Commit + push, apoi un build nou.

Anchor-ul actual: `ua-5f4fa5d0a1b8cac11a43ea882bb028ea` (scena din sala de la Romexpo). Rămâne valabil 365 de zile.

Un spot nou (alt artist, alt loc) se adaugă ca un obiect nou în lista `spots` din `spawnpoints.json`, cu `spotId`, `displayName`, `artistId` și `artistName`, apoi se scanează din Admin cu butonul **Spot**.

### 4.4 Vânătoarea (modul jucătorului)
1. **Vânătoare** → îndrepți camera spre scenă din zona publicului și miști telefonul încet câteva secunde.
2. Google recunoaște locul și **Travis apare singur** acolo unde a fost pus la scanare.
3. **Plan de rezervă:** dacă după **20 de secunde** nu l-a găsit (sau apeși **Plasează manual**), apare o **țintă portocalie** în centrul ecranului, pe podea. Îndrepți ținta spre scenă și **atingi ecranul**: Travis apare acolo. O nouă atingere îl mută.
4. **Atingi Travis** și pornește captura (acum: prins instant, apoi un mic „salt” de bucurie).
5. **În fața mea** (doar pentru teste): pune artistul la 2,5 m în fața ta, fără scenă.

Textul de sus arată starea AR-ului, ce spune Shelly și, cu roșu, erorile cu explicația lor.

---

## 5. Probleme cunoscute

| Simptom | Cauză | Rezolvare |
|---|---|---|
| **„Neautorizat”** la HOST sau în Vânătoare | APK făcut pe un laptop fără client OAuth, sau ARCore API dezactivat | secțiunea 2.5; sau folosiți APK-ul lui Vlad |
| `UnityEditor.iOS does not exist` la deschidere | bug în ARCore Extensions | **deja rezolvat**: pachetul e copiat și reparat în `Packages/com.google.ar.core.arfoundation.extensions`. Nu-l șterge |
| `Duplicate class kotlin…` la build | conflict de versiuni Kotlin | **deja rezolvat** în `Assets/Plugins/Android/mainTemplate.gradle`. Nu șterge liniile marcate `BeachPleaseGO` |
| „Neautorizat” chiar cu SHA-1-ul corect | lipsea biblioteca `play-services-auth-base` | **deja rezolvat** în `mainTemplate.gradle` |
| Build-ul eșuează cu `Read timed out` / `Could not download` | internet lent sau întrerupt | dai din nou **Build**; ce s-a descărcat deja rămâne |
| Build de 30+ minute | primul build sau ARMv7 bifat | secțiunea 2.2; primul build e lung doar o dată |
| Calitatea hărții rămâne *INSUFICIENTĂ* | sala neagră, lumină slabă, telefonul doar rotit | secțiunea 4.2: arc în jurul artistului, obiecte cu detalii pe scenă |
| Travis nu apare în Vânătoare | altă lumină sau alt unghi decât la scanare | încerci din mai multe poziții din fața scenei; altfel plasarea manuală; la nevoie refaci scanarea |
| Travis apare cu spatele | orientarea modelului | în fișa `TravisScott.asset`: **Model Yaw Offset = 180** |
| Modelul e roz | materiale glTFast neimportate | selectezi `travis_scott.glb` → click dreapta → **Reimport** |

---

## 6. Unde e codul (pe scurt)

| Ce | Unde | Cine |
|---|---|---|
| Contractul comun: `ArtistData`, `GameEvents`, `CatchFlow`, `Shelly`, `SaveSystem` | `Assets/_Project/Scripts/Core/` | comun |
| Cloud Anchors, Admin, spoturi | `Assets/_Project/Scripts/AR/` | Vlad |
| Vânătoarea, artistul în AR (`ArtistView`), meniul temporar | `Assets/_Project/Scripts/Hunt/` | Vlad |
| Progresul jucătorului (stub) | `Assets/_Project/Scripts/Progression/PlayerProgress.cs` | Coleg |
| Meniul `BeachPleaseGO` (configurare, scene, fișa lui Travis) | `Assets/_Project/Editor/BeachPleaseGoSetup.cs` | Vlad |
| Modelul lui Travis + fișa | `Assets/_Project/Artists/TravisScott/` | Bianca / Coleg |
| Spoturile + Anchor ID-urile | `Assets/_Project/Resources/spawnpoints.json` | Vlad |

---

## 7. Direcții de continuare

### 7.1 Flow-ul de captură: siluetă → quiz → reveal (următorul pas)

**Starea „blocat” (înainte de captură)**
- Travis apare pe scenă **netexturat: complet negru, unlit**, ca o siluetă. **Fără animație** (stă nemișcat) și cu **„???”** în loc de nume.
- În fișă, Travis trece pe `isSecret = true`.
- *Implementare (Vlad, `ArtistView`):*
  - păstrezi materialele originale ale modelului;
  - cât timp `PlayerProgress.IsCaught(id)` e fals, pui pe toate `Renderer`-ele un material comun *URP/Unlit* negru și oprești animația;
  - `Refresh()` e deja apelat după captură.

**Quiz-ul (la atingerea lui Travis)**
- Atingerea apelează deja `CatchFlow.Begin(artist, onFinished)`.
- Colegul face un **overlay pe Canvas**, în aceeași scenă (o scenă nouă ar reseta AR-ul): **întrebări cu variante multiple (multiple choice) despre artist**.
- Overlay-ul se înregistrează la pornire cu `CatchFlow.Handler = (artist, onFinished) => { … }`.
- **Întrebările le scrie echipa de gameplay**, într-un JSON căutat după `artist.id`. Fișierul trebuie să stea într-un folder `Resources/` ca să intre în build (vezi CONTRACT.md).
- Toate răspunsurile corecte:
  - `PlayerProgress.MarkCaught(id)` + `AddRewards(...)`
  - `GameEvents.RaiseArtistCaught(artist)`
  - `onFinished(true)`
- Un răspuns greșit înseamnă `onFinished(false)`. Jucătorul poate reîncerca (de decis: imediat sau după un timp).

**Deblocarea (reveal)**
- După `onFinished(true)`, Travis:
  1. **se texturează**: revin materialele originale;
  2. **se animă**: pornește animația (idle, apoi una de dans dacă o adăugăm din Mixamo);
  3. **cântă**: un clip audio la deblocare, de exemplu un fragment din „FE!N”, cu un `AudioSource` 3D pe artist, ca sunetul să vină de pe scenă;
  4. confetti și Shelly „L-ai prins!”, plus numele în loc de „???”.
- *Implementare:* un câmp nou `unlockSound` (`AudioClip`) în `ArtistData`, adăugat de comun acord în CONTRACT.md, și redarea lui în `ArtistView` când se deblochează.
- Progresul se salvează pe telefon: la redeschidere, Travis apare direct deblocat. Pentru demo: **Reset progres**.
- ⚠️ „FE!N” are drepturi de autor. Pentru demo-ul de la hackathon folosim **un fragment scurt**. Pentru o lansare publică ar trebui licențiat de la artist sau casa de discuri.

**Împărțirea muncii propusă**
| Cine | Ce |
|---|---|
| **Vlad** | starea neagră/blocată + reveal-ul (materiale, animație, sunet) în `ArtistView` |
| **Coleg** | overlay-ul quiz pe Canvas + `CatchFlow.Handler` + recompensele |
| **Echipa de gameplay** | întrebările despre Travis (multiple choice, cu varianta corectă) |
| **Bianca** | fragmentul audio, eventual o animație de dans (Mixamo) |

### 7.2 Mai departe
- **Shelly** (UI 2D cu replici): ascultă `Shelly.LineRequested` / `TextRequested` și `GameEvents`.
- **Colecția** (autografe), **Beach Road**, **magazinul**, **leaderboard-ul** simulat.
- **Filtrul + share pe TikTok** (`#BeachPleaseGO`).
- **Mai mulți artiști:** fișă `ArtistData` nouă + spot nou în `spawnpoints.json` + scanare din Admin.
- **Harta sălii** și **evenimentele live**.
- **Pregătirea demo-ului:**
  - refaci scanarea în dimineața demo-ului;
  - faci build cu **C++ Compiler Configuration = Release**;
  - testezi plasarea manuală ca plan de rezervă;
  - folosești `scrcpy` ca să proiectezi telefonul.
