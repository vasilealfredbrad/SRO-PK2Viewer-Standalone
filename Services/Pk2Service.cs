using System;
using System.IO;
using SRO.PK2API;

namespace SRO.PK2Viewer.Services
{
    /// <summary>
    /// Service for handling PK2 file operations
    /// </summary>
    public class Pk2Service
    {
        private const string DefaultKey = "169841"; // Default SRO key

        public Pk2Stream OpenPk2File(string filePath, bool readOnly = true)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException("File path cannot be null or empty", nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException($"PK2 file not found: {filePath}");

            try
            {
                return new Pk2Stream(filePath, DefaultKey, readOnly);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to open PK2 file: {ex.Message}", ex);
            }
        }

        public bool IsValidPk2File(string filePath)
        {
            try
            {
                using (var stream = OpenPk2File(filePath, true))
                {
                    return stream != null;
                }
            }
            catch
            {
                return false;
            }
        }

        public string[] FindPk2Files(string directoryPath)
        {
            if (string.IsNullOrEmpty(directoryPath) || !Directory.Exists(directoryPath))
                return new string[0];

            try
            {
                return Directory.GetFiles(directoryPath, "*.pk2", SearchOption.AllDirectories);
            }
            catch
            {
                return new string[0];
            }
        }
    }
}
