using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Services
{
    public class DocumentValidationService : IDocumentValidationService
    {
        private readonly IProjectRepository _projectRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<DocumentValidationService> _logger;

        // Define valid entity types that can have documents
        private static readonly HashSet<string> ValidDocumentableTypes = new()
        {
            nameof(Dao),
            nameof(Project),
            nameof(User),
            nameof(ProjectMaster),
            nameof(Notification)
        };

        public DocumentValidationService(
            IProjectRepository projectRepository,
            IUserRepository userRepository,
            ILogger<DocumentValidationService> logger)
        {
            _projectRepository = projectRepository;
            _userRepository = userRepository;
            _logger = logger;
        }

        /// <summary>
        /// Validates that the DocumentableType is a valid entity type
        /// </summary>
        /// <param name="documentableType">The entity type to validate</param>
        /// <returns>True if valid, false otherwise</returns>
        public bool IsValidDocumentableType(string documentableType)
        {
            if (string.IsNullOrWhiteSpace(documentableType))
            {
                return false;
            }

            return ValidDocumentableTypes.Contains(documentableType);
        }

        /// <summary>
        /// Validates that the DocumentableId references an existing entity of the specified type
        /// </summary>
        /// <param name="documentableId">The entity ID to validate</param>
        /// <param name="documentableType">The entity type</param>
        /// <returns>True if the entity exists, false otherwise</returns>
        public async Task<bool> DocumentableEntityExistsAsync(string documentableId, string documentableType)
        {
            if (string.IsNullOrWhiteSpace(documentableId) || string.IsNullOrWhiteSpace(documentableType))
            {
                return false;
            }

            try
            {
                return documentableType switch
                {
                    nameof(Project) => await _projectRepository.ExistsAsync(documentableId),
                    nameof(User) => await _userRepository.ExistsAsync(documentableId),
                    nameof(Dao) => await ValidateDaoEntityAsync(documentableId),
                    nameof(ProjectMaster) => await ValidateProjectMasterEntityAsync(documentableId),
                    nameof(Notification) => await ValidateNotificationEntityAsync(documentableId),
                    _ => false
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating entity existence for {DocumentableType} with ID: {DocumentableId}", 
                    documentableType, documentableId);
                return false;
            }
        }

        /// <summary>
        /// Validates a document before creation or update
        /// </summary>
        /// <param name="document">The document to validate</param>
        /// <returns>Validation result with any errors</returns>
        public async Task<DocumentValidationResult> ValidateDocumentAsync(Document document)
        {
            var result = new DocumentValidationResult();

            if (document == null)
            {
                result.AddError("Document cannot be null");
                return result;
            }

            // Validate basic properties
            ValidateBasicProperties(document, result);

            // Validate DocumentableType
            if (!IsValidDocumentableType(document.DocumentableType))
            {
                result.AddError($"Invalid DocumentableType '{document.DocumentableType}'. Valid types are: {string.Join(", ", ValidDocumentableTypes)}");
            }

            // Validate DocumentableId exists (only if DocumentableType is valid)
            if (result.IsValid && !await DocumentableEntityExistsAsync(document.DocumentableId, document.DocumentableType))
            {
                result.AddError($"Referenced entity of type '{document.DocumentableType}' with ID '{document.DocumentableId}' does not exist");
            }

            return result;
        }

        /// <summary>
        /// Gets all valid documentable types
        /// </summary>
        /// <returns>Collection of valid entity type names</returns>
        public IEnumerable<string> GetValidDocumentableTypes()
        {
            return ValidDocumentableTypes.ToList();
        }

        private void ValidateBasicProperties(Document document, DocumentValidationResult result)
        {
            if (string.IsNullOrWhiteSpace(document.Name))
            {
                result.AddError("Document name is required");
            }
            else if (document.Name.Length > 255)
            {
                result.AddError("Document name cannot exceed 255 characters");
            }

            if (string.IsNullOrWhiteSpace(document.Url))
            {
                result.AddError("Document URL is required");
            }
            else if (document.Url.Length > 2048)
            {
                result.AddError("Document URL cannot exceed 2048 characters");
            }

            if (document.Size <= 0)
            {
                result.AddError("Document size must be greater than zero");
            }

            if (!Enum.IsDefined(typeof(DocumentCategory), document.Category))
            {
                result.AddError($"Invalid document category: {document.Category}");
            }

            if (!string.IsNullOrEmpty(document.Type) && document.Type.Length > 255)
            {
                result.AddError("Document type cannot exceed 255 characters");
            }

            if (string.IsNullOrWhiteSpace(document.DocumentableId))
            {
                result.AddError("DocumentableId is required");
            }
            else if (document.DocumentableId.Length > 450)
            {
                result.AddError("DocumentableId cannot exceed 450 characters");
            }

            if (string.IsNullOrWhiteSpace(document.DocumentableType))
            {
                result.AddError("DocumentableType is required");
            }
            else if (document.DocumentableType.Length > 100)
            {
                result.AddError("DocumentableType cannot exceed 100 characters");
            }
        }

        private async Task<bool> ValidateDaoEntityAsync(string daoId)
        {
            // For Dao entities, we use the project ID as the documentable ID
            // since Dao is not a standalone entity but part of Project
            return await _projectRepository.ExistsAsync(daoId);
        }

        private async Task<bool> ValidateProjectMasterEntityAsync(string projectMasterId)
        {
            // For now, we'll assume ProjectMaster validation through project repository
            // This can be enhanced when IProjectMasterRepository is available
            try
            {
                var projects = await _projectRepository.GetByProjectMasterAsync(projectMasterId);
                return projects.Any();
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> ValidateNotificationEntityAsync(string notificationId)
        {
            // For now, we'll return true as notification validation would require INotificationRepository
            // This can be enhanced when proper notification repository is available
            _logger.LogWarning("Notification entity validation not fully implemented for ID: {NotificationId}", notificationId);
            return true;
        }
    }

    /// <summary>
    /// Result of document validation containing any errors found
    /// </summary>
    public class DocumentValidationResult
    {
        private readonly List<string> _errors = new();

        public bool IsValid => !_errors.Any();
        public IReadOnlyList<string> Errors => _errors.AsReadOnly();

        public void AddError(string error)
        {
            if (!string.IsNullOrWhiteSpace(error))
            {
                _errors.Add(error);
            }
        }

        public string GetErrorsAsString()
        {
            return string.Join("; ", _errors);
        }
    }
}