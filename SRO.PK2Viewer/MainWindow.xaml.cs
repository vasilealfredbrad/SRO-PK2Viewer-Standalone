using System;
using System.IO;
using System.Linq;
using System.Security.Authentication;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
                    var streamTask = System.Threading.Tasks.Task.Run(() =>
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
    }

}
