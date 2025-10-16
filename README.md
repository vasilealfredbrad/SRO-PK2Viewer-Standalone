# SRO PK2 Viewer

A modern WPF application for browsing and extracting files from Silkroad Online PK2 archives.

## Features

- 🔍 **Real-time search** - Find files and folders instantly
- 🌙 **Dark/Light theme** - Toggle between themes
- 🖼️ **Gallery view** - Browse DDJ/DDS images with 10-column grid
- 📦 **Batch extraction** - Extract multiple files or entire folders
- 🔄 **Native image processing** - Convert DDJ/DDS without external tools
- 📋 **Context menu** - Right-click operations (Save As, View Raw, Copy, Convert)

## Requirements

- **.NET 8.0** or later
- **Windows 10/11**

## Dependencies

### Required DLLs

You need to place these DLLs in the project root:

1. **SRO.PK2API.dll** - PK2 file format library
   - Download from: [Silkroad Online community forums](https://www.silkroadforums.net/)
   - Place in project root directory

2. **GDImageLibrary.dll** - Image processing library
   - Download from: [GDImageLibrary releases](https://github.com/GDImageLibrary/GDImageLibrary/releases)
   - Place in `bin/Debug/net8.0-windows/` directory

### NuGet Packages

The following packages are automatically restored:

- `System.Drawing.Common` (8.0.0) - For image processing

## Installation

1. Clone the repository
2. Download and place the required DLLs (see above)
3. Build the project:
   ```bash
   dotnet build
   ```
4. Run the application:
   ```bash
   dotnet run
   ```

## Usage

1. **Open PK2 file** - Use File > Open PK2 File
2. **Search files** - Type in the search box to filter results
3. **View images** - Select a folder and click "Load Gallery" in Gallery View tab
4. **Extract files** - Right-click files/folders for extraction options
5. **Toggle theme** - Click the theme button in the status bar

## File Structure

```
SRO.PK2Viewer-Standalone/
├── Services/           # Core services (image processing, extraction, etc.)
├── ViewModels/         # MVVM view models
├── Views/             # UI dialogs
├── SRO.PK2API.dll     # Required: PK2 library
└── bin/Debug/net8.0-windows/
    └── GDImageLibrary.dll  # Required: Image processing library
```

## Supported Formats

- **Images**: DDJ, DDS, TGA, BMP, PNG, JPG, GIF, ICO
- **Archives**: PK2 (Silkroad Online)
- **Text**: TXT, DAT, XML, and other text files

## License

This project is for educational purposes. Please respect the original game's terms of service.
