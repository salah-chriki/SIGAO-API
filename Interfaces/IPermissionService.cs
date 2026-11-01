namespace sigao.api.Interfaces
{
    /// <summary>
    /// Service for handling document access permissions based on user roles and ownership
    /// </summary>
    public interface IPermissionService
    {
        /// <summary>
        /// Checks if a user can read/view a specific document
        /// </summary>
        /// <param name="documentId">The document ID to check</param>
        /// <param name="userId">The user ID requesting access</param>
        /// <returns>True if the user can read the document</returns>
        Task<bool> CanReadDocumentAsync(string documentId, string userId);

        /// <summary>
        /// Checks if a user can modify a specific document (update metadata)
        /// </summary>
        /// <param name="documentId">The document ID to check</param>
        /// <param name="userId">The user ID requesting access</param>
        /// <returns>True if the user can modify the document</returns>
        Task<bool> CanModifyDocumentAsync(string documentId, string userId);

        /// <summary>
        /// Checks if a user can delete a specific document
        /// </summary>
        /// <param name="documentId">The document ID to check</param>
        /// <param name="userId">The user ID requesting access</param>
        /// <returns>True if the user can delete the document</returns>
        Task<bool> CanDeleteDocumentAsync(string documentId, string userId);

        /// <summary>
        /// Gets all document IDs that a user has access to read
        /// </summary>
        /// <param name="userId">The user ID</param>
        /// <returns>Collection of document IDs the user can access</returns>
        Task<IEnumerable<string>> GetAccessibleDocumentIdsAsync(string userId);

        /// <summary>
        /// Checks if a user has access to a specific project
        /// </summary>
        /// <param name="projectId">The project ID to check</param>
        /// <param name="userId">The user ID requesting access</param>
        /// <returns>True if the user has access to the project</returns>
        Task<bool> HasProjectAccessAsync(string projectId, string userId);

        /// <summary>
        /// Checks if a user is an administrator
        /// </summary>
        /// <param name="userId">The user ID to check</param>
        /// <returns>True if the user is an administrator</returns>
        Task<bool> IsAdminUserAsync(string userId);

        /// <summary>
        /// Checks if a user owns a specific document (through project ownership)
        /// </summary>
        /// <param name="documentId">The document ID to check</param>
        /// <param name="userId">The user ID to check</param>
        /// <returns>True if the user owns the document</returns>
        Task<bool> IsDocumentOwnerAsync(string documentId, string userId);

        /// <summary>
        /// Validates modify permission and throws specific exception if denied
        /// </summary>
        /// <param name="documentId">The document ID to validate</param>
        /// <param name="userId">The user ID requesting access</param>
        /// <exception cref="DocumentOwnershipException">Thrown when permission is denied</exception>
        Task ValidateModifyPermissionAsync(string documentId, string userId);

        /// <summary>
        /// Validates delete permission and throws specific exception if denied
        /// </summary>
        /// <param name="documentId">The document ID to validate</param>
        /// <param name="userId">The user ID requesting access</param>
        /// <exception cref="DocumentOwnershipException">Thrown when permission is denied</exception>
        Task ValidateDeletePermissionAsync(string documentId, string userId);
    }
}
