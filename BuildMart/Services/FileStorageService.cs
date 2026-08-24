using Microsoft.AspNetCore.Http;

namespace BuildMart.Services
{
    public interface IFileStorageService
    {
        /// <summary>
        /// Validates and saves an uploaded image, returning the public relative URL
        /// (for example /uploads/products/3f1c....jpg). Returns null when no file was sent.
        /// </summary>
        Task<string> SaveImageAsync(IFormFile file, string subFolder);

        /// <summary>Deletes a previously stored file from wwwroot. Safe to call with null.</summary>
        void DeleteImage(string relativeUrl);

        /// <summary>Replaces an image: saves the new file and removes the obsolete one.</summary>
        Task<string> ReplaceImageAsync(IFormFile newFile, string existingRelativeUrl, string subFolder);

        /// <summary>Validation helper exposed so controllers can add model errors.</summary>
        string ValidateImage(IFormFile file);
    }

    /// <summary>
    /// Handles the physical part of Image CRUD: upload, replace and delete under wwwroot/uploads/*.
    /// Unique file names are generated with a GUID so uploads never overwrite each other.
    /// </summary>
    public class FileStorageService : IFileStorageService
    {
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private static readonly string[] AllowedContentTypes =
            { "image/jpeg", "image/png", "image/webp", "image/gif" };
        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<FileStorageService> _logger;

        public FileStorageService(IWebHostEnvironment environment, ILogger<FileStorageService> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        public string ValidateImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return null;
            }

            if (file.Length > MaxFileSizeBytes)
            {
                return "The image size must not exceed 5 MB.";
            }

            var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
            if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
            {
                return "Only JPG, JPEG, PNG, WEBP and GIF image files are allowed.";
            }

            if (!AllowedContentTypes.Contains(file.ContentType?.ToLowerInvariant()))
            {
                return "The uploaded file is not a valid image.";
            }

            return null;
        }

        public async Task<string> SaveImageAsync(IFormFile file, string subFolder)
        {
            if (file == null || file.Length == 0)
            {
                return null;
            }

            var validationError = ValidateImage(file);
            if (validationError != null)
            {
                throw new InvalidOperationException(validationError);
            }

            var webRoot = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var targetFolder = Path.Combine(webRoot, "uploads", subFolder);
            Directory.CreateDirectory(targetFolder);

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var uniqueName = $"{Guid.NewGuid():N}{extension}";
            var absolutePath = Path.Combine(targetFolder, uniqueName);

            await using (var stream = new FileStream(absolutePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            _logger.LogInformation("Image uploaded to {Path}", absolutePath);
            return $"/uploads/{subFolder}/{uniqueName}";
        }

        public void DeleteImage(string relativeUrl)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl))
            {
                return;
            }

            // Only delete files that this application produced under /uploads/.
            if (!relativeUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                var webRoot = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var absolutePath = Path.Combine(webRoot, relativeUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                if (File.Exists(absolutePath))
                {
                    File.Delete(absolutePath);
                    _logger.LogInformation("Obsolete image deleted: {Path}", absolutePath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not delete image {Url}", relativeUrl);
            }
        }

        public async Task<string> ReplaceImageAsync(IFormFile newFile, string existingRelativeUrl, string subFolder)
        {
            if (newFile == null || newFile.Length == 0)
            {
                return existingRelativeUrl;
            }

            var newUrl = await SaveImageAsync(newFile, subFolder);
            if (!string.IsNullOrEmpty(newUrl))
            {
                DeleteImage(existingRelativeUrl);
            }

            return newUrl;
        }
    }
}