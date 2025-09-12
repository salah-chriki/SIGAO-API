using Microsoft.Extensions.Logging;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Exceptions;
using sigao.api.DTOs;

namespace sigao.api.Services
{
    /// <summary>
    /// Service for handling document access permissions based on user roles and ownership
    /// </summary>
    public class DocumentPermissionService : IPermissionService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IUserRepository _userRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly ILogger<DocumentPermissionService> _logger;

        // Define role constants for permission checking
        private static class Roles
        {
            public const string Admin = "Admin";
            public const string Manager = "Manager";
            public const string User = "User";
        }

        public DocumentPermissionService(
            IDocumentRepository documentRepository,
            IUserRepository userRepository,
            IProjectRepository projectRepository,
            ILogger<DocumentPermissionService> logger)
        {
            _documentRepository = documentRepository;
            _userRepository = userRepository;
            _projectRepository = projectRepository;
            _logger = logger;
        }

        /// <summary>
        /// Checks if a user can read/view a specific document
        /// </summary>
        public async Task<bool> CanReadDocumentAsync(string documentId, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(userId))
                {
                    _logger.LogWarning("CanReadDocumentAsync called with null or empty parameters");
                    return false;
                }

                _logger.LogDebug("Checking read permission for document {DocumentId} and user {UserId}", 
                    documentId, userId);

                // Check if user is administrator (has access to all documents)
                if (await IsAdminUserAsync(userId))
                {
                    _logger.LogDebug("Administrator {UserId} granted read access to document {DocumentId}", userId, documentId);
                    return true;
                }

                // Get the document to check project access
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found", documentId);
                    return false;
                }

                // Check if user has access to the project that contains this document
                var hasProjectAccess = await HasProjectAccessAsync(document.DocumentableId, userId);
                if (hasProjectAccess)
                {
                    _logger.LogDebug("User {UserId} granted read access to document {DocumentId} via project access", userId, documentId);
                    return true;
                }

                _logger.LogDebug("User {UserId} denied read access to document {DocumentId} - no project access", userId, documentId);
                return false;

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking read permission for document {DocumentId} and user {UserId}", 
                    documentId, userId);
                return false;
            }
        }

        /// <summary>
        /// Checks if a user can modify a specific document (update metadata)
        /// </summary>
        public async Task<bool> CanModifyDocumentAsync(string documentId, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(userId))
                {
                    _logger.LogWarning("CanModifyDocumentAsync called with null or empty parameters");
                    return false;
                }

                _logger.LogDebug("Checking modify permission for document {DocumentId} and user {UserId}", 
                    documentId, userId);

                // Check if user is administrator (has override capability)
                if (await IsAdminUserAsync(userId))
                {
                    _logger.LogDebug("Administrator {UserId} granted modify access to document {DocumentId}", userId, documentId);
                    return true;
                }

                // Get the document to check ownership
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found", documentId);
                    return false;
                }

                // Validate document ownership with edge case handling
                var hasOwnership = await ValidateDocumentOwnershipAsync(document, userId);
                if (hasOwnership)
                {
                    _logger.LogDebug("User {UserId} granted modify access to document {DocumentId}", userId, documentId);
                    return true;
                }

                // User is not owner and not admin
                _logger.LogWarning("User {UserId} denied modify access to document {DocumentId} - not owner or admin", userId, documentId);
                return false;

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking modify permission for document {DocumentId} and user {UserId}", 
                    documentId, userId);
                return false;
            }
        }

        /// <summary>
        /// Validates modify permission and throws specific exception if denied
        /// </summary>
        public async Task ValidateModifyPermissionAsync(string documentId, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(userId))
                {
                    _logger.LogWarning("ValidateModifyPermissionAsync called with null or empty parameters");
                    throw new DocumentOwnershipException(
                        "Invalid parameters for permission validation",
                        DocumentErrorCodes.ValidationError,
                        documentId ?? string.Empty,
                        userId ?? string.Empty,
                        "modify");
                }

                _logger.LogDebug("Validating modify permission for document {DocumentId} and user {UserId}", 
                    documentId, userId);

                // Check if user is administrator (has override capability)
                if (await IsAdminUserAsync(userId))
                {
                    _logger.LogDebug("Administrator {UserId} granted modify access to document {DocumentId}", userId, documentId);
                    return;
                }

                // Get the document to check ownership
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found for modify validation", documentId);
                    throw new DocumentOwnershipException(
                        "Document not found",
                        DocumentErrorCodes.DocumentNotFound,
                        documentId,
                        userId,
                        "modify");
                }

                // Handle orphaned documents (no owner) - only admins can modify
                if (string.IsNullOrWhiteSpace(document.UploadedBy))
                {
                    _logger.LogWarning("Unauthorized access attempt: User {UserId} tried to modify orphaned document {DocumentId}", userId, documentId);
                    throw new DocumentOwnershipException(
                        "Only administrators can modify documents with no owner",
                        DocumentErrorCodes.OrphanedDocumentAccess,
                        documentId,
                        userId,
                        "modify");
                }

                // Check if the document owner still exists and is active
                var documentOwnerActive = await IsUserActiveAsync(document.UploadedBy);
                if (!documentOwnerActive)
                {
                    _logger.LogWarning("Unauthorized access attempt: User {UserId} tried to modify document {DocumentId} with inactive/deleted owner {OwnerId}", 
                        userId, documentId, document.UploadedBy);
                    throw new DocumentOwnershipException(
                        "Only administrators can modify documents whose original owner is no longer active",
                        DocumentErrorCodes.OrphanedDocumentAccess,
                        documentId,
                        userId,
                        "modify");
                }

                // Check if user is the document owner
                if (document.UploadedBy == userId)
                {
                    _logger.LogDebug("Document owner {UserId} granted modify access to document {DocumentId}", userId, documentId);
                    return;
                }

                // User is not owner and not admin
                _logger.LogWarning("Unauthorized access attempt: User {UserId} tried to modify document {DocumentId} owned by {OwnerId}", 
                    userId, documentId, document.UploadedBy);
                throw new DocumentOwnershipException(
                    "You can only modify documents that you uploaded",
                    DocumentErrorCodes.NotDocumentOwner,
                    documentId,
                    userId,
                    "modify");

            }
            catch (DocumentOwnershipException)
            {
                throw; // Re-throw ownership exceptions
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating modify permission for document {DocumentId} and user {UserId}", 
                    documentId, userId);
                throw new DocumentOwnershipException(
                    "Permission validation failed due to system error",
                    DocumentErrorCodes.OwnershipValidationFailed,
                    documentId,
                    userId,
                    "modify",
                    ex);
            }
        }

        /// <summary>
        /// Checks if a user can delete a specific document
        /// </summary>
        public async Task<bool> CanDeleteDocumentAsync(string documentId, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(userId))
                {
                    _logger.LogWarning("CanDeleteDocumentAsync called with null or empty parameters");
                    return false;
                }

                _logger.LogDebug("Checking delete permission for document {DocumentId} and user {UserId}", 
                    documentId, userId);

                // Check if user is administrator (has override capability)
                if (await IsAdminUserAsync(userId))
                {
                    _logger.LogDebug("Administrator {UserId} granted delete access to document {DocumentId}", userId, documentId);
                    return true;
                }

                // Get the document to check ownership
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found", documentId);
                    return false;
                }

                // Validate document ownership with edge case handling
                var hasOwnership = await ValidateDocumentOwnershipAsync(document, userId);
                if (hasOwnership)
                {
                    _logger.LogDebug("User {UserId} granted delete access to document {DocumentId}", userId, documentId);
                    return true;
                }

                // User is not owner and not admin
                _logger.LogWarning("User {UserId} denied delete access to document {DocumentId} - not owner or admin", userId, documentId);
                return false;

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking delete permission for document {DocumentId} and user {UserId}", 
                    documentId, userId);
                return false;
            }
        }

        /// <summary>
        /// Validates delete permission and throws specific exception if denied
        /// </summary>
        public async Task ValidateDeletePermissionAsync(string documentId, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(userId))
                {
                    _logger.LogWarning("ValidateDeletePermissionAsync called with null or empty parameters");
                    throw new DocumentOwnershipException(
                        "Invalid parameters for permission validation",
                        DocumentErrorCodes.ValidationError,
                        documentId ?? string.Empty,
                        userId ?? string.Empty,
                        "delete");
                }

                _logger.LogDebug("Validating delete permission for document {DocumentId} and user {UserId}", 
                    documentId, userId);

                // Check if user is administrator (has override capability)
                if (await IsAdminUserAsync(userId))
                {
                    _logger.LogDebug("Administrator {UserId} granted delete access to document {DocumentId}", userId, documentId);
                    return;
                }

                // Get the document to check ownership
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found for delete validation", documentId);
                    throw new DocumentOwnershipException(
                        "Document not found",
                        DocumentErrorCodes.DocumentNotFound,
                        documentId,
                        userId,
                        "delete");
                }

                // Handle orphaned documents (no owner) - only admins can delete
                if (string.IsNullOrWhiteSpace(document.UploadedBy))
                {
                    _logger.LogWarning("Unauthorized access attempt: User {UserId} tried to delete orphaned document {DocumentId}", userId, documentId);
                    throw new DocumentOwnershipException(
                        "Only administrators can delete documents with no owner",
                        DocumentErrorCodes.OrphanedDocumentAccess,
                        documentId,
                        userId,
                        "delete");
                }

                // Check if the document owner still exists and is active
                var documentOwnerActive = await IsUserActiveAsync(document.UploadedBy);
                if (!documentOwnerActive)
                {
                    _logger.LogWarning("Unauthorized access attempt: User {UserId} tried to delete document {DocumentId} with inactive/deleted owner {OwnerId}", 
                        userId, documentId, document.UploadedBy);
                    throw new DocumentOwnershipException(
                        "Only administrators can delete documents whose original owner is no longer active",
                        DocumentErrorCodes.OrphanedDocumentAccess,
                        documentId,
                        userId,
                        "delete");
                }

                // Check if user is the document owner
                if (document.UploadedBy == userId)
                {
                    _logger.LogDebug("Document owner {UserId} granted delete access to document {DocumentId}", userId, documentId);
                    return;
                }

                // User is not owner and not admin
                _logger.LogWarning("Unauthorized access attempt: User {UserId} tried to delete document {DocumentId} owned by {OwnerId}", 
                    userId, documentId, document.UploadedBy);
                throw new DocumentOwnershipException(
                    "You can only delete documents that you uploaded",
                    DocumentErrorCodes.NotDocumentOwner,
                    documentId,
                    userId,
                    "delete");

            }
            catch (DocumentOwnershipException)
            {
                throw; // Re-throw ownership exceptions
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating delete permission for document {DocumentId} and user {UserId}", 
                    documentId, userId);
                throw new DocumentOwnershipException(
                    "Permission validation failed due to system error",
                    DocumentErrorCodes.OwnershipValidationFailed,
                    documentId,
                    userId,
                    "delete",
                    ex);
            }
        }

        /// <summary>
        /// Gets all document IDs that a user has access to read
        /// </summary>
        public async Task<IEnumerable<string>> GetAccessibleDocumentIdsAsync(string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                {
                    _logger.LogWarning("GetAccessibleDocumentIdsAsync called with null or empty userId");
                    return Enumerable.Empty<string>();
                }

                _logger.LogDebug("Getting accessible document IDs for user {UserId}", userId);

                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    _logger.LogWarning("User {UserId} not found", userId);
                    return Enumerable.Empty<string>();
                }

                // Admin users can access all documents
                if (user.Role == Roles.Admin)
                {
                    var allDocuments = await _documentRepository.GetAllAsync();
                    var allDocumentIds = allDocuments.Select(d => d.Id).ToList();
                    _logger.LogDebug("Admin user {UserId} has access to {DocumentCount} documents", 
                        userId, allDocumentIds.Count);
                    return allDocumentIds;
                }

                // Get projects the user has access to
                var accessibleProjects = await GetAccessibleProjectsAsync(userId);
                var accessibleProjectIds = accessibleProjects.Select(p => p.Id).ToList();

                if (!accessibleProjectIds.Any())
                {
                    _logger.LogDebug("User {UserId} has no accessible projects", userId);
                    return Enumerable.Empty<string>();
                }

                // Get documents from accessible projects
                var accessibleDocuments = new List<Document>();
                foreach (var projectId in accessibleProjectIds)
                {
                    var projectDocuments = await _documentRepository.GetDocumentsByDocumentableIdAsync(projectId);
                    accessibleDocuments.AddRange(projectDocuments);
                }

                var documentIds = accessibleDocuments.Select(d => d.Id).Distinct().ToList();
                _logger.LogDebug("User {UserId} has access to {DocumentCount} documents", userId, documentIds.Count);

                return documentIds;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting accessible document IDs for user {UserId}", userId);
                return Enumerable.Empty<string>();
            }
        }

        /// <summary>
        /// Checks if a user has access to a specific project
        /// </summary>
        public async Task<bool> HasProjectAccessAsync(string projectId, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(projectId) || string.IsNullOrWhiteSpace(userId))
                {
                    _logger.LogWarning("HasProjectAccessAsync called with null or empty parameters");
                    return false;
                }

                _logger.LogDebug("Checking project access for project {ProjectId} and user {UserId}", 
                    projectId, userId);

                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    _logger.LogWarning("User {UserId} not found", userId);
                    return false;
                }

                // Admin users have access to all projects
                if (user.Role == Roles.Admin)
                {
                    _logger.LogDebug("User {UserId} is admin, granting project access to {ProjectId}", 
                        userId, projectId);
                    return true;
                }

                var project = await _projectRepository.GetByIdAsync(projectId);
                if (project == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found", projectId);
                    return false;
                }

                // Project initiator has access
                if (project.InitiatorId == userId)
                {
                    _logger.LogDebug("User {UserId} is project initiator, granting access to {ProjectId}", 
                        userId, projectId);
                    return true;
                }

                // Users in the same division have access if they are managers or if it's their division
                if (!string.IsNullOrWhiteSpace(user.DivisionId))
                {
                    var initiator = await _userRepository.GetByIdAsync(project.InitiatorId ?? string.Empty);
                    if (initiator?.DivisionId == user.DivisionId)
                    {
                        // Managers can access all projects in their division
                        if (user.Role == Roles.Manager)
                        {
                            _logger.LogDebug("Manager {UserId} has division access to project {ProjectId}", 
                                userId, projectId);
                            return true;
                        }

                        // Regular users can access projects in their division
                        _logger.LogDebug("User {UserId} has division access to project {ProjectId}", 
                            userId, projectId);
                        return true;
                    }
                }

                _logger.LogDebug("User {UserId} denied access to project {ProjectId}", userId, projectId);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking project access for project {ProjectId} and user {UserId}", 
                    projectId, userId);
                return false;
            }
        }

        /// <summary>
        /// Checks if a user is an administrator
        /// </summary>
        public async Task<bool> IsAdminUserAsync(string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return false;
                }

                var user = await _userRepository.GetByIdAsync(userId);
                var isAdmin = user?.Role == Roles.Admin;

                _logger.LogDebug("User {UserId} admin status: {IsAdmin}", userId, isAdmin);
                return isAdmin;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking admin status for user {UserId}", userId);
                return false;
            }
        }

        /// <summary>
        /// Checks if a user exists and is active in the system
        /// </summary>
        private async Task<bool> IsUserActiveAsync(string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return false;
                }

                var user = await _userRepository.GetByIdAsync(userId);
                var isActive = user?.IsActive == true;

                _logger.LogDebug("User {UserId} active status: {IsActive}", userId, isActive);
                return isActive;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking user active status for user {UserId}", userId);
                return false;
            }
        }

        /// <summary>
        /// Validates document ownership, handling edge cases for orphaned and deleted user scenarios
        /// </summary>
        private async Task<bool> ValidateDocumentOwnershipAsync(Document document, string userId)
        {
            try
            {
                // Handle orphaned documents (no owner) - only admins can access
                if (string.IsNullOrWhiteSpace(document.UploadedBy))
                {
                    _logger.LogDebug("Document {DocumentId} is orphaned (no owner), checking admin access for user {UserId}", 
                        document.Id, userId);
                    return await IsAdminUserAsync(userId);
                }

                // Check if the document owner still exists and is active
                var documentOwnerActive = await IsUserActiveAsync(document.UploadedBy);
                if (!documentOwnerActive)
                {
                    _logger.LogWarning("Document {DocumentId} owner {OwnerId} is inactive or deleted, treating as orphaned document", 
                        document.Id, document.UploadedBy);
                    // Treat documents with inactive/deleted owners as orphaned - only admins can access
                    return await IsAdminUserAsync(userId);
                }

                // Standard ownership check - user must be the owner
                var isOwner = document.UploadedBy == userId;
                _logger.LogDebug("Document {DocumentId} ownership check for user {UserId}: {IsOwner}", 
                    document.Id, userId, isOwner);
                return isOwner;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating document ownership for document {DocumentId} and user {UserId}", 
                    document.Id, userId);
                return false;
            }
        }

        /// <summary>
        /// Checks if a user owns a specific document (through project ownership)
        /// </summary>
        public async Task<bool> IsDocumentOwnerAsync(string documentId, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(userId))
                {
                    return false;
                }

                _logger.LogDebug("Checking document ownership for document {DocumentId} and user {UserId}", 
                    documentId, userId);

                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found", documentId);
                    return false;
                }

                // Check if the user is the initiator of the project that owns this document
                var project = await _projectRepository.GetByIdAsync(document.DocumentableId);
                if (project == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found for document {DocumentId}", 
                        document.DocumentableId, documentId);
                    return false;
                }

                var isOwner = project.InitiatorId == userId;
                _logger.LogDebug("User {UserId} ownership of document {DocumentId}: {IsOwner}", 
                    userId, documentId, isOwner);

                return isOwner;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking document ownership for document {DocumentId} and user {UserId}", 
                    documentId, userId);
                return false;
            }
        }

        /// <summary>
        /// Gets all projects that a user has access to
        /// </summary>
        private async Task<IEnumerable<Project>> GetAccessibleProjectsAsync(string userId)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    return Enumerable.Empty<Project>();
                }

                var allProjects = await _projectRepository.GetAllAsync();

                // Admin users can access all projects
                if (user.Role == Roles.Admin)
                {
                    return allProjects;
                }

                var accessibleProjects = new List<Project>();

                foreach (var project in allProjects)
                {
                    // User is the project initiator
                    if (project.InitiatorId == userId)
                    {
                        accessibleProjects.Add(project);
                        continue;
                    }

                    // User is in the same division as the project initiator
                    if (!string.IsNullOrWhiteSpace(user.DivisionId))
                    {
                        var initiator = await _userRepository.GetByIdAsync(project.InitiatorId ?? string.Empty);
                        if (initiator?.DivisionId == user.DivisionId)
                        {
                            accessibleProjects.Add(project);
                        }
                    }
                }

                return accessibleProjects;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting accessible projects for user {UserId}", userId);
                return Enumerable.Empty<Project>();
            }
        }
    }
}