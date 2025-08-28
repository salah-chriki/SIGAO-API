using Microsoft.AspNetCore.Http;
using sigao.api.Models;

namespace sigao.api.Interfaces
{
    public interface IFileStorageService
    {
        Task<FileStorageResult> StoreFileAsync(IFormFile file, string directory);
        Task<bool> DeleteFileAsync(string filePath);
        Task<bool> FileExistsAsync(string filePath);
        string GenerateUniqueFileName(string originalFileName);
        bool IsValidFileType(string contentType);
        bool IsValidFileSize(long fileSize);
        
        // New methods for document management
        Task<Stream?> GetFileStreamAsync(string filePath);
        Task<FileInfo?> GetFileInfoAsync(string filePath);
        string GetMimeType(string filePath);
        string GenerateETag(string filePath, DateTime lastModified);
        
        // Security and performance enhancements
        Task<Stream?> GetSecureFileStreamAsync(string filePath, string? userId = null);
        Task<bool> ValidateFileContentAsync(IFormFile file);
        Task<Stream?> GetFileStreamWithRangeAsync(string filePath, long? rangeStart = null, long? rangeEnd = null);
        bool IsPathTraversalSafe(string filePath);
        string SanitizeFileName(string fileName);
        Task<string> CalculateFileHashAsync(string filePath);
        Task<bool> VerifyFileIntegrityAsync(string filePath, string expectedHash);
    }
}