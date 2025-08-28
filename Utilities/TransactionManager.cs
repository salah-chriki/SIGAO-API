using Microsoft.EntityFrameworkCore.Storage;
using sigao.api.Data;
using sigao.api.DTOs;
using sigao.api.Interfaces;

namespace sigao.api.Utilities
{
    /// <summary>
    /// Manages database transactions with comprehensive rollback capabilities
    /// </summary>
    public class TransactionManager
    {
        private readonly AppDbContext _context;
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<TransactionManager> _logger;

        public TransactionManager(
            AppDbContext context, 
            IFileStorageService fileStorageService,
            ILogger<TransactionManager> logger)
        {
            _context = context;
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        /// <summary>
        /// Executes a project creation operation with comprehensive rollback
        /// </summary>
        public async Task<T> ExecuteProjectCreationWithDocumentsAsync<T>(
            Func<IDbContextTransaction, Task<T>> operation,
            List<string>? storedFilePaths = null)
        {
            var transactionId = Guid.NewGuid().ToString("N")[..8];
            var rollbackActions = new List<string>();
            
            _logger.LogInformation("Starting transaction {TransactionId} for project creation with documents", transactionId);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Execute the main operation
                var result = await operation(transaction);
                
                // Commit the transaction
                await transaction.CommitAsync();
                _logger.LogInformation("Transaction {TransactionId} committed successfully", transactionId);
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transaction {TransactionId} failed, initiating rollback", transactionId);
                
                try
                {
                    // Rollback database transaction
                    await transaction.RollbackAsync();
                    rollbackActions.Add("Database transaction rolled back");
                    _logger.LogInformation("Database transaction {TransactionId} rolled back successfully", transactionId);

                    // Clean up any stored files
                    if (storedFilePaths != null && storedFilePaths.Count > 0)
                    {
                        await CleanupStoredFilesAsync(storedFilePaths, rollbackActions);
                    }
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogError(rollbackEx, "Error during rollback of transaction {TransactionId}", transactionId);
                    rollbackActions.Add($"Rollback error: {rollbackEx.Message}");
                }

                // Create detailed transaction error
                var transactionError = new TransactionErrorResponse
                {
                    Message = "Transaction failed and was rolled back",
                    Details = ex.Message,
                    ErrorCode = "TRANSACTION_ROLLBACK",
                    TransactionId = transactionId,
                    RollbackActions = rollbackActions,
                    FailurePoint = GetFailurePoint(ex),
                    TraceId = System.Diagnostics.Activity.Current?.Id
                };

                throw new TransactionRollbackException("Transaction failed and was rolled back", ex, transactionError);
            }
        }

        /// <summary>
        /// Cleans up stored files during rollback
        /// </summary>
        private async Task CleanupStoredFilesAsync(List<string> filePaths, List<string> rollbackActions)
        {
            _logger.LogInformation("Cleaning up {FileCount} stored files during rollback", filePaths.Count);
            
            var cleanupTasks = filePaths.Select(async filePath =>
            {
                try
                {
                    var deleted = await _fileStorageService.DeleteFileAsync(filePath);
                    if (deleted)
                    {
                        rollbackActions.Add($"Deleted file: {filePath}");
                        _logger.LogInformation("Successfully deleted file during rollback: {FilePath}", filePath);
                    }
                    else
                    {
                        rollbackActions.Add($"File not found for deletion: {filePath}");
                        _logger.LogWarning("File not found for deletion during rollback: {FilePath}", filePath);
                    }
                }
                catch (Exception ex)
                {
                    rollbackActions.Add($"Failed to delete file {filePath}: {ex.Message}");
                    _logger.LogError(ex, "Failed to delete file during rollback: {FilePath}", filePath);
                }
            });

            await Task.WhenAll(cleanupTasks);
        }

        /// <summary>
        /// Determines the failure point based on exception type and message
        /// </summary>
        private string GetFailurePoint(Exception ex)
        {
            return ex switch
            {
                ArgumentException => "VALIDATION",
                InvalidOperationException => "BUSINESS_LOGIC",
                UnauthorizedAccessException => "FILE_PERMISSIONS",
                DirectoryNotFoundException => "STORAGE_PATH",
                IOException => "FILE_OPERATIONS",
                Microsoft.EntityFrameworkCore.DbUpdateException => "DATABASE_UPDATE",
                _ => "UNKNOWN"
            };
        }
    }

    /// <summary>
    /// Custom exception for transaction rollback scenarios
    /// </summary>
    public class TransactionRollbackException : Exception
    {
        public TransactionErrorResponse TransactionError { get; }

        public TransactionRollbackException(string message, Exception innerException, TransactionErrorResponse transactionError) 
            : base(message, innerException)
        {
            TransactionError = transactionError;
        }
    }
}