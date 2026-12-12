# BeachPleaseGO – Tutorial de instalare pentru echipă

Ghid pas cu pas pentru tot ce trebuie instalat ca să lucrați la proiect și să rulați aplicația pe telefon.
**Toate toolurile de aici sunt gratuite.**

> Durata estimată: 1–2 ore (în mare parte așteptat după download-uri). Începeți cu pașii 1–2, care durează cel mai mult.

---

## Rezumat – ce trebuie instalat

| # | Tool | Cine are nevoie | Obligatoriu? |
|---|------|-----------------|--------------|
| 1 | Git + Git LFS | toți | ✅ |
| 2 | Unity Hub + **Unity 6000.3.25f1** + modulul Android | toți care scriu cod / fac build | ✅ |
| 3 | VS Code (sau Visual Studio 2022 Community) | cei care scriu cod | ✅ |
| 4 | Telefon Android cu ARCore + Google Play Services for AR | cel puțin 1–2 oameni | ✅ |
| 5 | Proiect Google Cloud cu ARCore API (pentru Cloud Anchors) | **o singură persoană** îl creează | ✅ |
| 6 | Tripo3D / Meshy + Mixamo + Blender (modele 3D) | cine se ocupă de modele | ✅ pentru modele |
| 7 | Krita sau Inkscape (desen Shelly, harta sălii) | cine se ocupă de grafică | opțional |
| 8 | scrcpy (oglindire telefon pe laptop) | cine prezintă | opțional |
| 9 | TikTok Effect House | dacă facem filtru real pe TikTok | opțional |

---

## 1. Git + Git LFS

Proiectul folosește **Git LFS** pentru fișiere mari (modele 3D, `.unitypackage` etc.). Fără LFS, modelele se descarcă stricate.

1. Descărcați **Git for Windows**: https://git-scm.com/download/win (include deja Git LFS).
2. La instalare lăsați opțiunile implicite.
3. Deschideți un terminal (Git Bash sau PowerShell) și rulați **o singură dată**:
   ```bash
   git lfs install
   ```
4. Clonați repo-ul:
   ```bash
   git clone <URL-ul repo-ului>
   ```
5. Verificare: `git lfs version` trebuie să afișeze o versiune.

---

## 2. Unity Hub + Unity 6000.3.25f1 cu modulul Android

> ⚠️ **Versiunea trebuie să fie exact `6000.3.25f1`.** Proiectul folosește AR Foundation 6.3, care cere Unity 6.3.
> Dacă deschideți proiectul cu altă versiune (ex. 6000.0.x sau 2022.x), Unity îl va „converti” și îl puteți strica pentru toată echipa. **Nu dați commit dacă ați deschis din greșeală cu altă versiune.**

### 2.1 Unity Hub
1. Descărcați **Unity Hub**: https://unity.com/download
2. Instalați-l și logați-vă cu un cont Unity (gratuit).
3. Când vă cere licență, alegeți **Unity Personal** (gratuită).

### 2.2 Unity Editor 6000.3.25f1
Aveți 3 variante (oricare merge):

**Varianta A – cea mai simplă: din proiect**
1. Unity Hub → **Projects** → **Add** → **Add project from disk** → selectați folderul `GOated`.
2. Hub va afișa un avertisment că versiunea `6000.3.25f1` lipsește → apăsați **Install Version 6000.3.25f1**.
3. Mergeți la pasul 2.3 (module).

**Varianta B – link direct**
- Lipiți în browser: `unityhub://6000.3.25f1/e1dba0a9aba4` → se deschide Hub-ul direct la instalare.

**Varianta C – din arhivă**
1. Unity Hub → **Installs** → **Install Editor** → tab-ul **Archive** → **download archive**.
2. Pe pagina care se deschide căutați **6000.3.25f1** și apăsați **Install** (se deschide Hub-ul).

### 2.3 Modulele de bifat (foarte important!)
În fereastra de instalare, la **Add modules**, bifați:

- ✅ **Android Build Support**
  - ✅ **OpenJDK**
  - ✅ **Android SDK & NDK Tools**
- (opțional) Microsoft Visual Studio Community – doar dacă vreți Visual Studio în loc de VS Code

Acceptați licențele Android și lăsați să se instaleze (câțiva GB).

> **Aveți deja 6000.3.25f1 instalat, dar fără Android?** Unity Hub → **Installs** → click pe ⚙️ de lângă versiune → **Add modules** → bifați cele de mai sus.

### 2.3b Internet lent? Copiați Unity de la un coleg în loc să-l descărcați
> **Ghidul complet, pas cu pas: [docs/TUTORIAL_STICK.md](docs/TUTORIAL_STICK.md).** Mai jos e doar rezumatul.

Unity Editor (inclusiv modulul Android, SDK, NDK și OpenJDK) stă într-un singur folder. Se poate copia de pe un PC pe altul:

1. **O singură persoană** îl descarcă, ideal pe cea mai rapidă conexiune (hotspot 4G/5G de pe telefon, cablu ethernet de la organizatori).
2. Pe PC-ul acela, copiați folderul întreg pe un stick USB sau SSD extern (minimum 16 GB liberi):
   `C:\Program Files\Unity\Hub\Editor\6000.3.25f1`
   (Arhivarea în `.zip` înainte face copierea mult mai rapidă: sunt foarte multe fișiere mici.)
3. Pe PC-ul colegului: instalați doar **Unity Hub** (~100 MB), apoi lipiți folderul **exact la aceeași cale**: `C:\Program Files\Unity\Hub\Editor\6000.3.25f1`.
4. Unity Hub → **Installs** → **Locate** (sau *Add → Locate existing installation*) → selectați `C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe`.
5. Verificare: lângă versiune în Hub trebuie să apară iconița Android.

**Ce să mai puneți pe stick** (ca să nu descărcați nimic de două ori):
| Ce | Unde e pe PC-ul care l-a descărcat deja | Unde îl puneți pe celălalt PC |
|---|---|---|
| Unity 6000.3.25f1 (cu Android) | `C:\Program Files\Unity\Hub\Editor\6000.3.25f1` | aceeași cale |
| Folderul `Library` al proiectului (după prima deschidere) | `<proiect>\Library` | în folderul proiectului clonat |
| Cache-ul Gradle (după primul build Android) | `C:\Users\<nume>\.gradle` | `C:\Users\<nume-coleg>\.gradle` |
| Kiturile de instalare: Unity Hub, VS Code, Git, Blender | folderul `Downloads` | le rulați de pe stick |

> ⚠️ **Nu formatați stick-ul.** Împărțiți arhiva în bucăți de 3,9 GB cu 7-Zip (*Split to volumes: 3900M*), ca să meargă și pe stick-uri FAT32. Detalii în [docs/TUTORIAL_STICK.md](docs/TUTORIAL_STICK.md).
> Pe stick trebuie ~16 GB liberi.

> Nu toată lumea are nevoie de Unity cu Android: doar cine face build pe telefon. Cine lucrează la modele 3D sau grafică nu are nevoie de Unity deloc.

### 2.4 Prima deschidere a proiectului
1. Unity Hub → **Projects** → deschideți `GOated` cu **6000.3.25f1**.
2. Prima deschidere durează **10–30 minute** (se generează folderul `Library/`). E normal.
3. Dacă apare o fereastră despre **External Dependency Manager / Android Resolver**, apăsați **Enable / Yes**.
4. Mergeți la **File → Build Profiles** → selectați **Android** → **Switch Platform** (dacă nu e deja activ).

---

## 3. Editor de cod

### Varianta recomandată: VS Code
1. Instalați **VS Code**: https://code.visualstudio.com/
2. În VS Code, la Extensions (`Ctrl+Shift+X`), instalați:
   - **Unity** (de la Microsoft) – instalează automat și **C# Dev Kit** + **.NET SDK**.
3. În Unity: **Edit → Preferences → External Tools → External Script Editor** → alegeți **Visual Studio Code**.
4. Apăsați **Regenerate project files**.
5. Verificare: dublu-click pe un script `.cs` în Unity → se deschide în VS Code cu autocomplete funcțional.

### Alternativă: Visual Studio 2022 Community
- https://visualstudio.microsoft.com/vs/community/ → la instalare bifați workload-ul **Game development with Unity**.

---

## 4. Telefonul Android

### 4.1 Verificați că telefonul suportă ARCore
- Lista oficială: https://developers.google.com/ar/devices
- Din Play Store instalați/actualizați **Google Play Services for AR**.

### 4.2 Activați Developer Mode și USB Debugging
1. **Setări → Despre telefon** → apăsați de **7 ori** pe **Build number / Număr versiune** (la Samsung: *Informații software*; la Xiaomi: *Versiune MIUI/HyperOS*).
2. **Setări → Sistem → Opțiuni dezvoltator** → activați **USB debugging / Depanare USB**.
3. (Xiaomi) activați și **Install via USB** și **USB debugging (Security settings)**.

### 4.3 Conectarea la PC
1. Conectați telefonul prin USB (cablu de date, nu doar de încărcare).
2. Pe telefon apare **„Allow USB debugging?”** → bifați *Always allow* → **Allow**.
3. Dacă Windows nu vede telefonul: instalați driverul USB al producătorului (ex. Samsung: *Samsung USB Driver for Mobile Phones*).

### 4.4 Primul build (test că totul merge)
1. În Unity: **File → Build Profiles → Android**.
2. La **Run Device** alegeți telefonul vostru (apăsați *Refresh* dacă nu apare).
3. **Build And Run** → alegeți un folder `Builds/` (e ignorat de git).
4. Primul build durează 5–15 minute. Aplicația pornește singură pe telefon.

---

## 5. Google Cloud – ARCore API (pentru scanarea sălii / Cloud Anchors)

> **Doar o persoană** creează proiectul și îi adaugă pe ceilalți. Nu ar trebui să ceară card pentru ARCore API; dacă vă cere, anunțați echipa înainte de a introduce date de plată.

### 5.1 Crearea proiectului și activarea API-ului
1. Intrați pe https://console.cloud.google.com/ cu un cont Google.
2. Sus, lângă logo → **Select a project → New Project** → nume: `BeachPleaseGO` → **Create**.
3. Meniu → **APIs & Services → Library** → căutați **ARCore API** → **Enable**.
4. Adăugați colegii: **IAM & Admin → IAM → Grant access** → emailul lor → rol **Editor**.

### 5.2 Ecranul de consimțământ OAuth (necesar o singură dată)
1. **APIs & Services → OAuth consent screen** (sau *Google Auth Platform → Branding*).
2. Tip: **External** → completați doar câmpurile obligatorii (nume aplicație, email de suport, email dezvoltator) → Save.

### 5.3 Autentificare „Keyless” – fiecare coleg care face build
Cloud Anchors cu durată de până la 365 de zile cer autentificare keyless. Google verifică aplicația după **package name + amprenta SHA-1** a cheii cu care e semnată. **Fiecare PC are altă cheie de debug**, deci fiecare coleg care face build își adaugă propria amprentă.

**a) Aflați-vă amprenta SHA-1** (PowerShell; înlocuiți calea dacă Unity e instalat în altă parte):
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -list -v -keystore "$env:USERPROFILE\.android\debug.keystore" -alias androiddebugkey -storepass android -keypass android
```
Copiați linia **SHA1: XX:XX:...**.

> Dacă fișierul `debug.keystore` nu există încă, faceți întâi un build din Unity (pasul 4.4) – se creează automat.

**b) Creați un OAuth client pentru amprenta voastră**
1. **APIs & Services → Credentials → Create credentials → OAuth client ID**.
2. Application type: **Android**.
3. Name: `Android - <numele vostru>`.
4. Package name: **același cu cel din Unity** (*Project Settings → Player → Android → Other Settings → Package Name*). Este **`com.goated.beachpleasego`**.
5. SHA-1: lipiți amprenta de la pasul a).
6. **Create**.

**c) În Unity** (se face o singură dată, intră în repo):
- **Edit → Project Settings → XR Plug-in Management → ARCore Extensions**:
  - **Android Authentication Strategy**: `Keyless`
  - **Cloud Anchors**: activat

> Nu puneți API key-uri sau parole de keystore în repo.

---

## 6. Modele 3D pentru artiști (Travis Scott și următorii)

Flux: **poză → model 3D (AI) → rig + animații (Mixamo) → Unity**.

### 6.1 Generare model din poză (alegeți unul)
| Tool | Link | Note |
|------|------|------|
| **Tripo3D** | https://www.tripo3d.ai/ | Plan gratuit cu credite lunare; export GLB/FBX; are opțiune de T-pose/rigging |
| **Meshy** | https://www.meshy.ai/ | Plan gratuit cu credite lunare; Image to 3D |
| **Hunyuan3D** (Tencent) | caută „Hunyuan3D” pe https://huggingface.co/spaces | Demo gratuit în browser, fără cont |

Sfaturi:
- Folosiți o poză **full body, din față, pe fundal simplu**, cu brațele ușor depărtate de corp (T-pose / A-pose) – altfel rigging-ul iese prost.
- Preferați un **stil stilizat/cartoon** – arată mai bine în AR și evită probleme de imagine.
- Țintă: **sub ~30.000 triunghiuri**, texturi max **2048×2048**.
- Pe planurile gratuite modelele pot fi publice / cu licență CC BY – ok pentru hackathon.

### 6.2 Blender (curățare / conversie)
1. Instalați **Blender**: https://www.blender.org/download/
2. Dacă modelul e `.glb` și Mixamo nu îl acceptă: **File → Import → glTF 2.0** → **File → Export → FBX**.
3. Tot aici puteți reduce poligoanele: modificatorul **Decimate**.

### 6.3 Mixamo (rig + animații, gratuit)
1. https://www.mixamo.com/ → logare cu un cont Adobe gratuit.
2. **Upload Character** → încărcați FBX/OBJ → plasați markerii (bărbie, încheieturi, coate, genunchi, zona inghinală) → Next.
3. Alegeți animații: *Idle*, *Hip Hop Dancing*, *Waving*, *Victory* etc.
4. **Download** → Format: **FBX for Unity (.fbx)** → *With Skin* pentru prima animație, *Without Skin* pentru restul.

### 6.4 Import în Unity
1. Puneți fișierele în `Assets/Artists/<NumeArtist>/`.
2. Selectați FBX-ul → Inspector → tab **Rig** → **Animation Type: Humanoid** → Apply.
3. Fișierele `.fbx` merg automat prin Git LFS.

---

## 7. Grafică 2D – Shelly (mascota) și harta sălii (opțional)

- **Krita** (desen): https://krita.org/
- **Inkscape** (vectorial): https://inkscape.org/

Pentru **Shelly** avem nevoie de 3–5 imagini **PNG cu fundal transparent**, aceeași dimensiune (ex. 1024×1024):
`shelly_normal.png`, `shelly_happy.png`, `shelly_sad.png`, `shelly_surprised.png`, `shelly_pointing.png`
→ puneți-le în `Assets/Shelly/Sprites/`.

Pentru **harta sălii**: o schiță de sus a sălii de la Romexpo (pereți, stâlpi, intrări, mese) ca PNG, plus pozițiile aproximative ale spoturilor unde vor apărea artiștii → `Assets/Map/`.

---

## 8. scrcpy – telefonul pe ecranul laptopului (opțional, util la pitch)

1. Descărcați ultima versiune pentru Windows: https://github.com/Genymobile/scrcpy/releases (`scrcpy-win64-vX.X.zip`).
2. Dezarhivați, conectați telefonul cu USB debugging activ.
3. Rulați `scrcpy.exe` → ecranul telefonului apare pe laptop (îl puteți proiecta la prezentare).

---

## 9. TikTok Effect House (opțional)

Doar dacă vrem și un filtru AR publicat direct pe TikTok (pe lângă filtrul din aplicație):
- https://effecthouse.tiktok.com/ → Download → logare cu contul TikTok.
- Publicarea unui efect trece printr-o aprobare de la TikTok, deci pentru demo ne bazăm pe filtrul din aplicație.

---

## Reguli de lucru în echipă (Unity + Git)

- **Faceți `git pull` înainte să deschideți Unity.** Închideți Unity înainte de pull-uri mari.
- **O singură persoană editează o scenă la un moment dat** (scenele Unity fac conflicte greu de rezolvat). Anunțați pe grup: „lucrez pe scena Hunt”.
- Nu dați commit la `Library/`, `Temp/`, `Logs/`, `Builds/`, `UserSettings/` (sunt deja în `.gitignore`).
- Commit-uri mici și dese; lucrați pe branch-uri și faceți merge prin Pull Request.

---

## Checklist final ✅

- [ ] `git lfs version` funcționează și repo-ul e clonat
- [ ] Unity **6000.3.25f1** instalat cu **Android Build Support + OpenJDK + SDK & NDK**
- [ ] Proiectul se deschide fără erori roșii în Console
- [ ] Platforma activă e **Android**
- [ ] Scripturile se deschid în VS Code cu autocomplete
- [ ] Telefonul apare la **Run Device** și **Build And Run** pornește aplicația
- [ ] Proiectul Google Cloud are **ARCore API** activat și voi sunteți adăugați în el
- [ ] Ați creat OAuth client Android cu **SHA-1-ul vostru**
- [ ] (cine face modele) cont Tripo3D/Meshy + Mixamo + Blender instalat

Dacă ceva nu merge, trimiteți pe grup o captură de ecran cu eroarea din **Console** (Unity) sau din terminal.
