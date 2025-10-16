# SRO PK2 Viewer

A modern WPF application for viewing and extracting PK2 files from Silkroad Online.

## 🚀 Quick Start

### Prerequisites
- Windows 10 or newer
- .NET Framework 4.8
- **SRO.PK2API.dll** (required - see installation below)

### Installation

1. **Download the application:**
   - Clone this repository: `git clone https://github.com/vasilealfredbrad/SRO.PK2Viewer-Standalone.git`
   - Or download the latest release from [Releases](https://github.com/vasilealfredbrad/SRO.PK2Viewer-Standalone/releases)

2. **Get the required DLL:**
   - Download `SRO.PK2API.dll` from the official repository: [SRO.PK2API](https://github.com/JellyBitz/SRO.PK2API)
   - Place the DLL in the same folder as `SRO.PK2Viewer.exe`
   - **Important**: Without this DLL, the application will not work!

3. **Build the project (if building from source):**
   ```bash
   dotnet build
   ```

## 📖 How to Use

### 1. **Open a PK2 File**
- Launch `SRO.PK2Viewer.exe`
- Press `Ctrl+O` or go to `File` → `Open PK2 File...`
- Navigate to your Silkroad Online installation folder (usually `C:\Program Files (x86)\Silkroad`)
- Select a `.pk2` file (e.g., `Media.pk2`, `Map.pk2`, `Data.pk2`)

### 2. **Browse Files**
- Use the left panel to navigate through folders and files
- Folders are marked with 📁 icons
- Files are marked with 📄 icons
- Click on folders to expand/collapse them

### 3. **View File Contents**
- Click on any file in the left panel
- The right panel will show the file content in three formats:
  - **Text View**: Human-readable text (for text files)
  - **Hex View**: Hexadecimal representation
  - **Binary View**: Raw binary data

### 4. **Extract Files**
- Select a file from the left panel
- Click the `Save As...` button
- Choose where to save the extracted file

## ⌨️ Keyboard Shortcuts

- `Ctrl+O`: Open PK2 file
- `F5`: Reload current file
- `Alt+F4`: Close application

## 🔧 Features

- **Multi-format viewing**: Text, hex, and binary views
- **File extraction**: Save individual files from PK2 archives
- **Tree navigation**: Intuitive folder/file browsing
- **Error handling**: Built-in logging and crash reporting
- **Large file support**: Handles files up to 50MB efficiently

## ⚠️ Troubleshooting

### Common Issues

**"DLL not found" error:**
- Make sure `SRO.PK2API.dll` is in the same folder as `SRO.PK2Viewer.exe`
- Download the DLL from: https://github.com/JellyBitz/SRO.PK2API

**Application won't start:**
- Run as Administrator
- Ensure .NET Framework 4.8 is installed
- Check Windows Event Viewer for detailed error messages

**PK2 file won't load:**
- Verify the file isn't corrupted
- Check file permissions (try running as Administrator)
- Ensure the file is a valid PK2 archive

**Large files cause crashes:**
- Files larger than 50MB may cause performance issues
- Use the "Save As..." feature to extract large files instead of viewing them

## 📁 Supported File Types

- **Text files**: .txt, .xml, .ini, .cfg, .lua
- **Images**: .dds, .tga, .bmp, .jpg, .png
- **Audio**: .wav, .mp3, .ogg
- **Data files**: .dat, .bin, .pak, .sro
- **And many more!**

## 🛠️ Development

### Building from Source

1. Clone the repository
2. Install .NET Framework 4.8 SDK
3. Download `SRO.PK2API.dll` and place it in the project root
4. Build: `dotnet build`
5. Run: `dotnet run`

### Project Structure

```
SRO.PK2Viewer-Standalone/
├── Services/          # Core services (PK2 handling, logging, etc.)
├── ViewModels/        # MVVM view models
├── Views/            # WPF user interface
├── SRO.PK2API.dll    # Required external library
└── SRO.PK2Viewer.exe # Main application
```

## 📄 Credits

- **SRO.PK2API**: Core PK2 file handling by [JellyBitz](https://github.com/JellyBitz/SRO.PK2API)
- **WPF Framework**: Microsoft Windows Presentation Foundation
- **Silkroad Online**: Game by Joymax

## 📜 License

This project is open source. Please check the license file for details.

## 🔗 Links

- **Repository**: https://github.com/vasilealfredbrad/SRO.PK2Viewer-Standalone
- **SRO.PK2API**: https://github.com/JellyBitz/SRO.PK2API
- **Silkroad Online**: Official game website

---

**Need help?** Check the [Troubleshooting](#-troubleshooting) section or open an issue on GitHub!