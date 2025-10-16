using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace SRO.PK2Viewer.Services
{
    /// <summary>
    /// Professional DDJ/DDS conversion service for SRO image formats
    /// Now using the integrated ImageConverterLibrary
    /// </summary>
    public static class DDJConversionService
    {
        /// <summary>
        /// Convert DDJ to DDS format
        /// </summary>
        public static byte[] ConvertDDJToDDS(byte[] ddjData)
        {
            return ImageConverterLibrary.ConvertDDJToDDS(ddjData);
        }

        /// <summary>
        /// Convert DDS to DDJ format
        /// </summary>
        public static async Task<byte[]> ConvertDDSToDDJAsync(byte[] ddsData)
        {
            return await ImageConverterLibrary.ConvertToDDJAsync(ddsData, "temp.dds");
        }

        /// <summary>
        /// Convert DDJ to standard image format (PNG)
        /// </summary>
        public static async Task<byte[]> ConvertDDJToImageAsync(byte[] ddjData, string fileName, ImageFormat outputFormat)
        {
            return await ImageConverterLibrary.ConvertDDJToImageAsync(ddjData, outputFormat);
        }

        /// <summary>
        /// Convert DDS to standard image format (PNG)
        /// </summary>
        public static async Task<byte[]> ConvertDDSToImageAsync(byte[] ddsData, ImageFormat outputFormat)
        {
            return await ImageConverterLibrary.ConvertDDSToImageAsync(ddsData, outputFormat);
        }

        /// <summary>
        /// Convert any image to PNG format
        /// </summary>
        public static async Task<byte[]> ConvertToPNGAsync(byte[] imageData, string fileName)
        {
            return await ImageConverterLibrary.ConvertToPNGAsync(imageData, fileName);
        }

        /// <summary>
        /// Check if data is DDJ format
        /// </summary>
        public static bool IsDDJFormat(byte[] data)
        {
            return ImageConverterLibrary.IsDDJFormat(data);
        }

        /// <summary>
        /// Check if data is DDS format
        /// </summary>
        public static bool IsDDSFormat(byte[] data)
        {
            return ImageConverterLibrary.IsDDSFormat(data);
        }

        /// <summary>
        /// Convert DDS to DDJ (synchronous version for backward compatibility)
        /// </summary>
        public static byte[] ConvertDDSToDDJ(byte[] ddsData)
        {
            try
            {
                // Use ConfigureAwait(false) to avoid deadlock potential
                return ConvertDDSToDDJAsync(ddsData).ConfigureAwait(false).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to convert DDS to DDJ: {ex.Message}", ex);
                throw;
            }
        }
    }
}