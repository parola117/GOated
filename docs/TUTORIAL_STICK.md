# Tutorial – Unity de pe stick (fără să-l descărcați din nou)

Unity 6000.3.25f1 cu modulul Android are ~15 GB. Vlad l-a descărcat deja, iar voi îl copiați de pe stick în loc să-l descărcați. Durează ~20–40 de minute în loc de câteva ore.

- **Partea A** e pentru cine pregătește stick-ul (Vlad).
- **Partea B** e pentru cine îl primește (colegii).

---

## Partea A – Pregătirea stick-ului (Vlad)

### A1. Stick-ul
- Minimum **32 GB** liberi.
- **Nu formatăm stick-ul.** Datele existente rămân pe el, iar noi doar adăugăm un folder pe care îl ștergem după transfer.
- Află ce sistem de fișiere are: Explorer → click dreapta pe stick → **Properties** → **File system**.
  - **exFAT / NTFS:** poți face o singură arhivă mare.
  - **FAT32:** nu acceptă fișiere mai mari de 4 GB, așa că **împarți arhiva în bucăți de 3,9 GB** (vezi A4, setarea *Split to volumes*). Pentru siguranță, poți folosi împărțirea oricum, indiferent de sistemul de fișiere.
- Spațiu liber necesar: **~16 GB** cu arhivarea „Store”. Dacă stick-ul are mai puțin, folosește compresia **Fast**: arhiva iese de ~2 ori mai mică, dar durează mai mult.

### A2. (Recomandat) Deschide proiectul o dată înainte de copiere
Așa se descarcă pachetele proiectului (ARCore Extensions, AR Foundation etc.) și se generează folderul `Library`, pe care îl puteți copia și voi.
1. Unity Hub → Projects → Add → **Add project from disk** → folderul `GOated`.
2. Deschide-l cu **6000.3.25f1** și așteaptă să se termine importul (10–30 min).
3. **File → Build Profiles → Android → Switch Platform**.
4. Închide Unity.

### A3. Instalează 7-Zip (gratuit), pentru arhivare rapidă
- https://www.7-zip.org/ → versiunea 64-bit pentru Windows.
- Unity are zeci de mii de fișiere mici. Copiate direct pe stick, merg foarte încet. O singură arhivă se copiază mult mai repede.

### A4. Ce pui pe stick
Creează pe stick un folder `BeachPleaseGO_Setup` cu:

| # | Ce | De unde | Cum |
|---|----|---------|-----|
| 1 | `Unity_6000.3.25f1.7z.001`, `.002`, … | `C:\Program Files\Unity\Hub\Editor\6000.3.25f1` | click dreapta pe folderul `6000.3.25f1` → **7-Zip → Add to archive…** → Archive: **direct pe stick**, în `BeachPleaseGO_Setup\` → Archive format: **7z** → Compression level: **Store** (sau **Fast** dacă e puțin loc) → **Split to volumes, bytes**: scrie `3900M` → OK |
| 2 | `Kituri/` (kiturile de instalare) | descărcate din `Downloads` sau de pe site-uri | `UnityHubSetup.exe`, kitul Git for Windows, kitul VS Code, kitul 7-Zip (+ Blender pentru cine face modelele) |
| 3 | `Library.7z.001`, … (opțional, după A2) | `GOated\Library` | la fel ca la #1 |
| 4 | `gradle.7z.001`, … (opțional, doar după primul build Android) | `C:\Users\<numele tău>\.gradle` | la fel ca la #1 |
| 5 | `GOated.7z` (opțional, întreg proiectul) | `GOated` | doar dacă cineva nu are internet nici pentru `git clone` (~100 MB) |

> Scrie arhiva **direct pe stick**, nu întâi pe `C:`. Pe PC-ul lui Vlad, `C:` are puțin spațiu liber.
> Arhiva trebuie să conțină **folderul `6000.3.25f1`**, cu `Editor\Unity.exe` înăuntru. Verifică deschizând `.001` în 7-Zip.
> Toate bucățile (`.001`, `.002`, …) trebuie să stea **în același folder**. Dacă lipsește una, arhiva nu se poate dezarhiva.

### A4b. După ce toți colegii au copiat
Șterge folderul `BeachPleaseGO_Setup` de pe stick, ca să rămână doar datele inițiale.

### A5. Scoaterea stick-ului
Click dreapta pe stick → **Eject**. Așteaptă mesajul „Safe to remove”, altfel arhiva se poate corupe.

---

## Partea B – Instalarea de pe stick (colegii)

### B1. Instalezi programele mici
Din `BeachPleaseGO_Setup\Kituri\` rulezi, în ordine:
1. **7-Zip**
2. **Unity Hub**: la final te loghezi cu contul Unity și alegi licența **Personal** (gratuită).
3. **Git for Windows**: opțiunile implicite. Apoi, într-un terminal: `git lfs install`.
4. **VS Code**

### B2. Dezarhivezi Unity
1. Copiază întâi **toate bucățile** `Unity_6000.3.25f1.7z.001`, `.002`, … de pe stick, în același folder pe PC (de exemplu pe Desktop). Dezarhivarea direct de pe stick e lentă. Ai nevoie de ~35 GB liberi pe `C:` (arhiva + Unity dezarhivat). Ștergi arhiva după.
2. Click dreapta pe **`.001`** (doar pe el; 7-Zip le ia automat și pe celelalte) → **7-Zip → Extract files…** → *Extract to*: `C:\Program Files\Unity\Hub\Editor\`
   - Dacă folderul `Editor` nu există, creează-l. Windows îți va cere drepturi de administrator, iar tu apeși **Continue**.
3. **Verifică calea.** Trebuie să existe exact:
   ```
   C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe
   ```
   Dacă ai ajuns la `...\6000.3.25f1\6000.3.25f1\Editor\Unity.exe` (un folder în plus), mută folderul cu un nivel mai sus.

### B3. Adaugi Unity în Unity Hub
1. Unity Hub → **Installs** → **Locate** (în unele versiuni: *Add* → *Locate existing installation*).
2. Selectezi `C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe`.
3. Verificare: în lista Installs apare **6000.3.25f1**, cu iconița **Android** lângă.

### B4. Iei proiectul
```bash
git clone https://github.com/parola117/GOated.git
cd GOated
git checkout <branch-ul tău>
```
(Sau dezarhivezi `GOated.7z` de pe stick, dacă nu ai internet.)

**Opțional, ca să sari peste importul de 10–30 de minute:** dezarhivează `Library.7z` în folderul proiectului, astfel încât să existe `GOated\Library\`.

### B5. Prima deschidere
1. Unity Hub → **Projects** → **Add** → **Add project from disk** → folderul `GOated`.
2. Verifică să fie selectată versiunea **6000.3.25f1**, apoi deschide-l.
3. În Unity: **Edit → Preferences → External Tools**. La **Android**, bifele *JDK / SDK / NDK installed with Unity (recommended)* trebuie să fie **bifate** și să nu apară avertismente galbene.
4. **File → Build Profiles → Android** → dacă nu e deja activ, **Switch Platform**.

### B6. (Opțional) Gradle
Dacă ai primit `gradle.7z`, dezarhivează-l în `C:\Users\<numele tău>\` astfel încât să existe `C:\Users\<numele tău>\.gradle\`. Primul build Android va descărca mult mai puțin.

### B7. Mai departe
Continuați cu [TUTORIAL_INSTALARE.md](../TUTORIAL_INSTALARE.md) de la **secțiunea 3** (VS Code), apoi telefonul (4) și SHA-1-ul (5.3). SHA-1-ul îl trimiteți lui Vlad, care creează clientul OAuth în Google Cloud.

---

## Probleme frecvente

| Problemă | Soluție |
|---|---|
| Copierea pe stick se oprește la 4 GB („file too large”) | Stick-ul e FAT32 → refaceți arhiva cu **Split to volumes: `3900M`** (A4) |
| „Unexpected end of archive” / „Missing volume” la dezarhivare | Lipsește una dintre bucățile `.00X` sau e copiată incomplet → copiați din nou toate bucățile |
| Unity Hub nu vede versiunea | Ați selectat alt fișier decât `Editor\Unity.exe`, sau calea are un folder în plus (B2.3) |
| Lângă versiune nu apare iconița Android | Lipsește `Editor\Data\PlaybackEngines\AndroidPlayer` → arhiva a fost făcută incomplet, refaceți-o |
| Eroare `VCRUNTIME140.dll` / `MSVCP140.dll` lipsă la pornire | Instalați **Microsoft Visual C++ Redistributable (x64)** de pe site-ul Microsoft (gratuit, ~25 MB) |
| Avertisment galben la Android SDK/NDK în Preferences | Bifați „installed with Unity” la JDK, SDK și NDK. Dacă tot apare, verificați că folderele `SDK`, `NDK`, `OpenJDK` există în `...\PlaybackEngines\AndroidPlayer\` |
| Unity cere „upgrade project” | Ați deschis cu altă versiune! Închideți **fără să salvați** și deschideți cu 6000.3.25f1 |
| Proiectul are erori roșii după ce ați copiat `Library` | Închideți Unity, ștergeți folderul `Library` din proiect, redeschideți (se regenerează) |
