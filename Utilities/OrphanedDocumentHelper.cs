using Microsoft.Extensions.Logging;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Utilities
{
    /// <summary>
    /// Helper class for managing orphaned documents and edge cases
    /// </summary>
    public class OrphanedDocumentHelper
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<OrphanedDocumentHelper> _logger;

        public OrphanedDocumentHelper(
            IDocumentRepository documentRepository,
            IUserRepository userRepository,
            ILogger<OrphanedDocumentHelper> logger)
        {
            _documentRepository = documentRepository;
            _userRepository = userRepository;
            _logger = logger;
        }

        /// <summary>
        /// Identifies documents that are orphaned (no owner or inactive owner)
        /// </summary>
        /// <returns>List of orphaned document IDs</returns>
        public async Task<IEnumerable<string>> GetOrphanedDocumentIdsAsync()
        {
            try
            {
                _logger.LogDebug("Identifying orphaned documents");

                var allDocuments = await _documentRepository.GetAllAsync();
                var orphanedDocumentIds = new List<string>();

                foreach (var document in allDocuments)
                {
                    // Documents with no owner are orphaned
                    if (string.IsNullOrWhiteSpace(document.UploadedBy))
                    {
                        orphanedDocumentIds.Add(document.Id);
                        _logger.LogDebug("Document {DocumentId} is orphaned - no owner", document.Id);
                        continue;
                    }

                    // Check if the owner still exists and is active
                    var owner = await _userRepository.GetByIdAsync(document.UploadedBy);
                    if (owner == null || !owner.IsActive)
                    {
                        orphanedDocumentIds.Add(document.Id);
                        _logger.LogDebug("Document {DocumentId} is orphaned - owner {OwnerId} is inactive or deleted", 
                            document.Id, document.UploadedBy);
                    }
                }

                _logger.LogInformation("Found {OrphanedCount} orphaned documents out of {TotalCount} total documents", 
                    orphanedDocumentIds.Count, allDocuments.Count());

                return orphanedDocumentIds;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error identifying orphaned documents");
                return Enumerable.Empty<string>();
            }
        }

        /// <summary>
        /// Checks if a specific document is orphaned
        /// </summary>
        /// <param name="documentId">The document ID to check</param>
        /// <returns>True if the document is orphaned, false otherwise</returns>
        public async Task<bool> IsDocumentOrphanedAsync(string documentId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentId))
                {
                    return false;
                }

                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found when checking orphaned status", documentId);
                    return false;
                }

                // Documents with no owner are orphaned
                if (string.IsNullOrWhiteSpace(document.UploadedBy))
                {
                    _logger.LogDebug("Document {DocumentId} is orphaned - no owner", documentId);
                    return true;
                }

                // Check if the owner still exists and is active
                var owner = await _userRepository.GetByIdAsync(document.UploadedBy);
                if (owner == null || !owner.IsActive)
                {
                    _logger.LogDebug("Document {DocumentId} is orphaned - owner {OwnerId} is inactive or deleted", 
                        documentId, document.UploadedBy);
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if document {DocumentId} is orphaned", documentId);
                return false;
            }
        }

        /// <summary>
        /// Gets information about orphaned documents for administrative purposes
        /// </summary>
        /// <returns>Summary of orphaned documents</returns>
        public async Task<OrphanedDocumentSummary> GetOrphanedDocumentSummaryAsync()
        {
            try
            {
                _logger.LogDebug("Generating orphaned document summary");

                var allDocuments = await _documentRepository.GetAllAsync();
                var summary = new OrphanedDocumentSummary
                {
                    TotalDocuments = allDocuments.Count(),
                    OrphanedDocuments = new List<OrphanedDocumentInfo>()
                };

                foreach (var document in allDocuments)
                {
                    var orphanedInfo = await GetOrphanedDocumentInfoAsync(document);
                    if (orphanedInfo != null)
                    {
                        summary.OrphanedDocuments.Add(orphanedInfo);
                    }
                }

                summary.OrphanedCount = summary.OrphanedDocuments.Count;

                _logger.LogInformation("Generated orphaned document summary: {OrphanedCount}/{TotalCount} documents are orphaned", 
                    summary.OrphanedCount, summary.TotalDocuments);

                return summary;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating orphaned document summary");
                return new OrphanedDocumentSummary();
            }
        }

        /// <summary>
        /// Gets detailed information about a potentially orphaned document
        /// </summary>
        private async Task<OrphanedDocumentInfo?> GetOrphanedDocumentInfoAsync(Document document)
        {
            try
            {
                // Documents with no owner are orphaned
                if (string.IsNullOrWhiteSpace(document.UploadedBy))
                {
                    return new OrphanedDocumentInfo
                    {
                        DocumentId = document.Id,
                        DocumentName = document.Name,
                        OriginalOwnerId = null,
                        OrphanedReason = "No owner recorded",
                        OrphanedSince = document.CreatedAt
                    };
                }

                // Check if the owner still exists and is active
                var owner = await _userRepository.GetByIdAsync(document.UploadedBy);
                if (owner == null)
                {
                    return new OrphanedDocumentInfo
                    {
                        DocumentId = document.Id,
                        DocumentName = document.Name,
                        OriginalOwnerId = document.UploadedBy,
                        OrphanedReason = "Owner account deleted",
                        OrphanedSince = document.CreatedAt // We don't know when the user was deleted
                    };
                }

                if (!owner.IsActive)
                {
                    return new OrphanedDocumentInfo
                    {
                        DocumentId = document.Id,
                        DocumentName = document.Name,
                        OriginalOwnerId = document.UploadedBy,
                        OriginalOwnerName = owner.FullName,
                        OrphanedReason = "Owner account deactivated",
                        OrphanedSince = owner.UpdatedAt // Approximate when the user was deactivated
                    };
                }

                return null; // Document is not orphaned
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting orphaned document info for document {DocumentId}", document.Id);
                return null;
            }
        }
    }

    /// <summary>
    /// Summary information about orphaned documents in the system
    /// </summary>
    public class OrphanedDocumentSummary
    {
        public int TotalDocuments { get; set; }
        public int OrphanedCount { get; set; }
        public List<OrphanedDocumentInfo> OrphanedDocuments { get; set; } = new List<OrphanedDocumentInfo>();
    }

    /// <summary>
    /// Information about a specific orphaned document
    /// </summary>
    public class OrphanedDocumentInfo
    {
        public string DocumentId { get; set; } = string.Empty;
        public string DocumentName { get; set; } = string.Empty;
        public string? OriginalOwnerId { get; set; }
        public string? OriginalOwnerName { get; set; }
        public string OrphanedReason { get; set; } = string.Empty;
        public DateTime OrphanedSince { get; set; }
    }
}