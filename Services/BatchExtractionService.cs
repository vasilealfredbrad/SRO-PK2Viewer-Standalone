using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SRO.PK2API;

namespace SRO.PK2Viewer.Services
{
    /// <summary>
    /// Professional batch extraction service for PK2 files and folders
    /// </summary>
    public class BatchExtractionService
    {
        public event EventHandler<ExtractionProgressEventArgs> ProgressChanged;
        public event EventHandler<ExtractionCompletedEventArgs> ExtractionCompleted;

        /// <summary>
        /// Extract entire folder with all subfolders and files
        /// </summary>
        public async Task<ExtractionResult> ExtractFolderAsync(Pk2Folder folder, string destinationPath, bool preserveStructure = true)
        {
            var result = new ExtractionResult
            {
                StartTime = DateTime.Now,
                SourcePath = folder.GetFullPath(),
                DestinationPath = destinationPath
            };

            try
            {
                await Task.Run(() => ExtractFolderRecursive(folder, destinationPath, preserveStructure, result));
                
                result.EndTime = DateTime.Now;
                result.Success = true;
                result.Status = $"Successfully extracted {result.FilesExtracted} files from {result.FoldersCreated} folders";
            }
            catch (Exception ex)
            {
                result.EndTime = DateTime.Now;
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.Status = $"Extraction failed: {ex.Message}";
            }

            ExtractionCompleted?.Invoke(this, new ExtractionCompletedEventArgs(result));
            return result;
        }

        /// <summary>
        /// Extract multiple selected files
        /// </summary>
        public async Task<ExtractionResult> ExtractFilesAsync(IEnumerable<Pk2File> files, string destinationPath)
        {
            var result = new ExtractionResult
            {
                StartTime = DateTime.Now,
                DestinationPath = destinationPath
            };

            try
            {
                await Task.Run(() => ExtractFiles(files, destinationPath, result));
                
                result.EndTime = DateTime.Now;
                result.Success = true;
                result.Status = $"Successfully extracted {result.FilesExtracted} files";
            }
            catch (Exception ex)
            {
                result.EndTime = DateTime.Now;
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.Status = $"Extraction failed: {ex.Message}";
            }

            ExtractionCompleted?.Invoke(this, new ExtractionCompletedEventArgs(result));
            return result;
        }

        /// <summary>
        /// Extract all files of specific types
        /// </summary>
        public async Task<ExtractionResult> ExtractByFileTypesAsync(Pk2Folder rootFolder, string[] fileExtensions, string destinationPath, bool preserveStructure = true)
        {
            var result = new ExtractionResult
            {
                StartTime = DateTime.Now,
                SourcePath = rootFolder.GetFullPath(),
                DestinationPath = destinationPath
            };

            try
            {
                var files = CollectFilesByExtensions(rootFolder, fileExtensions);
                await Task.Run(() => ExtractFiles(files, destinationPath, result, preserveStructure));
                
                result.EndTime = DateTime.Now;
                result.Success = true;
                result.Status = $"Successfully extracted {result.FilesExtracted} files of types: {string.Join(", ", fileExtensions)}";
            }
            catch (Exception ex)
            {
                result.EndTime = DateTime.Now;
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.Status = $"Extraction failed: {ex.Message}";
            }

            ExtractionCompleted?.Invoke(this, new ExtractionCompletedEventArgs(result));
            return result;
        }

        private void ExtractFolderRecursive(Pk2Folder folder, string destinationPath, bool preserveStructure, ExtractionResult result)
        {
            // Create folder if it doesn't exist
            if (!Directory.Exists(destinationPath))
            {
                Directory.CreateDirectory(destinationPath);
                result.FoldersCreated++;
            }

            // Extract all files in current folder
            foreach (var file in folder.Files.Values)
            {
                try
                {
                    var filePath = preserveStructure 
                        ? Path.Combine(destinationPath, file.Name)
                        : Path.Combine(destinationPath, Path.GetFileName(file.Name));

                    var content = file.GetContent();
                    File.WriteAllBytes(filePath, content);
                    result.FilesExtracted++;
                    result.TotalBytesExtracted += content.Length;

                    // Report progress
                    ProgressChanged?.Invoke(this, new ExtractionProgressEventArgs
                    {
                        CurrentFile = file.Name,
                        FilesProcessed = result.FilesExtracted,
                        TotalFiles = result.TotalFiles,
                        BytesProcessed = result.TotalBytesExtracted,
                        Percentage = result.TotalFiles > 0 ? (result.FilesExtracted * 100) / result.TotalFiles : 0
                    });
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"Failed to extract {file.Name}: {ex.Message}");
                }
            }

            // Recursively extract subfolders
            foreach (var subFolder in folder.Folders.Values)
            {
                var subFolderPath = preserveStructure 
                    ? Path.Combine(destinationPath, subFolder.Name)
                    : destinationPath;

                ExtractFolderRecursive(subFolder, subFolderPath, preserveStructure, result);
            }
        }

        private void ExtractFiles(IEnumerable<Pk2File> files, string destinationPath, ExtractionResult result, bool preserveStructure = true)
        {
            if (!Directory.Exists(destinationPath))
            {
                Directory.CreateDirectory(destinationPath);
                result.FoldersCreated++;
            }

            foreach (var file in files)
            {
                try
                {
                    var filePath = preserveStructure 
                        ? Path.Combine(destinationPath, file.Name)
                        : Path.Combine(destinationPath, Path.GetFileName(file.Name));

                    var content = file.GetContent();
                    File.WriteAllBytes(filePath, content);
                    result.FilesExtracted++;
                    result.TotalBytesExtracted += content.Length;

                    // Report progress
                    ProgressChanged?.Invoke(this, new ExtractionProgressEventArgs
                    {
                        CurrentFile = file.Name,
                        FilesProcessed = result.FilesExtracted,
                        TotalFiles = result.TotalFiles,
                        BytesProcessed = result.TotalBytesExtracted,
                        Percentage = result.TotalFiles > 0 ? (result.FilesExtracted * 100) / result.TotalFiles : 0
                    });
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"Failed to extract {file.Name}: {ex.Message}");
                }
            }
        }

        private List<Pk2File> CollectFilesByExtensions(Pk2Folder folder, string[] extensions)
        {
            var files = new List<Pk2File>();
            CollectFilesByExtensionsRecursive(folder, extensions, files);
            return files;
        }

        private void CollectFilesByExtensionsRecursive(Pk2Folder folder, string[] extensions, List<Pk2File> files)
        {
            foreach (var file in folder.Files.Values)
            {
                var extension = Path.GetExtension(file.Name)?.ToLowerInvariant();
                if (extensions.Any(ext => ext.ToLowerInvariant() == extension))
                {
                    files.Add(file);
                }
            }

            foreach (var subFolder in folder.Folders.Values)
            {
                CollectFilesByExtensionsRecursive(subFolder, extensions, files);
            }
        }

        /// <summary>
        /// Get folder statistics
        /// </summary>
        public FolderStatistics GetFolderStatistics(Pk2Folder folder)
        {
            var stats = new FolderStatistics();
            CalculateFolderStatistics(folder, stats);
            return stats;
        }

        private void CalculateFolderStatistics(Pk2Folder folder, FolderStatistics stats)
        {
            stats.TotalFiles += folder.Files.Count;
            stats.TotalFolders += folder.Folders.Count;

            foreach (var file in folder.Files.Values)
            {
                try
                {
                    var content = file.GetContent();
                    stats.TotalSize += content.Length;
                }
                catch
                {
                    // Skip files that can't be read
                }
            }

            foreach (var subFolder in folder.Folders.Values)
            {
                CalculateFolderStatistics(subFolder, stats);
            }
        }
    }

    public class ExtractionResult
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan Duration => EndTime - StartTime;
        public string SourcePath { get; set; }
        public string DestinationPath { get; set; }
        public bool Success { get; set; }
        public string Status { get; set; }
        public string ErrorMessage { get; set; }
        public int FilesExtracted { get; set; }
        public int FoldersCreated { get; set; }
        public long TotalBytesExtracted { get; set; }
        public int TotalFiles { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }

    public class FolderStatistics
    {
        public int TotalFiles { get; set; }
        public int TotalFolders { get; set; }
        public long TotalSize { get; set; }
        public string FormattedSize => FormatBytes(TotalSize);
        public int FileCount => TotalFiles;
        public int FolderCount => TotalFolders;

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
    }

    public class ExtractionProgressEventArgs : EventArgs
    {
        public string CurrentFile { get; set; }
        public int FilesProcessed { get; set; }
        public int TotalFiles { get; set; }
        public long BytesProcessed { get; set; }
        public int Percentage { get; set; }
    }

    public class ExtractionCompletedEventArgs : EventArgs
    {
        public ExtractionResult Result { get; }

        public ExtractionCompletedEventArgs(ExtractionResult result)
        {
            Result = result;
        }
    }
}
