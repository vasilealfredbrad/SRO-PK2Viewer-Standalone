using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using SRO.PK2API;
using SRO.PK2Viewer.Services;

namespace SRO.PK2Viewer.ViewModels
{
    /// <summary>
    /// Main view model for the PK2 Viewer application
    /// </summary>
    public class MainViewModel : INotifyPropertyChanged, IDisposable
    {
        private ObservableCollection<FolderItemViewModel> _rootFolders;
        private FileItemViewModel _selectedFile;
        private FolderItemViewModel _selectedFolder;
        private string _selectedItemName;
        private string _selectedItemSize;
        private string _selectedItemType;
        private string _selectedItemPath;
        private string _textContent;
        private string _hexContent;
        private string _binaryContent;
        private string _statusMessage;
        private string _fileCount;
        private bool _isLoading;
        private string _defaultGamePath;
        private string _currentPk2Path;
        private Pk2Stream _currentPk2Stream;

        public MainViewModel()
        {
            RootFolders = new ObservableCollection<FolderItemViewModel>();
            StatusMessage = "Ready";
        }

        public ObservableCollection<FolderItemViewModel> RootFolders
        {
            get => _rootFolders;
            set => SetProperty(ref _rootFolders, value);
        }

        public FileItemViewModel SelectedFile
        {
            get => _selectedFile;
            set
            {
                if (SetProperty(ref _selectedFile, value))
                {
                    UpdateSelectedItemInfo();
                    LoadFileContent();
                }
            }
        }

        public FolderItemViewModel SelectedFolder
        {
            get => _selectedFolder;
            set
            {
                if (SetProperty(ref _selectedFolder, value))
                {
                    UpdateSelectedItemInfo();
                }
            }
        }

        public string SelectedItemName
        {
            get => _selectedItemName;
            set => SetProperty(ref _selectedItemName, value);
        }

        public string SelectedItemSize
        {
            get => _selectedItemSize;
            set => SetProperty(ref _selectedItemSize, value);
        }

        public string SelectedItemType
        {
            get => _selectedItemType;
            set => SetProperty(ref _selectedItemType, value);
        }

        public string SelectedItemPath
        {
            get => _selectedItemPath;
            set => SetProperty(ref _selectedItemPath, value);
        }

        public string TextContent
        {
            get => _textContent;
            set => SetProperty(ref _textContent, value);
        }

        public string HexContent
        {
            get => _hexContent;
            set => SetProperty(ref _hexContent, value);
        }

        public string BinaryContent
        {
            get => _binaryContent;
            set => SetProperty(ref _binaryContent, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public string FileCount
        {
            get => _fileCount;
            set => SetProperty(ref _fileCount, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public string DefaultGamePath
        {
            get => _defaultGamePath;
            set => SetProperty(ref _defaultGamePath, value);
        }

        public string CurrentPk2Path
        {
            get => _currentPk2Path;
            set => SetProperty(ref _currentPk2Path, value);
        }

        public bool CanSave => SelectedFile != null;
        public bool CanViewRaw => SelectedFile != null;

        public void LoadPk2File(Pk2Stream pk2Stream)
        {
            try
            {
                if (pk2Stream == null)
                {
                    throw new ArgumentNullException(nameof(pk2Stream), "PK2 stream cannot be null");
                }

                _currentPk2Stream = pk2Stream;
                RootFolders.Clear();

                // Get root folder
                var rootFolder = pk2Stream.GetFolder("");
                if (rootFolder != null)
                {
                    // Only add the root folder itself, don't load all children
                    var rootViewModel = new FolderItemViewModel(rootFolder, null);
                    RootFolders.Add(rootViewModel);
                    
                    // Count total files asynchronously to prevent UI blocking
                    System.Threading.Tasks.Task.Run(() =>
                    {
                        try
                        {
                            int totalFiles = CountFiles(rootFolder);
                            
                            // Update UI on main thread
                            System.Windows.Application.Current.Dispatcher.Invoke(() =>
                            {
                                FileCount = $"Total Files: {totalFiles}";
                                StatusMessage = $"Loaded root folder successfully";
                            });
                        }
                        catch (Exception ex)
                        {
                            LoggingService.LogError("Error counting files", ex);
                            System.Windows.Application.Current.Dispatcher.Invoke(() =>
                            {
                                FileCount = "Total Files: Unknown";
                                StatusMessage = "Loaded root folder (counting failed)";
                            });
                        }
                    });
                }
                else
                {
                    throw new InvalidOperationException("Failed to load root folder from PK2 file");
                }
            }
            catch (Exception ex)
            {
                StatusMessage = "Error loading PK2 file structure";
                throw new InvalidOperationException("Failed to load PK2 file structure", ex);
            }
        }

        private int CountFiles(Pk2Folder folder)
        {
            int count = folder.Files.Count;
            foreach (var subFolder in folder.Folders.Values)
            {
                count += CountFiles(subFolder);
            }
            return count;
        }

        private void UpdateSelectedItemInfo()
        {
            if (SelectedFile != null)
            {
                SelectedItemName = SelectedFile.Name;
                SelectedItemSize = FormatFileSize(SelectedFile.Size);
                SelectedItemType = GetFileType(SelectedFile.Name);
                SelectedItemPath = SelectedFile.FullPath;
            }
            else if (SelectedFolder != null)
            {
                SelectedItemName = SelectedFolder.Name;
                SelectedItemSize = "";
                SelectedItemType = "Folder";
                SelectedItemPath = SelectedFolder.FullPath;
            }
            else
            {
                SelectedItemName = "";
                SelectedItemSize = "";
                SelectedItemType = "";
                SelectedItemPath = "";
            }
        }

        public void LoadFileContent()
        {
            try
            {
                if (SelectedFile == null)
                {
                    TextContent = "";
                    HexContent = "";
                    BinaryContent = "";
                    return;
                }

                LoggingService.LogDebug($"Loading content for file: {SelectedFile.Name}");

                // Check file size first
                if (SelectedFile.Size > 50 * 1024 * 1024) // 50MB limit
                {
                    TextContent = $"File too large to preview ({FormatFileSize(SelectedFile.Size)}). Use 'Save As...' to extract the file.";
                    HexContent = "";
                    BinaryContent = "";
                    return;
                }

                var content = SelectedFile.GetContent();
                
                if (content == null || content.Length == 0)
                {
                    TextContent = "File is empty";
                    HexContent = "";
                    BinaryContent = "";
                    return;
                }

                // Show loading message
                TextContent = "Loading content...";
                HexContent = "";
                BinaryContent = "";

                // Use Task.Run to prevent UI blocking
                System.Threading.Tasks.Task.Run(() =>
                {
                    try
                    {
                        var textContent = TryGetTextContent(content);
                        var hexContent = GetHexContent(content);
                        var binaryContent = GetBinaryContent(content);

                        // Update UI on main thread
                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            TextContent = textContent;
                            HexContent = hexContent;
                            BinaryContent = binaryContent;
                        });

                        LoggingService.LogDebug($"Successfully loaded content for file: {SelectedFile.Name} ({content.Length} bytes)");
                    }
                    catch (Exception ex)
                    {
                        LoggingService.LogError($"Error processing file content for: {SelectedFile?.Name}", ex);
                        
                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            TextContent = $"Error processing content: {ex.Message}";
                            HexContent = "";
                            BinaryContent = "";
                        });
                    }
                });
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Error loading file content for: {SelectedFile?.Name}", ex);
                TextContent = $"Error loading content: {ex.Message}";
                HexContent = "";
                BinaryContent = "";
            }
        }

        private string TryGetTextContent(byte[] content)
        {
            try
            {
                // Try UTF-8 first
                var utf8Text = Encoding.UTF8.GetString(content);
                if (IsValidText(utf8Text))
                    return utf8Text;

                // Try ASCII
                var asciiText = Encoding.ASCII.GetString(content);
                if (IsValidText(asciiText))
                    return asciiText;

                // Try Unicode
                var unicodeText = Encoding.Unicode.GetString(content);
                if (IsValidText(unicodeText))
                    return unicodeText;

                return "Binary content - not displayable as text";
            }
            catch
            {
                return "Binary content - not displayable as text";
            }
        }

        private bool IsValidText(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            
            // Check if text contains mostly printable characters
            int printableCount = 0;
            foreach (char c in text)
            {
                if (char.IsControl(c) && c != '\r' && c != '\n' && c != '\t')
                    continue;
                printableCount++;
            }
            
            return (double)printableCount / text.Length > 0.7;
        }

        private string GetHexContent(byte[] content)
        {
            var sb = new StringBuilder();
            var maxLines = 1000; // Limit to prevent UI freezing
            var lines = 0;
            
            for (int i = 0; i < content.Length && lines < maxLines; i += 16)
            {
                sb.AppendFormat("{0:X8}: ", i);
                
                // Hex bytes
                for (int j = 0; j < 16; j++)
                {
                    if (i + j < content.Length)
                        sb.AppendFormat("{0:X2} ", content[i + j]);
                    else
                        sb.Append("   ");
                }
                
                sb.Append(" ");
                
                // ASCII representation
                for (int j = 0; j < 16 && i + j < content.Length; j++)
                {
                    char c = (char)content[i + j];
                    sb.Append(char.IsControl(c) ? '.' : c);
                }
                
                sb.AppendLine();
                lines++;
            }
            
            if (content.Length > maxLines * 16)
            {
                sb.AppendLine($"... (showing first {maxLines} lines, file has {content.Length} bytes total)");
            }
            
            return sb.ToString();
        }

        private string GetBinaryContent(byte[] content)
        {
            var sb = new StringBuilder();
            var maxBytes = 1000; // Limit to prevent UI freezing
            var bytesProcessed = 0;
            
            foreach (byte b in content)
            {
                if (bytesProcessed >= maxBytes)
                {
                    sb.AppendLine($"... (showing first {maxBytes} bytes, file has {content.Length} bytes total)");
                    break;
                }
                
                sb.Append(Convert.ToString(b, 2).PadLeft(8, '0'));
                sb.Append(" ");
                bytesProcessed++;
            }
            return sb.ToString();
        }

        private string FormatFileSize(uint size)
        {
            if (size < 1024)
                return $"{size} B";
            else if (size < 1024 * 1024)
                return $"{size / 1024.0:F1} KB";
            else
                return $"{size / (1024.0 * 1024.0):F1} MB";
        }

        private string GetFileType(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            switch (extension)
            {
                case ".txt":
                    return "Text File";
                case ".xml":
                    return "XML File";
                case ".ini":
                    return "Configuration File";
                case ".dds":
                    return "DirectDraw Surface";
                case ".tga":
                    return "Targa Image";
                case ".bmp":
                    return "Bitmap Image";
                case ".jpg":
                case ".jpeg":
                    return "JPEG Image";
                case ".png":
                    return "PNG Image";
                case ".wav":
                    return "Wave Audio";
                case ".mp3":
                    return "MP3 Audio";
                case ".dat":
                    return "Data File";
                case ".bin":
                    return "Binary File";
                default:
                    return "Unknown";
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        public void Dispose()
        {
            try
            {
                _currentPk2Stream?.Dispose();
                _currentPk2Stream = null;
                
                RootFolders?.Clear();
                SelectedFile = null;
                SelectedFolder = null;
                
                LoggingService.LogDebug("MainViewModel disposed");
            }
            catch (Exception ex)
            {
                LoggingService.LogError("Error disposing MainViewModel", ex);
            }
        }
    }
}
