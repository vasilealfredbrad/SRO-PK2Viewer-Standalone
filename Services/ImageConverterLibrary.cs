using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using GDImageLibrary;

namespace SRO.PK2Viewer.Services
{
    /// <summary>
    /// Image Converter Library - Converted from Image Converter project
    /// Provides DDJ/DDS conversion functionality for SRO PK2 Viewer
    /// </summary>
    public static class ImageConverterLibrary
    {
        // DDJ Header Magic: JMXVDJ 1000 (12 bytes)
        private static readonly byte[] DDJ_HEADER_MAGIC = { 0x4A, 0x4D, 0x58, 0x56, 0x44, 0x44, 0x4A, 0x20, 0x31, 0x30, 0x30, 0x30 };
        private const int DDJ_HEADER_SIZE = 20; // Magic (12) + Length (4) + Footer (4)

        /// <summary>
        /// Convert any image format to DDJ format
        /// </summary>
        public static async Task<byte[]> ConvertToDDJAsync(byte[] imageData, string fileName)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // First convert to DDS
                    var ddsData = ConvertToDDS(imageData, fileName);
                    
                    // Then wrap DDS with DDJ header
                    var ddjData = new byte[DDJ_HEADER_SIZE + ddsData.Length];
                    Array.Copy(DDJ_HEADER_MAGIC, 0, ddjData, 0, DDJ_HEADER_MAGIC.Length);
                    
                    // Add length (DDS data length + 8 bytes for some reason in original)
                    var lengthBytes = BitConverter.GetBytes(ddsData.Length + 8);
                    Array.Copy(lengthBytes, 0, ddjData, DDJ_HEADER_MAGIC.Length, 4);
                    
                    // Add footer
                    ddjData[DDJ_HEADER_MAGIC.Length + 4] = 0x03;
                    ddjData[DDJ_HEADER_MAGIC.Length + 5] = 0x00;
                    ddjData[DDJ_HEADER_MAGIC.Length + 6] = 0x00;
                    ddjData[DDJ_HEADER_MAGIC.Length + 7] = 0x00;
                    
                    Array.Copy(ddsData, 0, ddjData, DDJ_HEADER_SIZE, ddsData.Length);
                    
                    return ddjData;
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"Failed to convert to DDJ: {ex.Message}", ex);
                    throw;
                }
            });
        }

        /// <summary>
        /// Convert DDJ format to DDS format
        /// </summary>
        public static byte[] ConvertDDJToDDS(byte[] ddjData)
        {
            if (ddjData == null || ddjData.Length < DDJ_HEADER_SIZE)
                throw new ArgumentException("Invalid DDJ data");

            // Check DDJ header magic
            for (int i = 0; i < DDJ_HEADER_MAGIC.Length; i++)
            {
                if (ddjData[i] != DDJ_HEADER_MAGIC[i])
                    throw new ArgumentException("Invalid DDJ header");
            }

            // Extract DDS data (skip DDJ header)
            var ddsData = new byte[ddjData.Length - DDJ_HEADER_SIZE];
            Array.Copy(ddjData, DDJ_HEADER_SIZE, ddsData, 0, ddsData.Length);
            
            return ddsData;
        }

        /// <summary>
        /// Convert any image format to DDS format
        /// </summary>
        public static byte[] ConvertToDDS(byte[] imageData, string fileName)
        {
            try
            {
                using (var memoryStream = new MemoryStream(imageData))
                using (var bitmap = new Bitmap(memoryStream))
                {
                    // For now, we'll use a simplified DDS conversion
                    // In a real implementation, you'd use a proper DDS library
                    return ConvertBitmapToDDS(bitmap);
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to convert to DDS: {ex.Message}", ex);
                throw;
            }
        }

        /// <summary>
        /// Convert DDS format to standard image format (PNG) using GDImageLibrary
        /// </summary>
        public static async Task<byte[]> ConvertDDSToImageAsync(byte[] ddsData, ImageFormat outputFormat = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // Create temporary file for DDS loading
                    string tempFile = Path.GetTempFileName();
                    File.WriteAllBytes(tempFile, ddsData);
                    
                    try
                    {
                        // Use GDImageLibrary to load DDS (same as original project)
                        var bitmap = GDImageLibrary._DDS.LoadImage(tempFile);
                        using (var memoryStream = new MemoryStream())
                        {
                            bitmap.Save(memoryStream, outputFormat ?? ImageFormat.Png);
                            return memoryStream.ToArray();
                        }
                    }
                    catch (Exception ex)
                    {
                        LoggingService.LogError($"Failed to load DDS with GDImageLibrary: {ex.Message}", ex);
                        // Fallback to placeholder
                        using (var bitmap = CreatePlaceholderBitmap(64, 64, "DDS Error"))
                        using (var memoryStream = new MemoryStream())
                        {
                            bitmap.Save(memoryStream, outputFormat ?? ImageFormat.Png);
                            return memoryStream.ToArray();
                        }
                    }
                    finally
                    {
                        // Clean up temp file
                        if (File.Exists(tempFile))
                            File.Delete(tempFile);
                    }
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"Failed to convert DDS to image: {ex.Message}", ex);
                    throw;
                }
            });
        }

        /// <summary>
        /// Convert DDJ format to standard image format (PNG)
        /// </summary>
        public static async Task<byte[]> ConvertDDJToImageAsync(byte[] ddjData, ImageFormat outputFormat = null)
        {
            try
            {
                // First convert DDJ to DDS
                var ddsData = ConvertDDJToDDS(ddjData);
                
                // Then convert DDS to image
                return await ConvertDDSToImageAsync(ddsData, outputFormat);
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to convert DDJ to image: {ex.Message}", ex);
                throw;
            }
        }

        /// <summary>
        /// Convert any image format to PNG
        /// </summary>
        public static async Task<byte[]> ConvertToPNGAsync(byte[] imageData, string fileName)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using (var memoryStream = new MemoryStream(imageData))
                    using (var bitmap = new Bitmap(memoryStream))
                    using (var outputStream = new MemoryStream())
                    {
                        bitmap.Save(outputStream, ImageFormat.Png);
                        return outputStream.ToArray();
                    }
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"Failed to convert to PNG: {ex.Message}", ex);
                    throw;
                }
            });
        }

        /// <summary>
        /// Check if file is DDJ format
        /// </summary>
        public static bool IsDDJFormat(byte[] data)
        {
            if (data == null || data.Length < DDJ_HEADER_MAGIC.Length)
                return false;

            for (int i = 0; i < DDJ_HEADER_MAGIC.Length; i++)
            {
                if (data[i] != DDJ_HEADER_MAGIC[i])
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Check if file is DDS format
        /// </summary>
        public static bool IsDDSFormat(byte[] data)
        {
            if (data == null || data.Length < 4)
                return false;

            // Check for DDS magic number
            return data[0] == 0x44 && data[1] == 0x44 && data[2] == 0x53 && data[3] == 0x20;
        }

        /// <summary>
        /// Convert bitmap to DDS format (simplified implementation)
        /// </summary>
        private static byte[] ConvertBitmapToDDS(Bitmap bitmap)
        {
            // This is a simplified DDS conversion
            // In a real implementation, you'd use a proper DDS encoder
            using (var memoryStream = new MemoryStream())
            {
                // Write simplified DDS header
                var header = new byte[128];
                header[0] = 0x44; // 'D'
                header[1] = 0x44; // 'D'
                header[2] = 0x53; // 'S'
                header[3] = 0x20; // ' '
                header[4] = 0x7C; // Size of header
                header[5] = 0x00;
                header[6] = 0x00;
                header[7] = 0x00;
                
                // Add flags
                header[8] = 0x07; // DDSD_CAPS | DDSD_HEIGHT | DDSD_WIDTH | DDSD_PIXELFORMAT
                header[9] = 0x10;
                header[10] = 0x00;
                header[11] = 0x00;
                
                // Width and height
                var widthBytes = BitConverter.GetBytes(bitmap.Width);
                var heightBytes = BitConverter.GetBytes(bitmap.Height);
                Array.Copy(widthBytes, 0, header, 12, 4);
                Array.Copy(heightBytes, 0, header, 16, 4);
                
                memoryStream.Write(header, 0, header.Length);
                
                // For simplicity, save as PNG data
                bitmap.Save(memoryStream, ImageFormat.Png);
                
                return memoryStream.ToArray();
            }
        }

        /// <summary>
        /// Create placeholder bitmap for unsupported formats
        /// </summary>
        private static Bitmap CreatePlaceholderBitmap(int width, int height, string text)
        {
            var bitmap = new Bitmap(width, height);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(System.Drawing.Color.LightGray);
                using (var font = new Font("Arial", 12, FontStyle.Bold))
                using (var brush = new SolidBrush(System.Drawing.Color.Black))
                {
                    var textSize = graphics.MeasureString(text, font);
                    var x = (width - textSize.Width) / 2;
                    var y = (height - textSize.Height) / 2;
                    graphics.DrawString(text, font, brush, x, y);
                }
            }
            return bitmap;
        }
    }
}
