using System;
using System.IO;
using System.Text;

namespace SRO.PK2Viewer.Services
{
    /// <summary>
    /// Service for managing application configuration
    /// </summary>
    public class ConfigurationService
    {
        private static readonly string ConfigFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
        private static Configuration _configuration;

        public static Configuration GetConfiguration()
        {
            if (_configuration == null)
            {
                LoadConfiguration();
            }
            return _configuration;
        }

        public static void SaveConfiguration()
        {
            try
            {
                if (_configuration != null)
                {
                    var configText = SerializeConfiguration(_configuration);
                    File.WriteAllText(ConfigFilePath, configText, Encoding.UTF8);
                    LoggingService.LogInfo("Configuration saved successfully");
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError("Failed to save configuration", ex);
            }
        }

        private static void LoadConfiguration()
        {
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    var configText = File.ReadAllText(ConfigFilePath, Encoding.UTF8);
                    _configuration = DeserializeConfiguration(configText);
                    LoggingService.LogInfo("Configuration loaded from file");
                }
                else
                {
                    _configuration = new Configuration();
                    LoggingService.LogInfo("Using default configuration");
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError("Failed to load configuration, using defaults", ex);
                _configuration = new Configuration();
            }
        }

        private static string SerializeConfiguration(Configuration config)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# SRO PK2 Viewer Configuration");
            sb.AppendLine($"DefaultGamePath={config.DefaultGamePath}");
            sb.AppendLine($"DefaultPk2Key={config.DefaultPk2Key}");
            sb.AppendLine($"EnableLogging={config.EnableLogging}");
            sb.AppendLine($"AutoLoadLastFile={config.AutoLoadLastFile}");
            sb.AppendLine($"LastOpenedFile={config.LastOpenedFile}");
            sb.AppendLine($"MaxFileSizeForPreview={config.MaxFileSizeForPreview}");
            sb.AppendLine($"ShowFileSizeInTree={config.ShowFileSizeInTree}");
            sb.AppendLine($"Theme={config.Theme}");
            return sb.ToString();
        }

        private static Configuration DeserializeConfiguration(string configText)
        {
            var config = new Configuration();
            
            foreach (var line in configText.Split('\n'))
            {
                var trimmedLine = line.Trim();
                if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith("#"))
                    continue;
                
                var parts = trimmedLine.Split(new char[] { '=' }, 2);
                if (parts.Length != 2) continue;
                
                var key = parts[0].Trim();
                var value = parts[1].Trim();
                
                switch (key)
                {
                    case "DefaultGamePath":
                        config.DefaultGamePath = value;
                        break;
                    case "DefaultPk2Key":
                        config.DefaultPk2Key = value;
                        break;
                    case "EnableLogging":
                        if (bool.TryParse(value, out bool enableLogging))
                            config.EnableLogging = enableLogging;
                        break;
                    case "AutoLoadLastFile":
                        if (bool.TryParse(value, out bool autoLoadLastFile))
                            config.AutoLoadLastFile = autoLoadLastFile;
                        break;
                    case "LastOpenedFile":
                        config.LastOpenedFile = value;
                        break;
                    case "MaxFileSizeForPreview":
                        if (int.TryParse(value, out int maxFileSize))
                            config.MaxFileSizeForPreview = maxFileSize;
                        break;
                    case "ShowFileSizeInTree":
                        if (bool.TryParse(value, out bool showFileSize))
                            config.ShowFileSizeInTree = showFileSize;
                        break;
                    case "Theme":
                        config.Theme = value;
                        break;
                }
            }
            
            return config;
        }
    }

    public class Configuration
    {
        public string DefaultGamePath { get; set; } = @"C:\Program Files (x86)\Silkroad";
        public string DefaultPk2Key { get; set; } = "169841";
        public bool EnableLogging { get; set; } = true;
        public bool AutoLoadLastFile { get; set; } = false;
        public string LastOpenedFile { get; set; } = "";
        public int MaxFileSizeForPreview { get; set; } = 10 * 1024 * 1024; // 10MB
        public bool ShowFileSizeInTree { get; set; } = true;
        public string Theme { get; set; } = "Light";
    }
}
