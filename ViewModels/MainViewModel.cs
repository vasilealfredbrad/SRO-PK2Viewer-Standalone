using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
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
        private string _selectedFileContent;
        private string _selectedFileType;
        private ObservableCollection<GalleryImageViewModel> _galleryImages;
        private string _galleryStatus;
        private string _searchText;
        private ObservableCollection<FolderItemViewModel> _allRootFolders;

        public MainViewModel()
        {
            RootFolders = new ObservableCollection<FolderItemViewModel>();
            _allRootFolders = new ObservableCollection<FolderItemViewModel>();
            GalleryImages = new ObservableCollection<GalleryImageViewModel>();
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
                    OnPropertyChanged(nameof(CanViewAsImage));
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
                    OnPropertyChanged(nameof(CanViewAsGallery));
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
        public bool CanViewAsImage 
        { 
            get 
            {
                var result = SelectedFile != null && NativeImageService.CanViewAsImage(SelectedFile.Name);
                LoggingService.LogDebug($"CanViewAsImage: {result} (SelectedFile: {SelectedFile?.Name}, CanView: {(SelectedFile != null ? NativeImageService.CanViewAsImage(SelectedFile.Name) : false)})");
                return result;
            }
        }
        
        public bool CanViewAsGallery 
        { 
            get 
            {
                var result = SelectedFolder != null && HasImageFiles(SelectedFolder);
                LoggingService.LogDebug($"CanViewAsGallery: {result} (SelectedFolder: {SelectedFolder?.Name}, HasImages: {(SelectedFolder != null ? HasImageFiles(SelectedFolder) : false)})");
                return result;
            }
        }

        private bool HasImageFiles(FolderItemViewModel folder)
        {
            if (folder == null) return false;
            
            // Check files in current folder
            foreach (var file in folder.Children.OfType<FileItemViewModel>())
            {
                if (NativeImageService.CanViewAsImage(file.Name))
                    return true;
            }
            
            // Check subfolders recursively
            foreach (var subfolder in folder.Children.OfType<FolderItemViewModel>())
            {
                if (HasImageFiles(subfolder))
                    return true;
            }
            
            return false;
        }

        public string SelectedFileContent
        {
            get => _selectedFileContent;
            set => SetProperty(ref _selectedFileContent, value);
        }

        public string SelectedFileType
        {
            get => _selectedFileType;
            set => SetProperty(ref _selectedFileType, value);
        }

        public ObservableCollection<GalleryImageViewModel> GalleryImages
        {
            get => _galleryImages;
            set => SetProperty(ref _galleryImages, value);
        }

        public string GalleryStatus
        {
            get => _galleryStatus;
            set => SetProperty(ref _galleryStatus, value);
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    FilterTreeView();
                }
            }
        }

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
                _allRootFolders.Clear();

                // Get root folder
                var rootFolder = pk2Stream.GetFolder("");
                if (rootFolder != null)
                {
                    // Load root folder with its immediate children
                    var rootViewModel = new FolderItemViewModel(rootFolder, null, loadChildren: true);
                    RootFolders.Add(rootViewModel);
                    _allRootFolders.Add(rootViewModel);
                    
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

        private int _loadedImagesCount = 0;
        private int _totalImagesCount = 0;
        private readonly Dictionary<string, BitmapImage> _imageCache = new Dictionary<string, BitmapImage>();
        private readonly int _maxCacheSize = 100; // Maximum number of images to cache
        private readonly object _cacheLock = new object();

        public async Task LoadGalleryAsync()
        {
            if (SelectedFolder == null) return;

            try
            {
                GalleryStatus = "Loading gallery...";
                GalleryImages.Clear();
                _loadedImagesCount = 0;
                
                // Clear cache when loading new gallery
                lock (_cacheLock)
                {
                    _imageCache.Clear();
                }

                var imageFiles = new List<FileItemViewModel>();
                CollectImageFiles(SelectedFolder, imageFiles);
                _totalImagesCount = imageFiles.Count;

                GalleryStatus = $"Found {imageFiles.Count} image files - Loading previews...";

                // Create all gallery items first
                foreach (var file in imageFiles)
                {
                    var galleryItem = new GalleryImageViewModel
                    {
                        FileName = file.Name,
                        FilePath = file.FullPath,
                        FileSize = file.Size,
                        IsLoading = true
                    };
                    GalleryImages.Add(galleryItem);
                }

                // Load images in parallel with limited concurrency
                var semaphore = new SemaphoreSlim(Environment.ProcessorCount * 2, Environment.ProcessorCount * 2);
                var tasks = new List<Task>();

                for (int i = 0; i < imageFiles.Count; i++)
                {
                    var file = imageFiles[i];
                    var galleryItem = GalleryImages[i];
                    
                    var task = Task.Run(async () =>
                    {
                        await semaphore.WaitAsync();
                        try
                        {
                            await LoadSingleImageAsync(file, galleryItem);
                        }
                        finally
                        {
                            semaphore.Release();
                        }
                    });
                    
                    tasks.Add(task);
                }

                // Wait for all tasks to complete
                _ = Task.Run(async () =>
                {
                    await Task.WhenAll(tasks);
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        GalleryStatus = $"Gallery loaded: {imageFiles.Count} images";
                    });
                });
            }
            catch (Exception ex)
            {
                LoggingService.LogError("Failed to load gallery", ex);
                GalleryStatus = "Failed to load gallery";
            }
        }

        private void CollectImageFiles(FolderItemViewModel folder, List<FileItemViewModel> imageFiles)
        {
            if (folder?.Children == null) return;

            foreach (var child in folder.Children)
            {
                if (child is FileItemViewModel file && NativeImageService.CanViewAsImage(file.Name))
                {
                    imageFiles.Add(file);
                }
                else if (child is FolderItemViewModel subfolder)
                {
                    CollectImageFiles(subfolder, imageFiles);
                }
            }
        }

        /// <summary>
        /// Load a single image asynchronously for gallery
        /// </summary>
        private async Task LoadSingleImageAsync(FileItemViewModel file, GalleryImageViewModel galleryItem)
        {
            try
            {
                var fileName = file.Name.ToLowerInvariant();
                var cacheKey = $"{file.FullPath}_{file.Size}";
                
                // Check cache first
                lock (_cacheLock)
                {
                    if (_imageCache.TryGetValue(cacheKey, out var cachedImage))
                    {
                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            galleryItem.ImageSource = cachedImage;
                            galleryItem.IsLoading = false;
                            _loadedImagesCount++;
                            GalleryStatus = $"Loaded {_loadedImagesCount}/{_totalImagesCount} images (cached)";
                        });
                        return;
                    }
                }

                var content = file.GetContent();
                BitmapImage bitmapImage = null;

                if (fileName.EndsWith(".ddj"))
                {
                    // Convert DDJ to PNG using GDImageLibrary
                    var pngData = await DDJConversionService.ConvertDDJToImageAsync(content, fileName, System.Drawing.Imaging.ImageFormat.Png);
                    bitmapImage = LoadBitmapImageFromBytes(pngData);
                }
                else if (fileName.EndsWith(".dds"))
                {
                    // Convert DDS to PNG using GDImageLibrary
                    var pngData = await DDJConversionService.ConvertDDSToImageAsync(content, System.Drawing.Imaging.ImageFormat.Png);
                    bitmapImage = LoadBitmapImageFromBytes(pngData);
                }
                else
                {
                    // Load other image formats
                    bitmapImage = await NativeImageService.LoadImageAsync(content, fileName);
                }

                // Cache the image with size management
                if (bitmapImage != null)
                {
                    lock (_cacheLock)
                    {
                        // Remove oldest entries if cache is full
                        if (_imageCache.Count >= _maxCacheSize)
                        {
                            var keysToRemove = _imageCache.Keys.Take(_imageCache.Count - _maxCacheSize + 1).ToList();
                            foreach (var key in keysToRemove)
                            {
                                _imageCache.Remove(key);
                            }
                        }
                        
                        _imageCache[cacheKey] = bitmapImage;
                    }
                }

                // Update UI on main thread
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    galleryItem.ImageSource = bitmapImage;
                    galleryItem.IsLoading = false;
                    _loadedImagesCount++;
                    GalleryStatus = $"Loaded {_loadedImagesCount}/{_totalImagesCount} images";
                });
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to load image for gallery: {file.Name}", ex);
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    galleryItem.IsLoading = false;
                    _loadedImagesCount++;
                    GalleryStatus = $"Loaded {_loadedImagesCount}/{_totalImagesCount} images (Error: {file.Name})";
                });
            }
        }

        /// <summary>
        /// Load BitmapImage from byte array
        /// </summary>
        private BitmapImage LoadBitmapImageFromBytes(byte[] imageData)
        {
            if (imageData == null || imageData.Length == 0)
                return null;

            try
            {
                using (var stream = new MemoryStream(imageData))
                {
                    var bitmapImage = new BitmapImage();
                    bitmapImage.BeginInit();
                    bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                    bitmapImage.StreamSource = stream;
                    bitmapImage.EndInit();
                    bitmapImage.Freeze();
                    return bitmapImage;
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to load BitmapImage from bytes: {ex.Message}", ex);
                return null;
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

        private void FilterTreeView()
        {
            if (string.IsNullOrWhiteSpace(_searchText))
            {
                // Show all folders when search is empty
                RootFolders.Clear();
                foreach (var folder in _allRootFolders)
                {
                    RootFolders.Add(folder);
                }
            }
            else
            {
                // Filter folders and files based on search text
                RootFolders.Clear();
                var searchLower = _searchText.ToLowerInvariant();
                
                foreach (var rootFolder in _allRootFolders)
                {
                    var filteredFolder = FilterFolder(rootFolder, searchLower);
                    if (filteredFolder != null)
                    {
                        RootFolders.Add(filteredFolder);
                    }
                }
            }
        }

        private FolderItemViewModel FilterFolder(FolderItemViewModel folder, string searchText)
        {
            var filteredChildren = new List<object>();
            bool hasMatchingChildren = false;

            // Check if folder name matches
            bool folderMatches = folder.Name.ToLowerInvariant().Contains(searchText);

            // Filter children
            foreach (var child in folder.Children)
            {
                if (child is FolderItemViewModel childFolder)
                {
                    var filteredChildFolder = FilterFolder(childFolder, searchText);
                    if (filteredChildFolder != null)
                    {
                        filteredChildren.Add(filteredChildFolder);
                        hasMatchingChildren = true;
                    }
                }
                else if (child is FileItemViewModel childFile)
                {
                    if (childFile.Name.ToLowerInvariant().Contains(searchText))
                    {
                        filteredChildren.Add(childFile);
                        hasMatchingChildren = true;
                    }
                }
            }

            // If folder matches or has matching children, create a filtered version
            if (folderMatches || hasMatchingChildren)
            {
                var filteredFolder = new FolderItemViewModel(folder.GetPk2Folder(), null);
                filteredFolder.Children.Clear();
                foreach (var child in filteredChildren)
                {
                    filteredFolder.Children.Add(child);
                }
                return filteredFolder;
            }

            return null;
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
                
                // Clear image cache to prevent memory leaks
                lock (_cacheLock)
                {
                    _imageCache.Clear();
                }
                
                LoggingService.LogDebug("MainViewModel disposed");
            }
            catch (Exception ex)
            {
                LoggingService.LogError("Error disposing MainViewModel", ex);
            }
        }
    }
}
