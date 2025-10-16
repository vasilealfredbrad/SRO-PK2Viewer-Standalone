using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SRO.PK2API;
using SRO.PK2Viewer.Services;
using SRO.PK2Viewer.ViewModels;

namespace SRO.PK2Viewer.Views
{
    public partial class BatchExtractionDialog : Window, INotifyPropertyChanged
    {
        private readonly BatchExtractionService _extractionService;
        private readonly Pk2Folder _rootFolder;
        private readonly List<object> _selectedItems;
        private bool _isExtracting = false;

        public BatchExtractionDialog(Pk2Folder rootFolder, List<object> selectedItems)
        {
            InitializeComponent();
            DataContext = this;
            
            _extractionService = new BatchExtractionService();
            _rootFolder = rootFolder;
            _selectedItems = selectedItems ?? new List<object>();

            // Subscribe to events
            _extractionService.ProgressChanged += OnProgressChanged;
            _extractionService.ExtractionCompleted += OnExtractionCompleted;

            // Initialize UI
            InitializeUI();
        }

        private void InitializeUI()
        {
            DestinationPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            UpdateStatistics();
            UpdateStatus("Ready to extract files");
        }

        #region Properties

        private string _destinationPath;
        public string DestinationPath
        {
            get => _destinationPath;
            set => SetProperty(ref _destinationPath, value);
        }

        private int _fileCount;
        public int FileCount
        {
            get => _fileCount;
            set => SetProperty(ref _fileCount, value);
        }

        private int _folderCount;
        public int FolderCount
        {
            get => _folderCount;
            set => SetProperty(ref _folderCount, value);
        }

        private string _totalSize;
        public string TotalSize
        {
            get => _totalSize;
            set => SetProperty(ref _totalSize, value);
        }

        private int _selectedCount;
        public int SelectedCount
        {
            get => _selectedCount;
            set => SetProperty(ref _selectedCount, value);
        }

        private string _progressText = "Ready";
        public string ProgressText
        {
            get => _progressText;
            set => SetProperty(ref _progressText, value);
        }

        private int _progressPercentage;
        public int ProgressPercentage
        {
            get => _progressPercentage;
            set => SetProperty(ref _progressPercentage, value);
        }

        private string _progressDetails;
        public string ProgressDetails
        {
            get => _progressDetails;
            set => SetProperty(ref _progressDetails, value);
        }

        private string _statusMessage = "Ready";
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        private string _currentTime;
        public string CurrentTime
        {
            get => _currentTime;
            set => SetProperty(ref _currentTime, value);
        }

        #endregion

        private void UpdateStatistics()
        {
            try
            {
                var stats = _extractionService.GetFolderStatistics(_rootFolder);
                FileCount = stats.FileCount;
                FolderCount = stats.FolderCount;
                TotalSize = stats.FormattedSize;
                SelectedCount = _selectedItems.Count;
                CurrentTime = DateTime.Now.ToString("HH:mm:ss");
            }
            catch (Exception ex)
            {
                LogMessage($"Error updating statistics: {ex.Message}");
            }
        }

        private void BrowseDestination_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Select Destination Folder",
                InitialDirectory = DestinationPath
            };

            if (dialog.ShowDialog() == true)
            {
                DestinationPath = dialog.FolderName;
            }
        }

        private async void StartExtraction_Click(object sender, RoutedEventArgs e)
        {
            if (_isExtracting) return;

            if (string.IsNullOrEmpty(DestinationPath) || !Directory.Exists(DestinationPath))
            {
                MessageBox.Show("Please select a valid destination folder.", "Invalid Destination", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _isExtracting = true;
            StartButton.IsEnabled = false;
            CancelButton.Content = "⏹️ Stop";
            ProgressPercentage = 0;
            ProgressText = "Starting extraction...";
            LogMessage("=== Extraction Started ===");

            try
            {
                ExtractionResult result = null;

                if (ExtractSelected.IsChecked == true)
                {
                    result = await ExtractSelectedItems();
                }
                else if (ExtractFolder.IsChecked == true)
                {
                    result = await ExtractEntireFolder();
                }
                else if (ExtractByType.IsChecked == true)
                {
                    result = await ExtractByFileTypes();
                }

                if (result != null)
                {
                    LogMessage($"=== Extraction Completed ===");
                    LogMessage($"Status: {result.Status}");
                    LogMessage($"Files extracted: {result.FilesExtracted}");
                    LogMessage($"Folders created: {result.FoldersCreated}");
                    LogMessage($"Total size: {FormatBytes(result.TotalBytesExtracted)}");
                    LogMessage($"Duration: {result.Duration.TotalSeconds:F1} seconds");

                    if (result.Errors.Any())
                    {
                        LogMessage($"Errors: {result.Errors.Count}");
                        foreach (var error in result.Errors.Take(10))
                        {
                            LogMessage($"  - {error}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogMessage($"Extraction failed: {ex.Message}");
                MessageBox.Show($"Extraction failed: {ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _isExtracting = false;
                StartButton.IsEnabled = true;
                CancelButton.Content = "❌ Cancel";
                UpdateStatus("Extraction completed");
            }
        }

        private async Task<ExtractionResult> ExtractSelectedItems()
        {
            var files = _selectedItems.OfType<FileItemViewModel>().Select(f => f.GetPk2File()).ToList();
            var folders = _selectedItems.OfType<FolderItemViewModel>().Select(f => f.GetPk2Folder()).ToList();

            if (files.Any())
            {
                return await _extractionService.ExtractFilesAsync(files.AsEnumerable(), DestinationPath);
            }
            else if (folders.Any())
            {
                var results = new List<ExtractionResult>();
                foreach (var folder in folders)
                {
                    var folderPath = Path.Combine(DestinationPath, folder.Name);
                    var result = await _extractionService.ExtractFolderAsync(folder, folderPath, PreserveStructure.IsChecked == true);
                    results.Add(result);
                }
                return CombineResults(results);
            }

            return new ExtractionResult { Success = false, ErrorMessage = "No valid items selected" };
        }

        private async Task<ExtractionResult> ExtractEntireFolder()
        {
            return await _extractionService.ExtractFolderAsync(_rootFolder, DestinationPath, PreserveStructure.IsChecked == true);
        }

        private async Task<ExtractionResult> ExtractByFileTypes()
        {
            var extensions = GetSelectedFileExtensions();
            return await _extractionService.ExtractByFileTypesAsync(_rootFolder, extensions, DestinationPath, PreserveStructure.IsChecked == true);
        }

        private string[] GetSelectedFileExtensions()
        {
            var extensions = new List<string>();

            if (ExtractImages.IsChecked == true)
                extensions.AddRange(new[] { ".dds", ".ddj", ".tga", ".bmp", ".png", ".jpg", ".jpeg", ".gif" });
            
            if (ExtractModels.IsChecked == true)
                extensions.AddRange(new[] { ".msh", ".ani", ".3ds", ".obj", ".fbx", ".dae" });
            
            if (ExtractTextures.IsChecked == true)
                extensions.AddRange(new[] { ".dds", ".ddj" });
            
            if (ExtractSounds.IsChecked == true)
                extensions.AddRange(new[] { ".wav", ".mp3", ".ogg", ".wma" });
            
            if (ExtractData.IsChecked == true)
                extensions.AddRange(new[] { ".dat", ".txt", ".xml", ".json", ".csv" });

            if (ExtractAll.IsChecked == true)
            {
                // Extract all files
                return new string[0];
            }

            return extensions.Distinct().ToArray();
        }

        private ExtractionResult CombineResults(List<ExtractionResult> results)
        {
            var combined = new ExtractionResult
            {
                Success = results.All(r => r.Success),
                FilesExtracted = results.Sum(r => r.FilesExtracted),
                FoldersCreated = results.Sum(r => r.FoldersCreated),
                TotalBytesExtracted = results.Sum(r => r.TotalBytesExtracted),
                Errors = results.SelectMany(r => r.Errors).ToList()
            };

            if (combined.Success)
            {
                combined.Status = $"Successfully extracted {combined.FilesExtracted} files from {combined.FoldersCreated} folders";
            }
            else
            {
                combined.Status = $"Extraction completed with {combined.Errors.Count} errors";
            }

            return combined;
        }

        private void CancelExtraction_Click(object sender, RoutedEventArgs e)
        {
            if (_isExtracting)
            {
                // TODO: Implement cancellation
                _isExtracting = false;
                StartButton.IsEnabled = true;
                CancelButton.Content = "❌ Cancel";
                LogMessage("Extraction cancelled by user");
                UpdateStatus("Extraction cancelled");
            }
            else
            {
                Close();
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void OnProgressChanged(object sender, ExtractionProgressEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                ProgressPercentage = e.Percentage;
                ProgressText = $"Extracting: {e.CurrentFile}";
                ProgressDetails = $"Files: {e.FilesProcessed}/{e.TotalFiles} | Size: {FormatBytes(e.BytesProcessed)}";
                UpdateStatus($"Extracting {e.FilesProcessed}/{e.TotalFiles} files...");
            });
        }

        private void OnExtractionCompleted(object sender, ExtractionCompletedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                ProgressPercentage = 100;
                ProgressText = "Extraction completed";
                UpdateStatus($"Completed: {e.Result.FilesExtracted} files extracted");
            });
        }

        private void LogMessage(string message)
        {
            Dispatcher.Invoke(() =>
            {
                var timestamp = DateTime.Now.ToString("HH:mm:ss");
                LogText.Text += $"[{timestamp}] {message}\n";
                // Auto-scroll to bottom
                var scrollViewer = (ScrollViewer)LogText.Parent;
                scrollViewer.ScrollToEnd();
            });
        }

        private void UpdateStatus(string message)
        {
            StatusMessage = message;
            CurrentTime = DateTime.Now.ToString("HH:mm:ss");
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

        #region INotifyPropertyChanged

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

        #endregion
    }
}
