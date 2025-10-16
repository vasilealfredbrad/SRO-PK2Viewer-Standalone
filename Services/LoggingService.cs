using System;
using System.IO;
using System.Text;

namespace SRO.PK2Viewer.Services
{
    /// <summary>
    /// Service for application logging
    /// </summary>
    public static class LoggingService
    {
        private static readonly string LogFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SRO.PK2Viewer.log");
        private static readonly object LockObject = new object();

        public static void LogInfo(string message)
        {
            Log("INFO", message);
        }

        public static void LogWarning(string message)
        {
            Log("WARN", message);
        }

        public static void LogError(string message, Exception ex = null)
        {
            var errorMessage = ex != null ? $"{message}\nException: {ex}\nStack Trace: {ex.StackTrace}" : message;
            Log("ERROR", errorMessage);
        }

        public static void LogDebug(string message)
        {
            Log("DEBUG", message);
        }

        private static void Log(string level, string message)
        {
            try
            {
                lock (LockObject)
                {
                    var logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}\n";
                    File.AppendAllText(LogFilePath, logEntry, Encoding.UTF8);
                }
            }
            catch
            {
                // Silently fail if logging fails
            }
        }

        public static void ClearLog()
        {
            try
            {
                lock (LockObject)
                {
                    if (File.Exists(LogFilePath))
                    {
                        File.Delete(LogFilePath);
                    }
                }
            }
            catch
            {
                // Silently fail if clearing fails
            }
        }
    }
}
