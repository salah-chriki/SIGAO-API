using sigao.api.DTOs;

namespace sigao.api.Interfaces
{
    /// <summary>
    /// Service interface for core document management operations including download, update, and delete
    /// </summary>
    public interface IDocumentManagementService
    {
        /// <summary>
        /// Gets a document for download with security checks and file streaming
        /// </summary>
        /// <param name="documentId">The ID of the document to download</param>
        /// <param name="userId">The ID of the user requesting the download</param>
        /// <returns>Document download result with file stream or error information</returns>
        Task<DocumentDownloadResult> GetDocumentForDownloadAsync(string documentId, string userId);

        /// <summary>
        /// Updates document metadata with validation and permission checks
        /// </summary>
        /// <param name="documentId">The ID of the document to update</param>
        /// <param name="request">The update request containing new metadata</param>
        /// <param name="userId">The ID of the user performing the update</param>
        /// <returns>Updated document DTO</returns>
        Task<DocumentDto> UpdateDocumentMetadataAsync(string documentId, UpdateDocumentRequest request, string userId);

        /// <summary>
        /// Deletes a document with validation and permission checks
        /// </summary>
        /// <param name="documentId">The ID of the document to delete</param>
        /// <param name="userId">The ID of the user performing the deletion</param>
        /// <param name="reason">Why the document is withdrawn (kept on the document and in the audit log)</param>
        /// <returns>Document deletion result with success status and details</returns>
        Task<DocumentDeletionResult> DeleteDocumentAsync(string documentId, string userId, string? reason = null);

        /// <summary>
        /// Checks if a user can access a specific document
        /// </summary>
        /// <param name="documentId">The ID of the document to check</param>
        /// <param name="userId">The ID of the user to check access for</param>
        /// <returns>True if the user can access the document</returns>
        Task<bool> CanUserAccessDocumentAsync(string documentId, string userId);

        /// <summary>
        /// Checks if a user can modify a specific document
        /// </summary>
        /// <param name="documentId">The ID of the document to check</param>
        /// <param name="userId">The ID of the user to check modify access for</param>
        /// <returns>True if the user can modify the document</returns>
        Task<bool> CanUserModifyDocumentAsync(string documentId, string userId);

        /// <summary>
        /// Replaces a document file while keeping existing metadata
        /// </summary>
        /// <param name="documentId">The ID of the document to replace</param>
        /// <param name="newFile">The new file to replace the existing one</param>
        /// <param name="userId">The ID of the user performing the replacement</param>
        /// <returns>Updated document DTO</returns>
        Task<DocumentDto> ReplaceDocumentFileAsync(string documentId, IFormFile newFile, string userId);
    }
}
