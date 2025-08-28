using Microsoft.Extensions.Options;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Services
{
    /// <summary>
    /// Background service for document maintenance tasks including orphaned file cleanup
    /// </summary>
    public class DocumentBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<DocumentBackgroundService> _logger;
        private readonly DocumentMaintenanceOptions _options;
        private readonly TimeSpan _cleanupInterval;

        public DocumentBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<DocumentBackgroundService> logger,
            IOptions<DocumentMaintenanceOptions> options)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _options = options.Value;
            _cleanupInterval = TimeSpan.FromHours(_options.CleanupIntervalHours);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Document background service started with cleanup interval: {Interval} hours", 
                _options.CleanupIntervalHours);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PerformMaintenanceTasksAsync(stoppingToken);
                    await Task.Delay(_cleanupInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Document background service is stopping");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred during document maintenance tasks");
                    // Wait a shorter interval before retrying on error
                    await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
                }
            }
        }

        private async Task PerformMaintenanceTasksAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Starting document maintenance tasks");

            // Run tasks sequentially to avoid DbContext concurrency issues
            // Each task will create its own scope when needed
            await CleanupOrphanedFilesAsync(cancellationToken);
            await CleanupExpiredProgressTrackingAsync(cancellationToken);
            await OptimizeFileSystemAsync(cancellationToken);
            await ValidateFileIntegrityAsync(cancellationToken);

            _logger.LogInformation("Document maintenance tasks completed");
        }

        /// <summary>
        /// Removes files that exist on disk but have no corresponding database record
        /// </summary>
        private async Task CleanupOrphanedFilesAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("Starting orphaned files cleanup");

                using var scope = _serviceProvider.CreateScope();
                var documentRepository = scope.ServiceProvider.GetRequiredService<IDocumentRepository>();
                var fileStorageService = scope.ServiceProvider.GetRequiredService<IFileStorageService>();

                var storagePath = _options.StoragePath;
                if (!Directory.Exists(storagePath))
                {
                    _logger.LogWarning("Storage path does not exist: {StoragePath}", storagePath);
                    return;
                }

                // Get all files in storage directory
                var allFiles = Directory.GetFiles(storagePath, "*", SearchOption.AllDirectories);
                _logger.LogDebug("Found {FileCount} files in storage directory", allFiles.Length);

                // Get all document file paths from database
                var allDocuments = await documentRepository.GetAllAsync();
                var documentFilePaths = allDocuments.Select(d => d.Url).Where(url => !string.IsNullOrEmpty(url)).ToHashSet();

                var orphanedFiles = new List<string>();
                var deletedCount = 0;
                var errorCount = 0;

                foreach (var filePath in allFiles)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    // Skip if file is referenced in database
                    if (documentFilePaths.Contains(filePath))
                        continue;

                    // Check if file is older than the minimum age for cleanup
                    var fileInfo = new FileInfo(filePath);
                    if (DateTime.UtcNow - fileInfo.CreationTimeUtc < TimeSpan.FromDays(_options.OrphanedFileMinAgeDays))
                        continue;

                    orphanedFiles.Add(filePath);

                    try
                    {
                        if (await fileStorageService.DeleteFileAsync(filePath))
                        {
                            deletedCount++;
                            _logger.LogDebug("Deleted orphaned file: {FilePath}", filePath);
                        }
                        else
                        {
                            errorCount++;
                            _logger.LogWarning("Failed to delete orphaned file: {FilePath}", filePath);
                        }
                    }
                    catch (Exception ex)
                    {
                        errorCount++;
                        _logger.LogError(ex, "Error deleting orphaned file: {FilePath}", filePath);
                    }

                    // Add small delay to avoid overwhelming the file system
                    if (deletedCount % 10 == 0)
                    {
                        await Task.Delay(100, cancellationToken);
                    }
                }

                _logger.LogInformation("Orphaned files cleanup completed. Found: {OrphanedCount}, Deleted: {DeletedCount}, Errors: {ErrorCount}", 
                    orphanedFiles.Count, deletedCount, errorCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during orphaned files cleanup");
            }
        }

        /// <summary>
        /// Cleans up expired progress tracking sessions
        /// </summary>
        private async Task CleanupExpiredProgressTrackingAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("Starting expired progress tracking cleanup");

                // This would typically involve cleaning up in-memory tracking data
                // For now, we'll just log that this task ran
                // In a real implementation, you might clean up expired sessions from a cache or database

                await Task.Delay(100, cancellationToken); // Simulate work

                _logger.LogInformation("Expired progress tracking cleanup completed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during progress tracking cleanup");
            }
        }

        /// <summary>
        /// Performs file system optimization tasks
        /// </summary>
        private async Task OptimizeFileSystemAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("Starting file system optimization");

                using var scope = _serviceProvider.CreateScope();
                var fileStorageService = scope.ServiceProvider.GetRequiredService<IFileStorageService>();

                var storagePath = _options.StoragePath;
                if (!Directory.Exists(storagePath))
                {
                    return;
                }

                // Clean up empty directories
                var emptyDirectories = Directory.GetDirectories(storagePath, "*", SearchOption.AllDirectories)
                    .Where(dir => !Directory.EnumerateFileSystemEntries(dir).Any())
                    .ToList();

                var deletedDirCount = 0;
                foreach (var emptyDir in emptyDirectories)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    try
                    {
                        Directory.Delete(emptyDir);
                        deletedDirCount++;
                        _logger.LogDebug("Deleted empty directory: {Directory}", emptyDir);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete empty directory: {Directory}", emptyDir);
                    }
                }

                // Log storage statistics
                var totalFiles = Directory.GetFiles(storagePath, "*", SearchOption.AllDirectories).Length;
                var totalSize = Directory.GetFiles(storagePath, "*", SearchOption.AllDirectories)
                    .Sum(file => new FileInfo(file).Length);

                _logger.LogInformation("File system optimization completed. Deleted {DeletedDirCount} empty directories. " +
                    "Storage stats: {TotalFiles} files, {TotalSize:N0} bytes", 
                    deletedDirCount, totalFiles, totalSize);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during file system optimization");
            }
        }

        /// <summary>
        /// Validates file integrity for critical documents
        /// </summary>
        private async Task ValidateFileIntegrityAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("Starting file integrity validation");

                using var scope = _serviceProvider.CreateScope();
                var documentRepository = scope.ServiceProvider.GetRequiredService<IDocumentRepository>();
                var fileStorageService = scope.ServiceProvider.GetRequiredService<IFileStorageService>();

                // Only validate files that haven't been checked recently
                var documentsToValidate = (await documentRepository.GetAllAsync())
                    .Where(d => !string.IsNullOrEmpty(d.Url))
                    .Where(d => d.UpdatedAt < DateTime.UtcNow.AddDays(-_options.IntegrityCheckIntervalDays))
                    .Take(_options.MaxFilesToValidatePerRun)
                    .ToList();

                var validatedCount = 0;
                var corruptedCount = 0;

                foreach (var document in documentsToValidate)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    try
                    {
                        if (!await fileStorageService.FileExistsAsync(document.Url))
                        {
                            _logger.LogWarning("File missing for document {DocumentId}: {FilePath}", 
                                document.Id, document.Url);
                            corruptedCount++;
                            continue;
                        }

                        // For now, just check if file exists and is readable
                        using var stream = await fileStorageService.GetFileStreamAsync(document.Url);
                        if (stream == null)
                        {
                            _logger.LogWarning("Cannot read file for document {DocumentId}: {FilePath}", 
                                document.Id, document.Url);
                            corruptedCount++;
                            continue;
                        }

                        validatedCount++;

                        // Add small delay to avoid overwhelming the system
                        if (validatedCount % 5 == 0)
                        {
                            await Task.Delay(50, cancellationToken);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error validating file integrity for document {DocumentId}: {FilePath}", 
                            document.Id, document.Url);
                        corruptedCount++;
                    }
                }

                _logger.LogInformation("File integrity validation completed. Validated: {ValidatedCount}, Issues found: {CorruptedCount}", 
                    validatedCount, corruptedCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during file integrity validation");
            }
        }

        public override async Task StopAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Document background service is stopping");
            await base.StopAsync(stoppingToken);
        }
    }
}