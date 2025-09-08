using Microsoft.Extensions.Options;
using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Utilities
{
    /// <summary>
    /// Helper class for comprehensive file validation with detailed error messages
    /// </summary>
    public class FileValidationHelper
    {
        private readonly FileStorageOptions _options;
        private readonly ILogger<FileValidationHelper> _logger;

        public FileValidationHelper(IOptions<FileStorageOptions> options, ILogger<FileValidationHelper> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        /// <summary>
        /// Validates multiple files and returns detailed validation results
        /// </summary>
        public FileValidationResult ValidateFiles(IFormFileCollection files, string[]? categories = null)
        {
            var result = new FileValidationResult();
            
            if (files == null || files.Count == 0)
            {
                result.IsValid = true; // Empty file collection is valid
                return result;
            }

            _logger.LogInformation("Validating {FileCount} files", files.Count);

            for (int i = 0; i < files.Count; i++)
            {
                var file = files[i];
                var category = categories != null && i < categories.Length ? categories[i] : "Autre";
                
                var fileValidation = ValidateSingleFile(file, i, category);
                if (!fileValidation.IsValid)
                {
                    result.IsValid = false;
                    result.FileErrors.AddRange(fileValidation.FileErrors);
                }
            }

            _logger.LogInformation("File validation completed. Valid: {IsValid}, Errors: {ErrorCount}", 
                result.IsValid, result.FileErrors.Count);

            return result;
        }

        /// <summary>
        /// Validates a single file with comprehensive error reporting
        /// </summary>
        public FileValidationResult ValidateSingleFile(IFormFile file, int index, string category)
        {
            var result = new FileValidationResult();
            var errors = new List<FileError>();

            // Check if file is null or empty
            if (file == null)
            {
                errors.Add(new FileError
                {
                    FileName = "Unknown",
                    FileIndex = index,
                    ErrorMessage = "File is null",
                    ErrorType = "NULL_FILE"
                });
            }
            else if (file.Length == 0)
            {
                errors.Add(new FileError
                {
                    FileName = file.FileName ?? "Unknown",
                    FileIndex = index,
                    ErrorMessage = "File is empty (0 bytes)",
                    ErrorType = "EMPTY_FILE",
                    FileSize = file.Length,
                    ContentType = file.ContentType
                });
            }
            else
            {
                // Validate file name
                if (string.IsNullOrWhiteSpace(file.FileName))
                {
                    errors.Add(new FileError
                    {
                        FileName = file.FileName ?? "Unknown",
                        FileIndex = index,
                        ErrorMessage = "File name is required",
                        ErrorType = "INVALID_FILENAME",
                        FileSize = file.Length,
                        ContentType = file.ContentType
                    });
                }
                else if (HasInvalidFileNameCharacters(file.FileName))
                {
                    errors.Add(new FileError
                    {
                        FileName = file.FileName,
                        FileIndex = index,
                        ErrorMessage = "File name contains invalid characters",
                        ErrorType = "INVALID_FILENAME_CHARACTERS",
                        FileSize = file.Length,
                        ContentType = file.ContentType
                    });
                }

                // Validate file size
                if (file.Length > _options.MaxFileSize)
                {
                    errors.Add(new FileError
                    {
                        FileName = file.FileName ?? "Unknown",
                        FileIndex = index,
                        ErrorMessage = $"File size ({FormatFileSize(file.Length)}) exceeds maximum allowed size ({FormatFileSize(_options.MaxFileSize)})",
                        ErrorType = "FILE_TOO_LARGE",
                        FileSize = file.Length,
                        ContentType = file.ContentType
                    });
                }

                // Validate content type
                if (string.IsNullOrWhiteSpace(file.ContentType))
                {
                    errors.Add(new FileError
                    {
                        FileName = file.FileName ?? "Unknown",
                        FileIndex = index,
                        ErrorMessage = "File content type is missing",
                        ErrorType = "MISSING_CONTENT_TYPE",
                        FileSize = file.Length,
                        ContentType = file.ContentType
                    });
                }
                else if (!_options.AllowedMimeTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
                {
                    errors.Add(new FileError
                    {
                        FileName = file.FileName ?? "Unknown",
                        FileIndex = index,
                        ErrorMessage = $"File type '{file.ContentType}' is not allowed. Allowed types: {string.Join(", ", _options.AllowedMimeTypes)}",
                        ErrorType = "INVALID_FILE_TYPE",
                        FileSize = file.Length,
                        ContentType = file.ContentType
                    });
                }

                // Validate category
                if (!Enum.TryParse<DocumentCategory>(category, true, out _))
                {
                    errors.Add(new FileError
                    {
                        FileName = file.FileName ?? "Unknown",
                        FileIndex = index,
                        ErrorMessage = $"Invalid document category '{category}'. Valid categories: {string.Join(", ", Enum.GetNames<DocumentCategory>())}",
                        ErrorType = "INVALID_CATEGORY",
                        FileSize = file.Length,
                        ContentType = file.ContentType
                    });
                }
            }

            result.IsValid = errors.Count == 0;
            result.FileErrors = errors;

            return result;
        }

        /// <summary>
        /// Checks if filename contains invalid characters
        /// </summary>
        private bool HasInvalidFileNameCharacters(string fileName)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            return fileName.IndexOfAny(invalidChars) >= 0;
        }

        /// <summary>
        /// Formats file size in human-readable format
        /// </summary>
        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    /// <summary>
    /// Result of file validation operation
    /// </summary>
    public class FileValidationResult
    {
        public bool IsValid { get; set; } = true;
        public List<FileError> FileErrors { get; set; } = new();
    }
}