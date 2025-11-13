using Microsoft.AspNetCore.Hosting;

namespace ResettlementSolution.Services
{
    public interface IFileUploadService
    {
        Task<string?> UploadProfileImageAsync(IFormFile file);
        Task<bool> DeleteProfileImageAsync(string? filePath);
        string GetDefaultProfileImagePath();
    }

    public class FileUploadService : IFileUploadService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
        private const long _maxFileSize = 5 * 1024 * 1024; // 5MB
        private const string _uploadsFolder = "uploads/profiles";

        public FileUploadService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public async Task<string?> UploadProfileImageAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return null;

            // Validate file size
            if (file.Length > _maxFileSize)
                throw new Exception($"File size exceeds maximum allowed size of {_maxFileSize / 1024 / 1024}MB.");

            // Validate file extension
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(extension) || !_allowedExtensions.Contains(extension))
                throw new Exception($"Invalid file type. Allowed types: {string.Join(", ", _allowedExtensions)}");

            // Create uploads directory if it doesn't exist
            var uploadsFolder = Path.Combine(_environment.WebRootPath, _uploadsFolder);
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            // Generate unique filename
            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            // Save file
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Return relative path for database storage
            return $"/{_uploadsFolder}/{fileName}";
        }

        public async Task<bool> DeleteProfileImageAsync(string? filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !filePath.StartsWith("/"))
                return false;

            // Convert relative path to physical path
            var fullPath = Path.Combine(_environment.WebRootPath, filePath.TrimStart('/'));

            if (File.Exists(fullPath))
            {
                try
                {
                    // Use Task.Run to make this truly async and avoid the warning
                    await Task.Run(() => File.Delete(fullPath));
                    return true;
                }
                catch (Exception ex)
                {
                    // Log the exception (you can use ILogger here)
                    System.Diagnostics.Debug.WriteLine($"Error deleting file: {ex.Message}");
                    return false;
                }
            }
            return false;
        }

        public string GetDefaultProfileImagePath()
        {
            return "/images/default-profile.png";
        }
    }
}