# SRO PK2 Viewer - Troubleshooting Guide

## 🚨 Common Issues and Solutions

### 1. Assembly Loading Error (SRO.PK2API.dll not found)

**Error Message:**
```
Could not load file or assembly 'SRO.PK2API, Version=1.0.0.1, Culture=neutral, PublicKeyToken=null' or one of its dependencies.
```

**Solutions:**

#### Option A: Use the Batch File
1. Double-click `run.bat` in the SRO.PK2Viewer folder
2. This ensures the application runs from the correct directory

#### Option B: Manual Fix
1. Navigate to `SRO.PK2Viewer\bin\Debug\net48\`
2. Ensure `SRO.PK2API.dll` is present in this folder
3. Run `SRO.PK2Viewer.exe` from this directory

#### Option C: Rebuild Solution
1. Open `SRO.PK2Viewer.sln` in Visual Studio
2. Right-click solution → "Clean Solution"
3. Right-click solution → "Rebuild Solution"
4. Run the application

### 2. PK2 File Loading Issues

**Error: "Invalid PK2 file or wrong encryption key"**
- Ensure the file is a valid Silkroad Online PK2 file
- Try with a different PK2 file (e.g., Media.pk2)
- Some private servers use different encryption keys

**Error: "Access denied to PK2 file"**
- Run the application as Administrator
- Check file permissions
- Ensure the file is not in use by another application

**Error: "Error reading PK2 file"**
- The file might be corrupted
- Try with a different PK2 file
- Check if the file is complete

### 3. Application Crashes

**If the application crashes:**
1. Check the log file: `SRO.PK2Viewer.log`
2. Look for error messages in the crash dialog
3. Try running as Administrator
4. Check Windows Event Viewer for system errors

### 4. Performance Issues

**Slow Loading:**
- Large PK2 files take time to process
- Close other applications to free up memory
- Consider using a 64-bit system for very large files

**UI Freezing:**
- The application shows a progress indicator during loading
- This is normal for large files
- Wait for the loading to complete

### 5. File Content Display Issues

**Text appears garbled:**
- The file might be binary data
- Try the "Hex View" or "Binary View" tabs
- Some files are compressed or encrypted

**Empty content:**
- The file might be empty
- Check the file size in the tree view
- Some files contain only metadata

## 🔧 Advanced Troubleshooting

### Check Dependencies
1. Ensure .NET Framework 4.8 is installed
2. Check Windows version compatibility
3. Verify Visual C++ Redistributables are installed

### Debug Mode
1. Run from Visual Studio in Debug mode
2. Check the Output window for detailed error messages
3. Use the Debug → Windows → Exception Settings to catch all exceptions

### Log Analysis
The application creates detailed logs in `SRO.PK2Viewer.log`:
```
[2024-01-15 10:30:45.123] [INFO] Application started
[2024-01-15 10:30:45.456] [DEBUG] Creating Pk2Stream for file: C:\Silkroad\Media.pk2
[2024-01-15 10:30:45.789] [INFO] Successfully loaded PK2 file: Media.pk2
```

### Configuration Issues
Check `config.json` for proper settings:
```json
{
  "DefaultGamePath": "C:\\Program Files (x86)\\Silkroad",
  "DefaultPk2Key": "169841",
  "EnableLogging": true
}
```

## 📞 Getting Help

If you continue to experience issues:

1. **Check the log file** for specific error messages
2. **Try with a known working PK2 file** (like Media.pk2 from a standard SRO installation)
3. **Run as Administrator** to rule out permission issues
4. **Check system requirements** (Windows 10+, .NET Framework 4.8)
5. **Verify the PK2 file** with other PK2 tools if available

## 🛠️ Manual Installation

If the automatic build doesn't work:

1. Build SRO.PK2API project first
2. Copy `SRO.PK2API.dll` to the output directory
3. Ensure all dependencies are present
4. Run the application

## 📋 System Requirements

- **OS**: Windows 10 or later
- **Framework**: .NET Framework 4.8
- **Memory**: 4GB RAM minimum, 8GB recommended
- **Disk Space**: 100MB for application + space for PK2 files
- **Architecture**: x64 recommended for large files
