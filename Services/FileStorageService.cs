using Microsoft.Extensions.Options;
using sigao.api.Interfaces;
using sigao.api.Logging;
using sigao.api.Models;

namespace sigao.api.Services
{
    public class FileStorageService : IFileStorageService
    {
        private readonly FileStorageOptions _options;
        private readonly ILogger<FileStorageService> _logger;
        private readonly IMalwareScanner? _scanner;

        public FileStorageService(IOptions<FileStorageOptions> options, ILogger<FileStorageService> logger, IMalwareScanner? scanner = null)
        {
            _options = options.Value;
            _logger = logger;
            _scanner = scanner;
        }

        public async Task<FileStorageResult> StoreFileAsync(IFormFile file, string directory)
        {
            var fileName = file?.FileName ?? "Unknown";
            _logger.LogInformation("Attempting to store file: {FileName} in directory: {Directory}", fileName, directory);

            try
            {
                // Comprehensive validation with detailed error messages
                var validationResult = ValidateFileForStorage(file);
                if (!validationResult.Success || file == null)
                {
                    _logger.LogWarning("File validation failed for {FileName}: {ErrorMessage}", fileName, validationResult.ErrorMessage);
                    return validationResult;
                }
                if (await ValidateContentAsync(file) is { } contentRefusal)
                {
                    return contentRefusal;
                }

                // Generate unique filename
                var uniqueFileName = GenerateUniqueFileName(file.FileName);
                _logger.LogDebug("Generated unique filename: {UniqueFileName} for original: {OriginalFileName}", uniqueFileName, file.FileName);

                // Create directory path with error handling. The folder comes from the request (the DAO id): it must
                // stay inside the storage root, as Path.Combine follows "..", and drops the root for a rooted path (audit SEC-04)
                var directoryPath = Path.Combine(_options.StoragePath, directory);
                var storageRoot = Path.GetFullPath(_options.StoragePath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (string.IsNullOrWhiteSpace(directory) || Path.IsPathRooted(directory)
                    || !Path.GetFullPath(directoryPath).TrimEnd(Path.DirectorySeparatorChar).Equals(storageRoot + directory.Trim('/', '\\').Replace('/', Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Rejected storage folder {Directory} outside the storage root", directory);
                    return new FileStorageResult
                    {
                        Success = false,
                        ErrorMessage = "Invalid storage folder",
                        ErrorCode = "INVALID_STORAGE_FOLDER"
                    };
                }
                try
                {
                    Directory.CreateDirectory(directoryPath);
                    _logger.LogDebug("Directory created/verified: {DirectoryPath}", directoryPath);
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger.LogError(ex, "Access denied creating directory: {DirectoryPath}", directoryPath);
                    return new FileStorageResult
                    {
                        Success = false,
                        ErrorMessage = $"Access denied to storage directory: {directoryPath}",
                        ErrorCode = "STORAGE_ACCESS_DENIED"
                    };
                }
                catch (DirectoryNotFoundException ex)
                {
                    _logger.LogError(ex, "Storage path not found: {DirectoryPath}", directoryPath);
                    return new FileStorageResult
                    {
                        Success = false,
                        ErrorMessage = $"Storage path not found: {directoryPath}",
                        ErrorCode = "STORAGE_PATH_NOT_FOUND"
                    };
                }

                // Create full file path
                var filePath = Path.Combine(directoryPath, uniqueFileName);

                // Check available disk space - convert to absolute path first
                var absolutePath = Path.GetFullPath(filePath);
                var driveRoot = Path.GetPathRoot(absolutePath);
                var driveInfo = new DriveInfo(driveRoot!);
                if (driveInfo.AvailableFreeSpace < file.Length * 2) // Require 2x file size for safety
                {
                    _logger.LogError("Insufficient disk space. Available: {AvailableSpace}, Required: {RequiredSpace}",
                        driveInfo.AvailableFreeSpace, file.Length * 2);
                    return new FileStorageResult
                    {
                        Success = false,
                        ErrorMessage = "Insufficient disk space for file storage",
                        ErrorCode = "INSUFFICIENT_DISK_SPACE"
                    };
                }

                // Store the file with comprehensive error handling
                try
                {
                    using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await file.CopyToAsync(stream);
                        await stream.FlushAsync();
                    }

                    // Verify file was written correctly
                    var fileInfo = new FileInfo(filePath);
                    if (!fileInfo.Exists)
                    {
                        _logger.LogError("File was not created successfully: {FilePath}", filePath);
                        return new FileStorageResult
                        {
                            Success = false,
                            ErrorMessage = "File was not created successfully",
                            ErrorCode = "FILE_CREATION_FAILED"
                        };
                    }

                    if (fileInfo.Length != file.Length)
                    {
                        _logger.LogError("File size mismatch. Expected: {ExpectedSize}, Actual: {ActualSize}", file.Length, fileInfo.Length);
                        // Clean up the corrupted file
                        try { File.Delete(filePath); } catch { }
                        return new FileStorageResult
                        {
                            Success = false,
                            ErrorMessage = "File was not stored completely",
                            ErrorCode = "FILE_SIZE_MISMATCH"
                        };
                    }

                    _logger.LogInformation("File stored successfully: {FilePath} ({FileSize} bytes)", filePath, file.Length);

                    return new FileStorageResult
                    {
                        Success = true,
                        FilePath = filePath,
                        FileName = uniqueFileName,
                        FileSize = file.Length
                    };
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger.LogError(ex, "Access denied writing file: {FilePath}", filePath);
                    return new FileStorageResult
                    {
                        Success = false,
                        ErrorMessage = "Access denied writing to storage location",
                        ErrorCode = "FILE_WRITE_ACCESS_DENIED"
                    };
                }
                catch (IOException ex)
                {
                    _logger.LogError(ex, "IO error writing file: {FilePath}", filePath);
                    return new FileStorageResult
                    {
                        Success = false,
                        ErrorMessage = $"IO error during file storage: {ex.Message}",
                        ErrorCode = "FILE_IO_ERROR"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error storing file: {FileName}", fileName);
                return new FileStorageResult
                {
                    Success = false,
                    ErrorMessage = $"Unexpected error storing file: {ex.Message}",
                    ErrorCode = "UNEXPECTED_STORAGE_ERROR"
                };
            }
        }

        /// <summary>
        /// Comprehensive file validation with detailed error reporting
        /// </summary>
        private FileStorageResult ValidateFileForStorage(IFormFile? file)
        {
            if (file == null)
            {
                return new FileStorageResult
                {
                    Success = false,
                    ErrorMessage = "File is null",
                    ErrorCode = "NULL_FILE"
                };
            }

            if (file.Length == 0)
            {
                return new FileStorageResult
                {
                    Success = false,
                    ErrorMessage = "Le fichier est vide (0 octet).",
                    ErrorCode = "EMPTY_FILE"
                };
            }

            if (string.IsNullOrWhiteSpace(file.FileName))
            {
                return new FileStorageResult
                {
                    Success = false,
                    ErrorMessage = "Le fichier n'a pas de nom.",
                    ErrorCode = "MISSING_FILENAME"
                };
            }

            // Validate file name characters
            var invalidChars = Path.GetInvalidFileNameChars();
            if (file.FileName.IndexOfAny(invalidChars) >= 0)
            {
                return new FileStorageResult
                {
                    Success = false,
                    ErrorMessage = $"Le nom du fichier contient des caractères interdits : {string.Join(" ", invalidChars.Where(c => file.FileName.Contains(c) && !char.IsControl(c)))}",
                    ErrorCode = "INVALID_FILENAME_CHARACTERS"
                };
            }

            // Validate file type
            if (AcceptedMimeType(file.FileName, file.ContentType) == null)
            {
                return new FileStorageResult
                {
                    Success = false,
                    ErrorMessage = $"Le format du fichier « {file.FileName} » n'est pas accepté. Formats acceptés : PDF, Word (.doc, .docx), Excel (.xls, .xlsx).",
                    ErrorCode = "INVALID_FILE_TYPE"
                };
            }

            // Validate file size
            if (!IsValidFileSize(file.Length))
            {
                return new FileStorageResult
                {
                    Success = false,
                    ErrorMessage = $"Fichier trop volumineux : {FormatFileSize(file.Length)} (maximum {FormatFileSize(_options.MaxFileSize)}).",
                    ErrorCode = "FILE_TOO_LARGE"
                };
            }

            return new FileStorageResult { Success = true };
        }

        /// <summary>
        /// Formats file size in human-readable format
        /// </summary>
        private static string FormatFileSize(long bytes)
        {
            string[] sizes = ["B", "KB", "MB", "GB"];
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        public async Task<bool> DeleteFileAsync(string filePath)
        {
            try
            {
                var actualPath = ConvertUrlToFilePath(filePath);

                if (await FileExistsAsync(filePath))
                {
                    File.Delete(actualPath);
                    _logger.LogInformation("File deleted successfully: {FilePath} (Actual: {ActualPath})", filePath, actualPath);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file: {FilePath}", filePath);
                return false;
            }
        }

        public async Task<bool> FileExistsAsync(string filePath)
        {
            var actualPath = ConvertUrlToFilePath(filePath);
            return await Task.FromResult(File.Exists(actualPath));
        }

        /// <summary>
        /// Converts a web URL to a file system path
        /// </summary>
        private string ConvertUrlToFilePath(string urlOrPath)
        {
            // A URL built from the configured storage folder ("/" + StoragePath + "/…"), whatever that folder is
            var storage = _options.StoragePath.Replace('\\', '/').Trim('/');
            var trimmed = urlOrPath.Replace('\\', '/').TrimStart('/');
            if (storage.Length > 0 && !Path.IsPathRooted(_options.StoragePath)
                && trimmed.StartsWith(storage + "/", StringComparison.OrdinalIgnoreCase))
            {
                return Path.Combine(_options.StoragePath, trimmed[(storage.Length + 1)..]);
            }

            // If it's already a file system path, return as-is
            if (!urlOrPath.StartsWith("/uploads/documents", StringComparison.OrdinalIgnoreCase))
            {
                return urlOrPath;
            }

            // Convert URL to file system path
            // Remove the "/uploads/documents" prefix and convert to file system path
            var relativePath = urlOrPath["/uploads/documents".Length..].TrimStart('/');
            var filePath = Path.Combine(_options.StoragePath, relativePath);

            return filePath;
        }

        public string GenerateUniqueFileName(string originalFileName)
        {
            var extension = Path.GetExtension(originalFileName);
            var nameWithoutExtension = Path.GetFileNameWithoutExtension(originalFileName);
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var guid = Guid.NewGuid().ToString("N")[..8]; // First 8 characters of GUID

            return $"{nameWithoutExtension}_{timestamp}_{guid}{extension}";
        }

        /// <summary>
        /// The MIME type a file is accepted under, or null when it is refused. The extension decides (the declared
        /// type comes from the browser: it is empty for Word and Excel files on a workstation without Office, and
        /// anything a caller cares to send). A declared type, when there is one, must be an allowed one too.
        /// </summary>
        public string? AcceptedMimeType(string? fileName, string? contentType)
        {
            var byExtension = GetMimeType(fileName ?? string.Empty);
            if (!IsValidFileType(byExtension)) return null;
            if (string.IsNullOrWhiteSpace(contentType) || contentType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase))
                return byExtension;
            return IsValidFileType(contentType) ? byExtension : null;
        }

        /// <summary>Refusals caused by the file itself (the caller answers 400 / 413, not 500).</summary>
        public static bool IsFileRefusal(string? errorCode) => errorCode is "NULL_FILE" or "EMPTY_FILE" or "MISSING_FILENAME"
            or "INVALID_FILENAME_CHARACTERS" or "INVALID_FILE_TYPE" or "FILE_TOO_LARGE" or "INVALID_FILE_CONTENT" or "MALWARE_DETECTED";

        /// <summary>
        /// The content must be what the extension says (FileSignatures), and, when virus scanning is on, the
        /// antivirus must find nothing (IMalwareScanner). Null when the file passes, else the refusal. Runs before
        /// anything is written to disk (security audit 2026-11-14).
        /// </summary>
        private async Task<FileStorageResult?> ValidateContentAsync(IFormFile file)
        {
            var extension = Path.GetExtension(file.FileName);
            var scanning = _scanner?.Enabled == true;
            // the size is already capped (MaxFileSize): the whole file is read only when it is scanned
            var bytes = new byte[scanning ? file.Length : Math.Min(file.Length, Utilities.FileSignatures.HeadLength)];
            await using (var stream = file.OpenReadStream())
            {
                await stream.ReadAtLeastAsync(bytes, bytes.Length, throwOnEndOfStream: false);
            }

            if (!Utilities.FileSignatures.Matches(extension, bytes.AsSpan(0, (int)Math.Min(bytes.Length, Utilities.FileSignatures.HeadLength))))
            {
                _logger.LogWarning("Upload {FileName} refused: its content is not a {Extension} file", file.FileName, extension);
                return new FileStorageResult
                {
                    Success = false,
                    ErrorMessage = $"Le contenu du fichier « {file.FileName} » ne correspond pas à son extension ({extension}). Enregistrez-le à nouveau dans ce format, puis réessayez.",
                    ErrorCode = "INVALID_FILE_CONTENT"
                };
            }

            switch (scanning ? _scanner!.Scan(bytes, file.FileName) : MalwareScanResult.NotScanned)
            {
                case MalwareScanResult.Detected:
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.MalwareDetected, "Upload {FileName} refused: the antivirus reported a threat", file.FileName);
                    return new FileStorageResult
                    {
                        Success = false,
                        ErrorMessage = $"L'antivirus a détecté une menace dans « {file.FileName} » : le fichier n'a pas été enregistré.",
                        ErrorCode = "MALWARE_DETECTED"
                    };
                case MalwareScanResult.Unavailable:
                    return new FileStorageResult
                    {
                        Success = false,
                        ErrorMessage = "L'analyse antivirus est indisponible : le fichier n'a pas été enregistré. Réessayez plus tard.",
                        ErrorCode = "VIRUS_SCAN_UNAVAILABLE"
                    };
                default:
                    return null;
            }
        }

        public bool IsValidFileType(string contentType)
        {
            if (string.IsNullOrEmpty(contentType))
                return false;

            return _options.AllowedMimeTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase);
        }

        public bool IsValidFileSize(long fileSize)
        {
            return fileSize > 0 && fileSize <= _options.MaxFileSize;
        }

        public async Task<Stream?> GetFileStreamAsync(string filePath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    _logger.LogWarning("GetFileStreamAsync called with null or empty file path");
                    return null;
                }

                var actualPath = ConvertUrlToFilePath(filePath);

                if (!await FileExistsAsync(filePath))
                {
                    _logger.LogWarning("File not found: {FilePath} (Actual: {ActualPath})", filePath, actualPath);
                    return null;
                }

                _logger.LogDebug("Opening file stream for: {FilePath} (Actual: {ActualPath})", filePath, actualPath);
                return new FileStream(actualPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error opening file stream for: {FilePath}", filePath);
                return null;
            }
        }

        public async Task<FileInfo?> GetFileInfoAsync(string filePath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return null;
                }

                var actualPath = ConvertUrlToFilePath(filePath);

                if (!await FileExistsAsync(filePath))
                {
                    return null;
                }

                return new FileInfo(actualPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting file info for: {FilePath}", filePath);
                return null;
            }
        }

        public string GetMimeType(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return "application/octet-stream";
            }

            var extension = Path.GetExtension(filePath).ToLowerInvariant();

            return extension switch
            {
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xls" => "application/vnd.ms-excel",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".ppt" => "application/vnd.ms-powerpoint",
                ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
                ".txt" => "text/plain",
                ".csv" => "text/csv",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                ".zip" => "application/zip",
                ".rar" => "application/x-rar-compressed",
                ".7z" => "application/x-7z-compressed",
                _ => "application/octet-stream"
            };
        }

        public string GenerateETag(string filePath, DateTime lastModified)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return string.Empty;
                }

                // Generate ETag based on file path and last modified time
                var input = $"{filePath}:{lastModified:yyyy-MM-ddTHH:mm:ss.fffZ}";
                var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(input));
                return Convert.ToHexString(hash)[..16]; // First 16 characters
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating ETag for: {FilePath}", filePath);
                return string.Empty;
            }
        }

        /// <summary>
        /// Gets a secure file stream with path traversal prevention and optional user validation
        /// </summary>
        public async Task<Stream?> GetSecureFileStreamAsync(string filePath, string? userId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    _logger.LogWarning("GetSecureFileStreamAsync called with null or empty file path");
                    return null;
                }

                var actualPath = ConvertUrlToFilePath(filePath);

                // Prevent path traversal attacks
                if (!IsPathTraversalSafe(actualPath))
                {
                    _logger.LogWarning("Path traversal attempt detected: {FilePath} (Actual: {ActualPath})", filePath, actualPath);
                    return null;
                }

                // Ensure file is within allowed storage directory
                var fullPath = Path.GetFullPath(actualPath);
                var storagePath = Path.GetFullPath(_options.StoragePath);
                if (!fullPath.StartsWith(storagePath, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("File access outside storage directory attempted: {FilePath} (Actual: {ActualPath})", filePath, actualPath);
                    return null;
                }

                if (!await FileExistsAsync(filePath))
                {
                    _logger.LogWarning("Secure file access - file not found: {FilePath} (Actual: {ActualPath})", filePath, actualPath);
                    return null;
                }

                _logger.LogDebug("Opening secure file stream for: {FilePath} (Actual: {ActualPath}) (User: {UserId})", filePath, actualPath, userId ?? "Anonymous");
                return new FileStream(actualPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error opening secure file stream for: {FilePath}", filePath);
                return null;
            }
        }

        /// <summary>
        /// Validates file content for security threats
        /// </summary>
        public async Task<bool> ValidateFileContentAsync(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return false;
                }

                // Basic content validation - check for executable headers
                using var stream = file.OpenReadStream();
                var buffer = new byte[Math.Min(1024, file.Length)];
                await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false);

                // Check for common executable signatures
                var executableSignatures = new byte[][]
                {
                    [0x4D, 0x5A], // PE executable (MZ)
                    [0x7F, 0x45, 0x4C, 0x46], // ELF executable
                    [0xCA, 0xFE, 0xBA, 0xBE], // Mach-O executable
                    [0xFE, 0xED, 0xFA, 0xCE], // Mach-O executable (reverse)
                };

                foreach (var signature in executableSignatures)
                {
                    if (buffer.Length >= signature.Length)
                    {
                        bool matches = true;
                        for (int i = 0; i < signature.Length; i++)
                        {
                            if (buffer[i] != signature[i])
                            {
                                matches = false;
                                break;
                            }
                        }
                        if (matches)
                        {
                            _logger.LogWarning("Executable file detected: {FileName}", file.FileName);
                            return false;
                        }
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating file content: {FileName}", file.FileName);
                return false;
            }
        }

        /// <summary>
        /// Gets file stream with range support for partial content delivery
        /// </summary>
        public async Task<Stream?> GetFileStreamWithRangeAsync(string filePath, long? rangeStart = null, long? rangeEnd = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return null;
                }

                if (!await FileExistsAsync(filePath))
                {
                    return null;
                }

                var fileInfo = new FileInfo(filePath);
                var fileLength = fileInfo.Length;

                // Validate range parameters
                var start = rangeStart ?? 0;
                var end = rangeEnd ?? fileLength - 1;

                if (start < 0 || start >= fileLength || end < start || end >= fileLength)
                {
                    _logger.LogWarning("Invalid range requested for file {FilePath}: {Start}-{End} (File size: {FileSize})",
                        filePath, start, end, fileLength);
                    return null;
                }

                var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

                if (start > 0)
                {
                    stream.Seek(start, SeekOrigin.Begin);
                }

                // If we need to limit the end, wrap in a limited stream
                if (end < fileLength - 1)
                {
                    var length = end - start + 1;
                    return new LimitedStream(stream, length);
                }

                return stream;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error opening file stream with range for: {FilePath}", filePath);
                return null;
            }
        }

        /// <summary>
        /// Checks if a file path is safe from path traversal attacks
        /// </summary>
        public bool IsPathTraversalSafe(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return false;
            }

            // Check for path traversal patterns
            var dangerousPatterns = new[] { "..", "~", "\\", "//" };

            foreach (var pattern in dangerousPatterns)
            {
                if (filePath.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            // Additional checks for Windows-specific patterns
            if (Path.IsPathRooted(filePath) && !filePath.StartsWith(_options.StoragePath, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Sanitizes a filename by removing or replacing invalid characters
        /// </summary>
        public string SanitizeFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return "unnamed_file";
            }

            // Remove invalid characters
            var invalidChars = Path.GetInvalidFileNameChars();
            var sanitized = fileName;

            foreach (var invalidChar in invalidChars)
            {
                sanitized = sanitized.Replace(invalidChar, '_');
            }

            // Remove dangerous patterns
            sanitized = sanitized.Replace("..", "_");
            sanitized = sanitized.Replace("~", "_");

            // Ensure filename is not too long
            if (sanitized.Length > 255)
            {
                var extension = Path.GetExtension(sanitized);
                var nameWithoutExtension = Path.GetFileNameWithoutExtension(sanitized);
                sanitized = nameWithoutExtension[..(255 - extension.Length)] + extension;
            }

            // Ensure filename is not empty after sanitization
            if (string.IsNullOrWhiteSpace(sanitized))
            {
                sanitized = $"sanitized_file_{Guid.NewGuid():N}";
            }

            return sanitized;
        }

        /// <summary>
        /// Calculates SHA256 hash of a file
        /// </summary>
        public async Task<string> CalculateFileHashAsync(string filePath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filePath) || !await FileExistsAsync(filePath))
                {
                    return string.Empty;
                }

                using var stream = new FileStream(ConvertUrlToFilePath(filePath), FileMode.Open, FileAccess.Read, FileShare.Read);
                using var sha256 = System.Security.Cryptography.SHA256.Create();

                var hashBytes = await sha256.ComputeHashAsync(stream);
                return Convert.ToHexString(hashBytes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating file hash for: {FilePath}", filePath);
                return string.Empty;
            }
        }

        /// <summary>
        /// Verifies file integrity by comparing with expected hash
        /// </summary>
        public async Task<bool> VerifyFileIntegrityAsync(string filePath, string expectedHash)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(expectedHash))
                {
                    return false;
                }

                var actualHash = await CalculateFileHashAsync(filePath);
                return string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying file integrity for: {FilePath}", filePath);
                return false;
            }
        }
    }

    /// <summary>
    /// Stream wrapper that limits the number of bytes that can be read
    /// </summary>
    public class LimitedStream : Stream
    {
        private readonly Stream _baseStream;
        private readonly long _maxLength;
        private long _position;

        public LimitedStream(Stream baseStream, long maxLength)
        {
            _baseStream = baseStream ?? throw new ArgumentNullException(nameof(baseStream));
            _maxLength = maxLength;
            _position = 0;
        }

        public override bool CanRead => _baseStream.CanRead;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => _maxLength;
        public override long Position
        {
            get => _position;
            set => throw new NotSupportedException();
        }

        public override void Flush() => _baseStream.Flush();

        public override int Read(byte[] buffer, int offset, int count)
        {
            var remainingBytes = _maxLength - _position;
            if (remainingBytes <= 0)
            {
                return 0;
            }

            var bytesToRead = (int)Math.Min(count, remainingBytes);
            var bytesRead = _baseStream.Read(buffer, offset, bytesToRead);
            _position += bytesRead;
            return bytesRead;
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _baseStream?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
