using System;
using System.IO;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Threading.Tasks;

namespace SRO.PK2Viewer.Services
{
    /// <summary>
    /// Native image processing service for SRO file formats
    /// </summary>
    public static class NativeImageService
    {
        /// <summary>
        /// Load image from byte array with format detection
        /// </summary>
        public static async Task<BitmapImage> LoadImageAsync(byte[] imageData, string fileName)
        {
            if (imageData == null || imageData.Length == 0)
                return null;

            try
            {
                var extension = Path.GetExtension(fileName)?.ToLowerInvariant();
                
                // Handle different image formats
                switch (extension)
                {
                    case ".dds":
                    case ".ddj":
                        return await LoadDdsImageAsync(imageData);
                    case ".tga":
                        return LoadTgaImage(imageData);
                    case ".bmp":
                    case ".png":
                    case ".jpg":
                    case ".jpeg":
                    case ".gif":
                    case ".ico":
                        return LoadStandardImage(imageData);
                    default:
                        return LoadStandardImage(imageData);
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to load image {fileName}: {ex.Message}", ex);
                return null;
            }
        }

        /// <summary>
        /// Load image from byte array with format detection (synchronous version for backward compatibility)
        /// </summary>
        public static BitmapImage LoadImage(byte[] imageData, string fileName)
        {
            return LoadImageAsync(imageData, fileName).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Load DDS/DDJ image with proper conversion
        /// </summary>
        private static async Task<BitmapImage> LoadDdsImageAsync(byte[] imageData)
        {
            try
            {
                // Try to detect if it's DDJ format
                if (IsDDJFormat(imageData))
                {
                    return await LoadDDJImageAsync(imageData);
                }
                else
                {
                    return await LoadDDSImageAsync(imageData);
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to load DDS/DDJ image: {ex.Message}", ex);
                return CreatePlaceholderImage("DDS/DDJ format not yet supported");
            }
        }

            /// <summary>
            /// Check if data is DDJ format
            /// </summary>
            private static bool IsDDJFormat(byte[] data)
            {
                return ImageConverterLibrary.IsDDJFormat(data);
            }

            /// <summary>
            /// Load DDJ image by converting to DDS first
            /// </summary>
            private static async Task<BitmapImage> LoadDDJImageAsync(byte[] ddjData)
            {
                try
                {
                    // Convert DDJ to DDS
                    var ddsData = ImageConverterLibrary.ConvertDDJToDDS(ddjData);
                    
                    // Convert DDS to PNG using the new method
                    var pngData = await ImageConverterLibrary.ConvertDDSToImageAsync(ddsData, System.Drawing.Imaging.ImageFormat.Png);
                    
                    // Load PNG as BitmapImage
                    return LoadStandardImage(pngData);
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"Failed to load DDJ image: {ex.Message}", ex);
                    return CreatePlaceholderImage("DDJ conversion failed");
                }
            }

        /// <summary>
        /// Load DDS image
        /// </summary>
        private static async Task<BitmapImage> LoadDDSImageAsync(byte[] ddsData)
        {
            try
            {
                // Convert DDS to PNG using the new method
                var pngData = await ImageConverterLibrary.ConvertDDSToImageAsync(ddsData, System.Drawing.Imaging.ImageFormat.Png);
                
                // Load PNG as BitmapImage
                return LoadStandardImage(pngData);
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to load DDS image: {ex.Message}", ex);
                return CreatePlaceholderImage("DDS format not yet supported");
            }
        }

        /// <summary>
        /// Load TGA image
        /// </summary>
        private static BitmapImage LoadTgaImage(byte[] imageData)
        {
            try
            {
                // For now, try to load as standard image
                // In the future, we can add proper TGA parsing
                return LoadStandardImage(imageData);
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Failed to load TGA image: {ex.Message}", ex);
                return CreatePlaceholderImage("TGA format not yet supported");
            }
        }

        /// <summary>
        /// Load standard image formats (BMP, PNG, JPG, etc.)
        /// </summary>
        private static BitmapImage LoadStandardImage(byte[] imageData)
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

        /// <summary>
        /// Create placeholder image for unsupported formats
        /// </summary>
        private static BitmapImage CreatePlaceholderImage(string message)
        {
            // Create a simple placeholder bitmap
            var bitmap = new WriteableBitmap(200, 100, 96, 96, PixelFormats.Bgra32, null);
            bitmap.Freeze();
            
            // Convert WriteableBitmap to BitmapImage
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            
            using (var stream = new MemoryStream())
            {
                encoder.Save(stream);
                stream.Position = 0;
                
                var bitmapImage = new BitmapImage();
                bitmapImage.BeginInit();
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.StreamSource = stream;
                bitmapImage.EndInit();
                bitmapImage.Freeze();
                return bitmapImage;
            }
        }

        /// <summary>
        /// Check if file can be viewed as image
        /// </summary>
        public static bool CanViewAsImage(string fileName)
        {
            var extension = Path.GetExtension(fileName)?.ToLowerInvariant();
            return extension == ".dds" || extension == ".ddj" || extension == ".tga" || 
                   extension == ".bmp" || extension == ".png" || extension == ".jpg" || 
                   extension == ".jpeg" || extension == ".gif" || extension == ".ico";
        }

        /// <summary>
        /// Get image format description
        /// </summary>
        public static string GetImageFormatDescription(string fileName)
        {
            var extension = Path.GetExtension(fileName)?.ToLowerInvariant();
            return extension switch
            {
                ".dds" => "DirectDraw Surface (DDS) - Compressed texture format",
                ".ddj" => "Silkroad DDJ - Compressed DDS variant",
                ".tga" => "Truevision TGA - Uncompressed image format",
                ".bmp" => "Windows Bitmap - Uncompressed image format",
                ".png" => "Portable Network Graphics - Lossless compressed",
                ".jpg" => "JPEG - Lossy compressed image",
                ".jpeg" => "JPEG - Lossy compressed image",
                ".gif" => "Graphics Interchange Format - Animated images",
                ".ico" => "Windows Icon - Multi-size icon format",
                _ => "Unknown image format"
            };
        }
    }
}
