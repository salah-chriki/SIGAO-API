using Microsoft.Extensions.Logging;
using sigao.api.Interfaces;
using sigao.api.Models;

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

                // Admin users can read all documents
                if (await IsAdminUserAsync(userId))
                {
                    _logger.LogDebug("User {UserId} is admin, granting read access to document {DocumentId}", 
                        userId, documentId);
                    return true;
                }

                // Check if user owns the document through project ownership
                if (await IsDocumentOwnerAsync(documentId, userId))
                {
                    _logger.LogDebug("User {UserId} owns document {DocumentId}, granting read access", 
                        userId, documentId);
                    return true;
                }

                // Check if user has project access (same division or manager role)
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found", documentId);
                    return false;
                }

                if (await HasProjectAccessAsync(document.DocumentableId, userId))
                {
                    _logger.LogDebug("User {UserId} has project access, granting read access to document {DocumentId}", 
                        userId, documentId);
                    return true;
                }

                _logger.LogDebug("User {UserId} denied read access to document {DocumentId}", userId, documentId);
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

                // Admin users can modify all documents
                if (await IsAdminUserAsync(userId))
                {
                    _logger.LogDebug("User {UserId} is admin, granting modify access to document {DocumentId}", 
                        userId, documentId);
                    return true;
                }

                // Only document owners can modify documents (stricter than read access)
                if (await IsDocumentOwnerAsync(documentId, userId))
                {
                    _logger.LogDebug("User {UserId} owns document {DocumentId}, granting modify access", 
                        userId, documentId);
                    return true;
                }

                // Managers can modify documents in their division
                var user = await _userRepository.GetByIdAsync(userId);
                if (user?.Role == Roles.Manager)
                {
                    var document = await _documentRepository.GetByIdAsync(documentId);
                    if (document != null && await HasProjectAccessAsync(document.DocumentableId, userId))
                    {
                        _logger.LogDebug("Manager {UserId} has division access, granting modify access to document {DocumentId}", 
                            userId, documentId);
                        return true;
                    }
                }

                _logger.LogDebug("User {UserId} denied modify access to document {DocumentId}", userId, documentId);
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

                // Admin users can delete all documents
                if (await IsAdminUserAsync(userId))
                {
                    _logger.LogDebug("User {UserId} is admin, granting delete access to document {DocumentId}", 
                        userId, documentId);
                    return true;
                }

                // Only document owners can delete documents (same as modify for now)
                if (await IsDocumentOwnerAsync(documentId, userId))
                {
                    _logger.LogDebug("User {UserId} owns document {DocumentId}, granting delete access", 
                        userId, documentId);
                    return true;
                }

                // Managers can delete documents in their division
                var user = await _userRepository.GetByIdAsync(userId);
                if (user?.Role == Roles.Manager)
                {
                    var document = await _documentRepository.GetByIdAsync(documentId);
                    if (document != null && await HasProjectAccessAsync(document.DocumentableId, userId))
                    {
                        _logger.LogDebug("Manager {UserId} has division access, granting delete access to document {DocumentId}", 
                            userId, documentId);
                        return true;
                    }
                }

                _logger.LogDebug("User {UserId} denied delete access to document {DocumentId}", userId, documentId);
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