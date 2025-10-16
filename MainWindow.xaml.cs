using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Security.Authentication;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using SRO.PK2API;
using SRO.PK2Viewer.ViewModels;
using SRO.PK2Viewer.Services;

namespace SRO.PK2Viewer
{
    public partial class MainWindow : Window
    {
        private MainViewModel _viewModel;
        private Pk2Service _pk2Service;

        public MainWindow()
        {
            try
            {
                InitializeComponent();
                
                // Initialize exception handling
                ExceptionHandler.Initialize();
                LoggingService.LogInfo("Application started");
                
                _viewModel = new MainViewModel();
                _pk2Service = new Pk2Service();
                DataContext = _viewModel;
                
                // Load configuration
                var config = ConfigurationService.GetConfiguration();
                _viewModel.DefaultGamePath = config.DefaultGamePath;
                _viewModel.StatusMessage = "Ready - Select a PK2 file to begin";
                
                // Initialize theme
                ApplyTheme(_isDarkTheme);
                
                // Auto-load last file if enabled
                if (config.AutoLoadLastFile && !string.IsNullOrEmpty(config.LastOpenedFile) && File.Exists(config.LastOpenedFile))
                {
                    LoadPk2File(config.LastOpenedFile);
                }
                
                LoggingService.LogInfo("MainWindow initialized successfully");
            }
            catch (Exception ex)
            {
                ExceptionHandler.HandleException(ex, "MainWindow constructor");
                throw;
            }
        }

        private void OpenFile_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Title = "Select PK2 File",
                Filter = "PK2 Files (*.pk2)|*.pk2|All Files (*.*)|*.*",
                InitialDirectory = _viewModel.DefaultGamePath
            };

            if (openFileDialog.ShowDialog() == true)
            {
                LoadPk2File(openFileDialog.FileName);
            }
        }

        private void LoadPk2File(string filePath)
        {
            // Validate file path
            if (string.IsNullOrEmpty(filePath))
            {
                MessageBox.Show("File path cannot be null or empty", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!File.Exists(filePath))
            {
                MessageBox.Show($"PK2 file not found: {filePath}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Set loading state
            _viewModel.StatusMessage = "Loading PK2 file...";
            _viewModel.IsLoading = true;

            // Use a completely separate thread to avoid any UI blocking
            var thread = new System.Threading.Thread(() =>
            {
                try
                {
                    LoggingService.LogInfo($"Starting to load PK2 file: {filePath}");

                    // Update progress on UI thread
                    Dispatcher.Invoke(() =>
                    {
                        _viewModel.StatusMessage = "Initializing PK2 stream...";
                    });

                    // Create PK2 stream with timeout protection
                    LoggingService.LogDebug($"Creating Pk2Stream for file: {filePath}");
                    
                    Pk2Stream pk2Stream = null;
                    var streamCreated = false;
                    var timeout = TimeSpan.FromSeconds(30); // 30 second timeout
                    var startTime = DateTime.Now;

                    // Try to create PK2 stream with timeout
                    System.Threading.Tasks.Task.Run(() =>
                    {
                        pk2Stream = new Pk2Stream(filePath, "169841", true); // Default SRO key
                        streamCreated = true;
                    });

                    // Wait for stream creation with timeout
                    while (!streamCreated && DateTime.Now - startTime < timeout)
                    {
                        System.Threading.Thread.Sleep(100); // Check every 100ms
                        
                        // Update progress periodically
                        if ((DateTime.Now - startTime).TotalSeconds % 2 < 0.1) // Every 2 seconds
                        {
                            Dispatcher.Invoke(() =>
                            {
                                var elapsed = (DateTime.Now - startTime).TotalSeconds;
                                _viewModel.StatusMessage = $"Initializing PK2 stream... ({elapsed:F0}s)";
                            });
                        }
                    }

                    if (!streamCreated)
                    {
                        throw new TimeoutException("PK2 stream creation timed out after 30 seconds");
                    }

                    LoggingService.LogDebug("Pk2Stream created successfully, loading file structure");

                    // Update progress
                    Dispatcher.Invoke(() =>
                    {
                        _viewModel.StatusMessage = "Loading file structure...";
                    });

                    // Load file structure
                    Dispatcher.Invoke(() =>
                    {
                        _viewModel.LoadPk2File(pk2Stream);
                        _viewModel.CurrentPk2Path = filePath;
                        _viewModel.StatusMessage = $"Loaded: {Path.GetFileName(filePath)}";
                        _viewModel.IsLoading = false;
                    });

                    // Save last opened file
                    var config = ConfigurationService.GetConfiguration();
                    config.LastOpenedFile = filePath;
                    ConfigurationService.SaveConfiguration();

                    LoggingService.LogInfo($"Successfully loaded PK2 file: {Path.GetFileName(filePath)}");
                }
                catch (AuthenticationException authEx)
                {
                    LoggingService.LogError("PK2 authentication failed - invalid key", authEx);
                    Dispatcher.Invoke(() =>
                    {
                        var errorMessage = "Invalid PK2 file or wrong encryption key. Please ensure this is a valid Silkroad Online PK2 file.";
                        MessageBox.Show(errorMessage, "Error Loading PK2 File", MessageBoxButton.OK, MessageBoxImage.Error);
                        _viewModel.StatusMessage = "Error loading file";
                        _viewModel.IsLoading = false;
                    });
                }
                catch (IOException ioEx)
                {
                    LoggingService.LogError("PK2 file I/O error", ioEx);
                    Dispatcher.Invoke(() =>
                    {
                        var errorMessage = "Error reading PK2 file. The file might be corrupted or in use by another application.";
                        MessageBox.Show(errorMessage, "Error Loading PK2 File", MessageBoxButton.OK, MessageBoxImage.Error);
                        _viewModel.StatusMessage = "Error loading file";
                        _viewModel.IsLoading = false;
                    });
                }
                catch (UnauthorizedAccessException accessEx)
                {
                    LoggingService.LogError("PK2 file access denied", accessEx);
                    Dispatcher.Invoke(() =>
                    {
                        var errorMessage = "Access denied to PK2 file. Please ensure you have permission to read the file.";
                        MessageBox.Show(errorMessage, "Error Loading PK2 File", MessageBoxButton.OK, MessageBoxImage.Error);
                        _viewModel.StatusMessage = "Error loading file";
                        _viewModel.IsLoading = false;
                    });
                }
                catch (TimeoutException timeoutEx)
                {
                    LoggingService.LogError("PK2 stream creation timed out", timeoutEx);
                    Dispatcher.Invoke(() =>
                    {
                        var errorMessage = "PK2 file loading timed out after 30 seconds.\n\nThis might be due to:\n- A very large PK2 file\n- Slow disk access\n- File corruption\n\nPlease try with a smaller PK2 file or check if the file is corrupted.";
                        MessageBox.Show(errorMessage, "Loading Timeout", MessageBoxButton.OK, MessageBoxImage.Warning);
                        _viewModel.StatusMessage = "Loading timed out";
                        _viewModel.IsLoading = false;
                    });
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"Failed to load PK2 file: {filePath}", ex);
                    Dispatcher.Invoke(() =>
                    {
                        var errorMessage = $"Error loading PK2 file: {ex.Message}\n\nPlease ensure:\n- The file is a valid PK2 file\n- The file is not corrupted\n- You have permission to read the file";
                        MessageBox.Show(errorMessage, "Error Loading PK2 File", MessageBoxButton.OK, MessageBoxImage.Error);
                        _viewModel.StatusMessage = "Error loading file";
                        _viewModel.IsLoading = false;
                    });
                }
            });

            // Set thread as background thread and start it
            thread.IsBackground = true;
            thread.Start();
        }

        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is FileItemViewModel fileItem)
            {
                _viewModel.SelectedFile = fileItem;
            }
            else if (e.NewValue is FolderItemViewModel folderItem)
            {
                _viewModel.SelectedFolder = folderItem;
            }
        }

        private void SaveAs_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedFile == null) return;

            var saveFileDialog = new SaveFileDialog
            {
                Title = "Save File As",
                FileName = _viewModel.SelectedFile.Name,
                Filter = "All Files (*.*)|*.*"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    var content = _viewModel.SelectedFile.GetContent();
                    File.WriteAllBytes(saveFileDialog.FileName, content);
                    MessageBox.Show("File saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error saving file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ViewRaw_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedFile != null)
            {
                _viewModel.LoadFileContent();
            }
        }



        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_viewModel.CurrentPk2Path))
            {
                LoadPk2File(_viewModel.CurrentPk2Path);
            }
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void CopyPath_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedFile != null)
            {
                try
                {
                    Clipboard.SetText(_viewModel.SelectedFile.FullPath);
                    _viewModel.StatusMessage = $"Path copied: {_viewModel.SelectedFile.FullPath}";
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"Failed to copy path: {ex.Message}", ex);
                    MessageBox.Show($"Failed to copy path: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void CopyToClipboard_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedFile != null)
            {
                try
                {
                    var content = _viewModel.SelectedFile.GetContent();
                    if (content != null)
                    {
                        // Try to set as text first
                        try
                        {
                            var text = System.Text.Encoding.UTF8.GetString(content);
                            Clipboard.SetText(text);
                            _viewModel.StatusMessage = $"File content copied to clipboard ({content.Length} bytes)";
                        }
                        catch
                        {
                            // If not text, set as binary data
                            var dataObject = new DataObject();
                            dataObject.SetData(DataFormats.Text, $"Binary file: {_viewModel.SelectedFile.Name} ({content.Length} bytes)");
                            dataObject.SetData("BinaryData", content);
                            Clipboard.SetDataObject(dataObject);
                            _viewModel.StatusMessage = $"File data copied to clipboard ({content.Length} bytes)";
                        }
                    }
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"Failed to copy file to clipboard: {ex.Message}", ex);
                    MessageBox.Show($"Failed to copy file to clipboard: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void TreeView_DragOver(object sender, DragEventArgs e)
        {
            if (_viewModel.SelectedFile != null)
            {
                e.Effects = DragDropEffects.Copy;
                e.Handled = true;
            }
        }

        private void TreeView_Drop(object sender, DragEventArgs e)
        {
            if (_viewModel.SelectedFile != null)
            {
                try
                {
                    var content = _viewModel.SelectedFile.GetContent();
                    if (content != null)
                    {
                        // Create a temporary file and copy it to the drop location
                        var tempPath = Path.Combine(Path.GetTempPath(), _viewModel.SelectedFile.Name);
                        File.WriteAllBytes(tempPath, content);
                        
                        // Set the file in the data object for drag and drop
                        var dataObject = new DataObject();
                        dataObject.SetData(DataFormats.FileDrop, new string[] { tempPath });
                        dataObject.SetData(DataFormats.Text, _viewModel.SelectedFile.Name);
                        
                        // This will allow the file to be dropped outside the application
                        DragDrop.DoDragDrop(this, dataObject, DragDropEffects.Copy);
                        
                        _viewModel.StatusMessage = $"File ready for drag & drop: {_viewModel.SelectedFile.Name}";
                    }
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"Failed to prepare file for drag & drop: {ex.Message}", ex);
                    MessageBox.Show($"Failed to prepare file for drag & drop: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private Point _dragStartPoint;
        private bool _isDragging = false;

        private void FileItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStartPoint = e.GetPosition(null);
            _isDragging = false;
        }

        private void FileItem_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && !_isDragging)
            {
                var currentPosition = e.GetPosition(null);
                var diff = _dragStartPoint - currentPosition;
                
                if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    _isDragging = true;
                    StartDragOperation(sender);
                }
            }
        }

        private void StartDragOperation(object sender)
        {
            if (_viewModel.SelectedFile != null)
            {
                try
                {
                    var content = _viewModel.SelectedFile.GetContent();
                    if (content != null)
                    {
                        // Create a temporary file
                        var tempPath = Path.Combine(Path.GetTempPath(), _viewModel.SelectedFile.Name);
                        File.WriteAllBytes(tempPath, content);
                        
                        // Create data object for drag and drop
                        var dataObject = new DataObject();
                        dataObject.SetData(DataFormats.FileDrop, new string[] { tempPath });
                        dataObject.SetData(DataFormats.Text, _viewModel.SelectedFile.Name);
                        dataObject.SetData("PK2File", _viewModel.SelectedFile);
                        
                        // Start drag operation
                        DragDrop.DoDragDrop(sender as DependencyObject, dataObject, DragDropEffects.Copy);
                        
                        _viewModel.StatusMessage = $"File dragged: {_viewModel.SelectedFile.Name}";
                    }
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"Failed to start drag operation: {ex.Message}", ex);
                    _viewModel.StatusMessage = "Failed to start drag operation";
                }
            }
        }

        private void BatchExtract_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.RootFolders == null || !_viewModel.RootFolders.Any())
            {
                MessageBox.Show("Please load a PK2 file first.", "No PK2 Loaded", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var rootFolder = _viewModel.RootFolders.First().GetPk2Folder();
                var selectedItems = new List<object>();
                
                // Add selected file/folder if any
                if (_viewModel.SelectedFile != null)
                    selectedItems.Add(_viewModel.SelectedFile);
                if (_viewModel.SelectedFolder != null)
                    selectedItems.Add(_viewModel.SelectedFolder);

                var dialog = new Views.BatchExtractionDialog(rootFolder, selectedItems);
                dialog.Owner = this;
                dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to open batch extraction dialog: {ex.Message}", ex);
                MessageBox.Show($"Failed to open batch extraction dialog: {ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExtractFolder_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedFolder == null)
            {
                MessageBox.Show("Please select a folder to extract.", "No Folder Selected", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var folderDialog = new OpenFolderDialog
            {
                Title = "Select Destination for Folder Extraction",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
            };

            if (folderDialog.ShowDialog() == true)
            {
                try
                {
                    var extractionService = new Services.BatchExtractionService();
                    var folder = _viewModel.SelectedFolder.GetPk2Folder();
                    var destinationPath = Path.Combine(folderDialog.FolderName, folder.Name);
                    
                    _viewModel.StatusMessage = "Extracting folder...";
                    
                    // Run extraction in background
                    Task.Run(async () =>
                    {
                        try
                        {
                            var result = await extractionService.ExtractFolderAsync(folder, destinationPath, true);
                            
                            Dispatcher.Invoke(() =>
                            {
                                if (result.Success)
                                {
                                    _viewModel.StatusMessage = $"Folder extracted: {result.FilesExtracted} files, {result.FoldersCreated} folders";
                                    MessageBox.Show($"Folder extracted successfully!\n\nFiles: {result.FilesExtracted}\nFolders: {result.FoldersCreated}\nSize: {FormatBytes(result.TotalBytesExtracted)}", 
                                        "Extraction Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                                }
                                else
                                {
                                    _viewModel.StatusMessage = "Folder extraction failed";
                                    MessageBox.Show($"Folder extraction failed: {result.ErrorMessage}", "Error", 
                                        MessageBoxButton.OK, MessageBoxImage.Error);
                                }
                            });
                        }
                        catch (Exception ex)
                        {
                            Dispatcher.Invoke(() =>
                            {
                                LoggingService.LogError($"Folder extraction failed: {ex.Message}", ex);
                                _viewModel.StatusMessage = "Folder extraction failed";
                                MessageBox.Show($"Folder extraction failed: {ex.Message}", "Error", 
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                            });
                        }
                    });
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"Failed to start folder extraction: {ex.Message}", ex);
                    MessageBox.Show($"Failed to start folder extraction: {ex.Message}", "Error", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private static string FormatBytes(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
            int counter = 0;
            decimal number = bytes;
            while (Math.Round(number / 1024) >= 1)
            {
                number = number / 1024;
                counter++;
            }
            return $"{number:n1} {suffixes[counter]}";
        }

        private async void ConvertDDJToDDS_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedFile == null)
            {
                MessageBox.Show("Please select a DDJ file to convert.", "No File Selected", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var fileName = _viewModel.SelectedFile.Name.ToLowerInvariant();
            if (!fileName.EndsWith(".ddj"))
            {
                MessageBox.Show("Please select a DDJ file to convert.", "Invalid File Type", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Title = "Save DDS File As",
                    FileName = Path.GetFileNameWithoutExtension(_viewModel.SelectedFile.Name) + ".dds",
                    Filter = "DDS Files (*.dds)|*.dds|All Files (*.*)|*.*"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    _viewModel.StatusMessage = "Converting DDJ to DDS...";
                    
                        var content = _viewModel.SelectedFile.GetContent();
                        var ddsData = DDJConversionService.ConvertDDJToDDS(content);
                    
                    File.WriteAllBytes(saveFileDialog.FileName, ddsData);
                    
                    _viewModel.StatusMessage = $"DDJ converted to DDS: {Path.GetFileName(saveFileDialog.FileName)}";
                    MessageBox.Show($"DDJ file converted successfully!\n\nSaved as: {Path.GetFileName(saveFileDialog.FileName)}\nSize: {FormatBytes(ddsData.Length)}", 
                        "Conversion Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to convert DDJ to DDS: {ex.Message}", ex);
                MessageBox.Show($"Failed to convert DDJ to DDS: {ex.Message}", "Conversion Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                _viewModel.StatusMessage = "DDJ to DDS conversion failed";
            }
        }

        private async void ConvertDDSToDDJ_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedFile == null)
            {
                MessageBox.Show("Please select a DDS file to convert.", "No File Selected", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var fileName = _viewModel.SelectedFile.Name.ToLowerInvariant();
            if (!fileName.EndsWith(".dds"))
            {
                MessageBox.Show("Please select a DDS file to convert.", "Invalid File Type", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Title = "Save DDJ File As",
                    FileName = Path.GetFileNameWithoutExtension(_viewModel.SelectedFile.Name) + ".ddj",
                    Filter = "DDJ Files (*.ddj)|*.ddj|All Files (*.*)|*.*"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    _viewModel.StatusMessage = "Converting DDS to DDJ...";
                    
                        var content = _viewModel.SelectedFile.GetContent();
                        var ddjData = DDJConversionService.ConvertDDSToDDJ(content);
                    
                    File.WriteAllBytes(saveFileDialog.FileName, ddjData);
                    
                    _viewModel.StatusMessage = $"DDS converted to DDJ: {Path.GetFileName(saveFileDialog.FileName)}";
                    MessageBox.Show($"DDS file converted successfully!\n\nSaved as: {Path.GetFileName(saveFileDialog.FileName)}\nSize: {FormatBytes(ddjData.Length)}", 
                        "Conversion Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to convert DDS to DDJ: {ex.Message}", ex);
                MessageBox.Show($"Failed to convert DDS to DDJ: {ex.Message}", "Conversion Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                _viewModel.StatusMessage = "DDS to DDJ conversion failed";
            }
        }

        private async void ConvertToPNG_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedFile == null)
            {
                MessageBox.Show("Please select an image file to convert.", "No File Selected", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var fileName = _viewModel.SelectedFile.Name.ToLowerInvariant();
            if (!fileName.EndsWith(".ddj") && !fileName.EndsWith(".dds") && !fileName.EndsWith(".tga"))
            {
                MessageBox.Show("Please select a DDJ, DDS, or TGA file to convert.", "Invalid File Type", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Title = "Save PNG File As",
                    FileName = Path.GetFileNameWithoutExtension(_viewModel.SelectedFile.Name) + ".png",
                    Filter = "PNG Files (*.png)|*.png|All Files (*.*)|*.*"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    _viewModel.StatusMessage = "Converting to PNG...";
                    
                    var content = _viewModel.SelectedFile.GetContent();
                    byte[] pngData;
                    
                        if (fileName.EndsWith(".ddj"))
                        {
                            // Convert DDJ to PNG
                            pngData = await DDJConversionService.ConvertDDJToImageAsync(content, _viewModel.SelectedFile.Name, System.Drawing.Imaging.ImageFormat.Png);
                        }
                        else if (fileName.EndsWith(".dds"))
                        {
                            // Convert DDS to PNG
                            pngData = await DDJConversionService.ConvertDDSToImageAsync(content, System.Drawing.Imaging.ImageFormat.Png);
                        }
                        else
                        {
                            // For other formats, try direct conversion
                            pngData = await DDJConversionService.ConvertToPNGAsync(content, _viewModel.SelectedFile.Name);
                        }
                    
                    File.WriteAllBytes(saveFileDialog.FileName, pngData);
                    
                    _viewModel.StatusMessage = $"Image converted to PNG: {Path.GetFileName(saveFileDialog.FileName)}";
                    MessageBox.Show($"Image converted successfully!\n\nSaved as: {Path.GetFileName(saveFileDialog.FileName)}\nSize: {FormatBytes(pngData.Length)}", 
                        "Conversion Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to convert to PNG: {ex.Message}", ex);
                MessageBox.Show($"Failed to convert to PNG: {ex.Message}", "Conversion Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                _viewModel.StatusMessage = "PNG conversion failed";
            }
        }


        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.F5)
            {
                Refresh_Click(null, null);
                e.Handled = true;
            }
            else if (e.Key == Key.O && Keyboard.Modifiers == ModifierKeys.Control)
            {
                OpenFile_Click(null, null);
                e.Handled = true;
            }
            
            base.OnKeyDown(e);
        }

        protected override void OnClosed(EventArgs e)
        {
            try
            {
                LoggingService.LogInfo("Application closing");
                
                // Cleanup resources
                _viewModel?.Dispose();
                
                base.OnClosed(e);
            }
            catch (Exception ex)
            {
                LoggingService.LogError("Error during application shutdown", ex);
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                // Save configuration before closing
                ConfigurationService.SaveConfiguration();
                LoggingService.LogInfo("Configuration saved on application close");
            }
            catch (Exception ex)
            {
                LoggingService.LogError("Error saving configuration on close", ex);
            }
        }

        private bool _isDarkTheme = false;

        private void ToggleTheme_Click(object sender, RoutedEventArgs e)
        {
            _isDarkTheme = !_isDarkTheme;
            ApplyTheme(_isDarkTheme);
        }

        private void ApplyTheme(bool isDark)
        {
            var resources = this.Resources;
            
            if (isDark)
            {
                // Apply dark theme
                resources["BackgroundBrush"] = resources["DarkBackgroundBrush"];
                resources["SurfaceBrush"] = resources["DarkSurfaceBrush"];
                resources["BorderBrush"] = resources["DarkBorderBrush"];
                resources["TextBrush"] = resources["DarkTextBrush"];
                resources["SecondaryTextBrush"] = resources["DarkSecondaryTextBrush"];
                resources["AccentBrush"] = resources["DarkAccentBrush"];
                resources["HoverBrush"] = resources["DarkHoverBrush"];
                resources["SelectedBrush"] = resources["DarkSelectedBrush"];
                
                ThemeToggleButton.Content = "☀️ Light";
            }
            else
            {
                // Apply light theme
                resources["BackgroundBrush"] = resources["LightBackgroundBrush"];
                resources["SurfaceBrush"] = resources["LightSurfaceBrush"];
                resources["BorderBrush"] = resources["LightBorderBrush"];
                resources["TextBrush"] = resources["LightTextBrush"];
                resources["SecondaryTextBrush"] = resources["LightSecondaryTextBrush"];
                resources["AccentBrush"] = resources["LightAccentBrush"];
                resources["HoverBrush"] = resources["LightHoverBrush"];
                resources["SelectedBrush"] = resources["LightSelectedBrush"];
                
                ThemeToggleButton.Content = "🌙 Dark";
            }
        }

        private async void LoadImagePreview_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedFile == null)
            {
                MessageBox.Show("Please select an image file to preview.", "No File Selected", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _viewModel.StatusMessage = "Loading image preview...";
                ImageStatusText.Text = "Loading image preview...";
                ImageStatusText.Visibility = Visibility.Visible;
                ImagePreview.Visibility = Visibility.Collapsed;

                var content = _viewModel.SelectedFile.GetContent();
                var fileName = _viewModel.SelectedFile.Name.ToLowerInvariant();
                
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
                    bitmapImage = await Task.Run(() => NativeImageService.LoadImage(content, fileName));
                }

                if (bitmapImage != null)
                {
                    ImagePreview.Source = bitmapImage;
                    ImagePreview.Visibility = Visibility.Visible;
                    ImageStatusText.Visibility = Visibility.Collapsed;
                    _viewModel.StatusMessage = $"Image preview loaded: {_viewModel.SelectedFile.Name}";
                }
                else
                {
                    ImageStatusText.Text = "Failed to load image preview. This format may not be supported.";
                    ImageStatusText.Visibility = Visibility.Visible;
                    ImagePreview.Visibility = Visibility.Collapsed;
                    _viewModel.StatusMessage = "Image preview failed";
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to load image preview: {ex.Message}", ex);
                ImageStatusText.Text = $"Error loading image: {ex.Message}";
                ImageStatusText.Visibility = Visibility.Visible;
                ImagePreview.Visibility = Visibility.Collapsed;
                _viewModel.StatusMessage = "Image preview failed";
            }
        }

        private void RefreshImagePreview_Click(object sender, RoutedEventArgs e)
        {
            LoadImagePreview_Click(sender, e);
        }

        private async void SaveImagePreview_Click(object sender, RoutedEventArgs e)
        {
            if (ImagePreview.Source == null)
            {
                MessageBox.Show("No image preview to save. Please load an image first.", "No Image", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Title = "Save Image As",
                    FileName = Path.GetFileNameWithoutExtension(_viewModel.SelectedFile?.Name ?? "image") + ".png",
                    Filter = "PNG Files (*.png)|*.png|JPEG Files (*.jpg)|*.jpg|All Files (*.*)|*.*"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    _viewModel.StatusMessage = "Saving image...";
                    
                    // Convert BitmapImage to file
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create((BitmapSource)ImagePreview.Source));
                    
                    using (var fileStream = new FileStream(saveFileDialog.FileName, FileMode.Create))
                    {
                        encoder.Save(fileStream);
                    }
                    
                    _viewModel.StatusMessage = $"Image saved: {Path.GetFileName(saveFileDialog.FileName)}";
                    MessageBox.Show($"Image saved successfully!\n\nSaved as: {Path.GetFileName(saveFileDialog.FileName)}", 
                        "Save Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to save image: {ex.Message}", ex);
                MessageBox.Show($"Failed to save image: {ex.Message}", "Save Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                _viewModel.StatusMessage = "Image save failed";
            }
        }

        private async void LoadGallery_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedFolder == null)
            {
                MessageBox.Show("Please select a folder to load gallery.", "No Folder Selected", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _viewModel.StatusMessage = "Loading gallery...";
                await _viewModel.LoadGalleryAsync();
                _viewModel.StatusMessage = "Gallery loaded successfully";
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to load gallery: {ex.Message}", ex);
                MessageBox.Show($"Failed to load gallery: {ex.Message}", "Gallery Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                _viewModel.StatusMessage = "Gallery loading failed";
            }
        }

        private void RefreshGallery_Click(object sender, RoutedEventArgs e)
        {
            LoadGallery_Click(sender, e);
        }

        private void GalleryImage_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Image image && image.DataContext is GalleryImageViewModel galleryItem)
            {
                // Find the corresponding file and select it
                var file = FindFileByName(galleryItem.FileName);
                if (file != null)
                {
                    _viewModel.SelectedFile = file;
                    _viewModel.SelectedFolder = null;
                    
                    // Switch to Image View tab
                    var tabControl = FindName("TabControl") as TabControl;
                    if (tabControl != null)
                    {
                        for (int i = 0; i < tabControl.Items.Count; i++)
                        {
                            if (tabControl.Items[i] is TabItem tab && tab.Header.ToString().Contains("Image View"))
                            {
                                tabControl.SelectedIndex = i;
                                break;
                            }
                        }
                    }
                }
            }
        }

        private FileItemViewModel FindFileByName(string fileName)
        {
            return FindFileInFolders(_viewModel.RootFolders, fileName);
        }

        private FileItemViewModel FindFileInFolders(ObservableCollection<FolderItemViewModel> folders, string fileName)
        {
            foreach (var folder in folders)
            {
                foreach (var child in folder.Children)
                {
                    if (child is FileItemViewModel file && file.Name == fileName)
                    {
                        return file;
                    }
                    else if (child is FolderItemViewModel subfolder)
                    {
                        var found = FindFileInFolders(new ObservableCollection<FolderItemViewModel> { subfolder }, fileName);
                        if (found != null) return found;
                    }
                }
            }
            return null;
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

        private void ClearSearch_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.SearchText = string.Empty;
            SearchTextBox.Focus();
        }
    }

}
