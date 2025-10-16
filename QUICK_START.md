# SRO PK2 Viewer - Ghid Rapid de Utilizare

## 🚀 Cum să folosești aplicația:

### 1. **Deschide Aplicația**
- Rulează `SRO.PK2Viewer.exe` din folderul `bin\Debug\net48\`
- SAU dă dublu-click pe `run.bat`

### 2. **Încarcă un fișier PK2**
- Apasă `Ctrl+O` sau mergi la `File` → `Open PK2 File...`
- Navighează la folderul Silkroad (de obicei `C:\Program Files (x86)\Silkroad`)
- Selectează un fișier `.pk2` (ex: `Media.pk2`, `Map.pk2`)

### 3. **Navighează prin fișiere**
- În panoul din stânga vezi structura de foldere și fișiere
- Folderele au iconița 📁
- Fișierele au iconița 📄
- Dă click pe foldere pentru a le deschide/închide

### 4. **Vezi conținutul fișierelor**
- Dă click pe orice fișier din panoul din stânga
- În panoul din dreapta vei vedea:
  - **Text View**: Conținutul ca text (dacă e posibil)
  - **Hex View**: Conținutul în format hex
  - **Binary View**: Conținutul în format binar

### 5. **Extrage fișiere**
- Selectează un fișier din panoul din stânga
- Apasă butonul `Save As...`
- Alege unde să salvezi fișierul

## ⚠️ **Probleme comune și soluții:**

### Aplicația se blochează când selectez un fișier mare
- **Soluție**: Aplicația are limitări pentru fișiere foarte mari (>50MB)
- Pentru fișiere mari, folosește `Save As...` pentru a le extrage

### Nu văd conținutul unui fișier
- **Cauză**: Fișierul poate fi binar sau comprimat
- **Soluție**: Încearcă tab-urile `Hex View` sau `Binary View`

### Aplicația nu pornește
- **Soluție**: Rulează ca Administrator
- Verifică că ai .NET Framework 4.8 instalat

## 🎯 **Scurtături tastatură:**
- `Ctrl+O`: Deschide fișier PK2
- `F5`: Reîncarcă fișierul curent
- `Alt+F4`: Închide aplicația

## 📁 **Tipuri de fișiere suportate:**
- **Text**: .txt, .xml, .ini, .cfg
- **Imagini**: .dds, .tga, .bmp, .jpg, .png
- **Audio**: .wav, .mp3, .ogg
- **Date**: .dat, .bin, .pak
- **Și multe altele!**

## 🔧 **Dacă ai probleme:**
1. Verifică fișierul `SRO.PK2Viewer.log` pentru erori
2. Încearcă cu un alt fișier PK2
3. Rulează aplicația ca Administrator
4. Verifică că fișierul PK2 nu e corupt

**Succes!** 🎉
