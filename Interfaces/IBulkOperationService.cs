using sigao.api.DTOs;

namespace sigao.api.Interfaces
{
    /// <summary>
    /// Service for handling bulk operations on documents
    /// </summary>
    public interface IBulkOperationService
    {
        /// <summary>
        /// Executes bulk delete operation on multiple documents
        /// </summary>
        /// <param name="documentIds">Collection of document IDs to delete</param>
        /// <param name="userId">ID of the user performing the operation</param>
        /// <param name="force">Whether to force deletion even if documents are referenced by active projects</param>
        /// <param name="reason">Why the documents are withdrawn, kept on each document</param>
        /// <returns>Result containing success/failure details for each document</returns>
        Task<BulkOperationResult> ExecuteBulkDeleteAsync(IEnumerable<string> documentIds, string userId, bool force = false, string? reason = null);

        /// <summary>
        /// Executes bulk update operation on multiple documents
        /// </summary>
        /// <param name="documentIds">Collection of document IDs to update</param>
        /// <param name="updateRequest">Update data to apply to all documents</param>
        /// <param name="userId">ID of the user performing the operation</param>
        /// <returns>Result containing success/failure details for each document</returns>
        Task<BulkOperationResult> ExecuteBulkUpdateAsync(IEnumerable<string> documentIds, BulkUpdateRequest updateRequest, string userId);

        /// <summary>
        /// Validates that a bulk operation request is valid
        /// </summary>
        /// <param name="request">The bulk operation request to validate</param>
        /// <returns>Validation result with any errors</returns>
        Task<(bool IsValid, IEnumerable<string> Errors)> ValidateBulkOperationRequestAsync(BulkOperationRequest request);

        /// <summary>
        /// Gets the maximum allowed batch size for bulk operations
        /// </summary>
        /// <returns>Maximum batch size</returns>
        int GetMaxBatchSize();
    }
}
