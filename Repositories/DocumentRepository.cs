using Microsoft.EntityFrameworkCore;
using sigao.api.Data;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Repositories
{
    public class DocumentRepository : Repository<Document>, IDocumentRepository
    {
        private readonly ILogger<DocumentRepository> _logger;
        private new readonly AppDbContext _context;

        public DocumentRepository(AppDbContext context, ILogger<DocumentRepository> logger) : base(context)
        {
            _logger = logger;
            _context = context;
        }

        /// <summary>
        /// Gets all documents associated with a specific documentable entity ID
        /// </summary>
        /// <param name="documentableId">The ID of the documentable entity</param>
        /// <returns>Collection of documents associated with the specified entity ID</returns>
        public async Task<IEnumerable<Document>> GetDocumentsByDocumentableIdAsync(string documentableId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentableId))
                {
                    _logger.LogWarning("GetDocumentsByDocumentableIdAsync called with null or empty documentableId");
                    return Enumerable.Empty<Document>();
                }

                _logger.LogDebug("Retrieving documents for documentable ID: {DocumentableId}", documentableId);

                var documents = await _dbSet
                    .Where(d => d.DocumentableId == documentableId)
                    .OrderBy(d => d.CreatedAt)
                    .ToListAsync();

                _logger.LogDebug("Retrieved {DocumentCount} documents for documentable ID: {DocumentableId}",
                    documents.Count, documentableId);

                return documents;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving documents for documentable ID: {DocumentableId}", documentableId);
                throw new InvalidOperationException($"Error retrieving documents for documentable ID '{documentableId}'", ex);
            }
        }

        /// <summary>
        /// Gets all documents of a specific documentable type
        /// </summary>
        /// <param name="documentableType">The type of documentable entity</param>
        /// <returns>Collection of documents of the specified type</returns>
        public async Task<IEnumerable<Document>> GetDocumentsByDocumentableTypeAsync(string documentableType)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentableType))
                {
                    _logger.LogWarning("GetDocumentsByDocumentableTypeAsync called with null or empty documentableType");
                    return Enumerable.Empty<Document>();
                }

                _logger.LogDebug("Retrieving documents for documentable type: {DocumentableType}", documentableType);

                var documents = await _dbSet
                    .Where(d => d.DocumentableType == documentableType)
                    .OrderBy(d => d.CreatedAt)
                    .ToListAsync();

                _logger.LogDebug("Retrieved {DocumentCount} documents for documentable type: {DocumentableType}",
                    documents.Count, documentableType);

                return documents;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving documents for documentable type: {DocumentableType}", documentableType);
                throw new InvalidOperationException($"Error retrieving documents for documentable type '{documentableType}'", ex);
            }
        }

        /// <summary>
        /// Gets documents by both documentable ID and type (most specific query)
        /// </summary>
        /// <param name="documentableId">The ID of the documentable entity</param>
        /// <param name="documentableType">The type of documentable entity</param>
        /// <returns>Collection of documents matching both criteria</returns>
        public async Task<IEnumerable<Document>> GetByDocumentableAsync(string documentableId, string documentableType)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentableId) || string.IsNullOrWhiteSpace(documentableType))
                {
                    _logger.LogWarning("GetByDocumentableAsync called with null or empty parameters. DocumentableId: {DocumentableId}, DocumentableType: {DocumentableType}",
                        documentableId ?? "null", documentableType ?? "null");
                    return Enumerable.Empty<Document>();
                }

                _logger.LogDebug("Retrieving documents for documentable ID: {DocumentableId} and type: {DocumentableType}",
                    documentableId, documentableType);

                var documents = await _dbSet
                    .Where(d => d.DocumentableId == documentableId && d.DocumentableType == documentableType)
                    .OrderBy(d => d.CreatedAt)
                    .ToListAsync();

                _logger.LogDebug("Retrieved {DocumentCount} documents for documentable ID: {DocumentableId} and type: {DocumentableType}",
                    documents.Count, documentableId, documentableType);

                return documents;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving documents for documentable ID: {DocumentableId} and type: {DocumentableType}",
                    documentableId, documentableType);
                throw new InvalidOperationException($"Error retrieving documents for documentable ID '{documentableId}' and type '{documentableType}'", ex);
            }
        }

        /// <summary>
        /// Gets documents associated with a Dao entity (using project ID)
        /// </summary>
        /// <param name="projectId">The project ID that the Dao belongs to</param>
        /// <returns>Collection of Dao documents</returns>
        public async Task<IEnumerable<Document>> GetDaoDocumentsAsync(string projectId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(projectId))
                {
                    return Enumerable.Empty<Document>();
                }

                return await _dbSet
                    .Where(d => d.DocumentableId == projectId && d.DocumentableType == nameof(Dao))
                    .OrderBy(d => d.CreatedAt)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error retrieving Dao documents for project ID '{projectId}'", ex);
            }
        }

        /// <summary>
        /// Gets the count of documents associated with a Dao entity (using project ID)
        /// </summary>
        /// <param name="projectId">The project ID that the Dao belongs to</param>
        /// <returns>Count of Dao documents</returns>
        public async Task<int> GetDaoDocumentCountAsync(string projectId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(projectId))
                {
                    return 0;
                }

                _logger.LogDebug("Getting document count for DAO project: {ProjectId}", projectId);

                var count = await _dbSet
                    .Where(d => d.DocumentableId == projectId && d.DocumentableType == nameof(Dao))
                    .CountAsync();

                _logger.LogDebug("Found {DocumentCount} documents for DAO project: {ProjectId}", count, projectId);

                return count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting document count for DAO project: {ProjectId}", projectId);
                throw new InvalidOperationException($"Error getting document count for DAO project '{projectId}'", ex);
            }
        }

        /// <summary>
        /// Gets the Dao document count for many projects in one query (same rule as GetDaoDocumentCountAsync).
        /// Projects without documents are absent from the result. Keys compare case-insensitively, like the
        /// database collation the single-project query relied on.
        /// </summary>
        public async Task<Dictionary<string, int>> GetDaoDocumentCountsAsync(IEnumerable<string> projectIds)
        {
            var ids = projectIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
            if (ids.Count == 0)
            {
                return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            }

            try
            {
                var counts = await _dbSet
                    .Where(d => d.DocumentableType == nameof(Dao) && ids.Contains(d.DocumentableId))
                    .GroupBy(d => d.DocumentableId)
                    .Select(g => new { ProjectId = g.Key, Count = g.Count() })
                    .ToListAsync();

                var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var c in counts)
                {
                    result[c.ProjectId] = result.GetValueOrDefault(c.ProjectId) + c.Count;
                }
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting document counts for {ProjectCount} DAO projects", ids.Count);
                throw new InvalidOperationException("Error getting document counts for DAO projects", ex);
            }
        }

        /// <summary>
        /// Gets documents directly associated with a Project entity
        /// </summary>
        /// <param name="projectId">The project ID</param>
        /// <returns>Collection of Project documents</returns>
        public async Task<IEnumerable<Document>> GetProjectDocumentsAsync(string projectId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(projectId))
                {
                    return Enumerable.Empty<Document>();
                }

                return await _dbSet
                    .Where(d => d.DocumentableId == projectId && d.DocumentableType == nameof(Project))
                    .OrderBy(d => d.CreatedAt)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error retrieving Project documents for project ID '{projectId}'", ex);
            }
        }

        /// <summary>
        /// Gets documents by category across all documentable types
        /// </summary>
        /// <param name="category">The document category</param>
        /// <returns>Collection of documents in the specified category</returns>
        public async Task<IEnumerable<Document>> GetDocumentsByCategoryAsync(DocumentCategory category)
        {
            try
            {
                return await _dbSet
                    .Where(d => d.Category == category)
                    .OrderBy(d => d.CreatedAt)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error retrieving documents for category '{category}'", ex);
            }
        }

        /// <summary>
        /// Gets documents by documentable type and category
        /// </summary>
        /// <param name="documentableType">The type of documentable entity</param>
        /// <param name="category">The document category</param>
        /// <returns>Collection of documents matching both criteria</returns>
        public async Task<IEnumerable<Document>> GetDocumentsByTypeAsync(string documentableType, DocumentCategory category)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentableType))
                {
                    return Enumerable.Empty<Document>();
                }

                return await _dbSet
                    .Where(d => d.DocumentableType == documentableType && d.Category == category)
                    .OrderBy(d => d.CreatedAt)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error retrieving documents for type '{documentableType}' and category '{category}'", ex);
            }
        }

        /// <summary>
        /// Legacy method for backward compatibility - gets Dao documents by project ID
        /// </summary>
        /// <param name="daoId">The project ID (used as Dao ID in the polymorphic relationship)</param>
        /// <returns>Collection of Dao documents</returns>
        public async Task<IEnumerable<Document>> GetByDaoIdAsync(string daoId)
        {
            // Delegate to the new method for consistency
            return await GetDaoDocumentsAsync(daoId);
        }

        /// <summary>
        /// Searches documents with filtering, pagination, and sorting
        /// </summary>
        /// <param name="searchTerm">Text to search in document names</param>
        /// <param name="category">Filter by document category</param>
        /// <param name="projectId">Filter by project ID (documentable ID)</param>
        /// <param name="userId">Filter by user ID (from CreatedBy if available)</param>
        /// <param name="offset">Number of records to skip</param>
        /// <param name="limit">Maximum number of records to return</param>
        /// <param name="sortBy">Field to sort by (name, uploadDate, size, category)</param>
        /// <param name="sortOrder">Sort order (asc or desc)</param>
        /// <returns>Tuple containing documents and total count</returns>
        public async Task<(IEnumerable<Document> Documents, int TotalCount)> SearchDocumentsAsync(
            string? searchTerm,
            DocumentCategory? category,
            string? projectId,
            string? userId,
            int offset,
            int limit,
            string sortBy,
            string sortOrder,
            IReadOnlyCollection<string>? withinProjectIds = null)
        {
            try
            {
                _logger.LogDebug("Searching documents with filters - SearchTerm: {SearchTerm}, Category: {Category}, ProjectId: {ProjectId}, UserId: {UserId}",
                    searchTerm, category, projectId, userId);

                var query = _dbSet.AsQueryable();

                // The caller's project scope (null: unrestricted); a document hangs off a project or its DAO
                if (withinProjectIds != null)
                {
                    query = query.Where(d => withinProjectIds.Contains(d.DocumentableId)
                        || _context.Daos.Any(x => x.Id == d.DocumentableId && withinProjectIds.Contains(x.ProjectId)));
                }

                // Apply search term filter
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    query = query.Where(d => d.Name.Contains(searchTerm));
                }

                // Apply category filter
                if (category.HasValue)
                {
                    query = query.Where(d => d.Category == category.Value);
                }

                // Apply project ID filter
                if (!string.IsNullOrWhiteSpace(projectId))
                {
                    query = query.Where(d => d.DocumentableId == projectId);
                }

                // Apply user ID filter - for now, we'll filter by documents associated with projects initiated by the user
                if (!string.IsNullOrWhiteSpace(userId))
                {
                    query = query.Where(d => _context.Projects
                        .Any(p => p.Id == d.DocumentableId && p.InitiatorId == userId));
                }

                // Get total count before pagination
                var totalCount = await query.CountAsync();

                // Apply sorting
                query = ApplySorting(query, sortBy, sortOrder);

                // Apply pagination
                var documents = await query
                    .Skip(offset)
                    .Take(limit)
                    .ToListAsync();

                _logger.LogDebug("Search returned {DocumentCount} documents out of {TotalCount} total",
                    documents.Count, totalCount);

                return (documents, totalCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching documents with filters");
                throw new InvalidOperationException("Error searching documents", ex);
            }
        }

        /// <summary>
        /// Gets documents by their IDs
        /// </summary>
        /// <param name="documentIds">Collection of document IDs</param>
        /// <returns>Collection of documents matching the IDs</returns>
        public async Task<IEnumerable<Document>> GetDocumentsByIdsAsync(IEnumerable<string> documentIds)
        {
            try
            {
                if (documentIds == null || !documentIds.Any())
                {
                    _logger.LogWarning("GetDocumentsByIdsAsync called with null or empty document IDs");
                    return Enumerable.Empty<Document>();
                }

                var idList = documentIds.ToList();
                _logger.LogDebug("Retrieving {DocumentCount} documents by IDs", idList.Count);

                var documents = await _dbSet
                    .Where(d => idList.Contains(d.Id))
                    .OrderBy(d => d.CreatedAt)
                    .ToListAsync();

                _logger.LogDebug("Retrieved {FoundCount} documents out of {RequestedCount} requested",
                    documents.Count, idList.Count);

                return documents;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving documents by IDs");
                throw new InvalidOperationException("Error retrieving documents by IDs", ex);
            }
        }

        /// <summary>
        /// Gets documents that are referenced by active projects
        /// </summary>
        /// <param name="documentIds">Collection of document IDs to check</param>
        /// <returns>Collection of documents referenced by active projects</returns>
        public async Task<IEnumerable<Document>> GetDocumentsReferencedByActiveProjectsAsync(IEnumerable<string> documentIds)
        {
            try
            {
                if (documentIds == null || !documentIds.Any())
                {
                    return Enumerable.Empty<Document>();
                }

                var idList = documentIds.ToList();
                _logger.LogDebug("Checking {DocumentCount} documents for active project references", idList.Count);

                // Get documents that belong to active projects
                var referencedDocuments = await _dbSet
                    .Where(d => idList.Contains(d.Id))
                    .Where(d => _context.Projects
                        .Any(p => p.Id == d.DocumentableId && p.Dao.Stage != "CLOSED" && p.Dao.Stage != "CANCELLED"))
                    .ToListAsync();

                _logger.LogDebug("Found {ReferencedCount} documents referenced by active projects",
                    referencedDocuments.Count);

                return referencedDocuments;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking documents for active project references");
                throw new InvalidOperationException("Error checking documents for active project references", ex);
            }
        }

        /// <summary>
        /// Checks if a document is referenced by an active project
        /// </summary>
        /// <param name="documentId">The document ID to check</param>
        /// <returns>True if the document is referenced by an active project</returns>
        public async Task<bool> IsDocumentReferencedByActiveProjectAsync(string documentId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentId))
                {
                    return false;
                }

                _logger.LogDebug("Checking if document {DocumentId} is referenced by active project", documentId);

                var isReferenced = await _dbSet
                    .Where(d => d.Id == documentId)
                    .AnyAsync(d => _context.Projects
                        .Any(p => p.Id == d.DocumentableId && p.Dao.Stage != "CLOSED" && p.Dao.Stage != "CANCELLED"));

                _logger.LogDebug("Document {DocumentId} is {Status} by active project",
                    documentId, isReferenced ? "referenced" : "not referenced");

                return isReferenced;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if document {DocumentId} is referenced by active project", documentId);
                throw new InvalidOperationException($"Error checking if document '{documentId}' is referenced by active project", ex);
            }
        }

        /// <summary>
        /// Gets the count of documents associated with projects initiated by a specific user
        /// </summary>
        /// <param name="userId">The user ID</param>
        /// <returns>Number of documents associated with projects initiated by the user</returns>
        public async Task<int> GetDocumentCountByUserAsync(string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return 0;
                }

                _logger.LogDebug("Getting document count for user {UserId}", userId);

                var count = await _dbSet
                    .Where(d => _context.Projects
                        .Any(p => p.Id == d.DocumentableId && p.InitiatorId == userId))
                    .CountAsync();

                _logger.LogDebug("User {UserId} has {DocumentCount} documents", userId, count);

                return count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting document count for user {UserId}", userId);
                throw new InvalidOperationException($"Error getting document count for user '{userId}'", ex);
            }
        }

        /// <summary>
        /// Gets the total size of documents associated with projects initiated by a specific user
        /// </summary>
        /// <param name="userId">The user ID</param>
        /// <returns>Total size in bytes of documents associated with projects initiated by the user</returns>
        public async Task<long> GetTotalDocumentSizeByUserAsync(string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return 0;
                }

                _logger.LogDebug("Getting total document size for user {UserId}", userId);

                var totalSize = await _dbSet
                    .Where(d => _context.Projects
                        .Any(p => p.Id == d.DocumentableId && p.InitiatorId == userId))
                    .SumAsync(d => d.Size);

                _logger.LogDebug("User {UserId} has {TotalSize} bytes of documents", userId, totalSize);

                return totalSize;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting total document size for user {UserId}", userId);
                throw new InvalidOperationException($"Error getting total document size for user '{userId}'", ex);
            }
        }

        /// <summary>
        /// Applies sorting to the document query
        /// </summary>
        /// <param name="query">The document query</param>
        /// <param name="sortBy">Field to sort by</param>
        /// <param name="sortOrder">Sort order (asc or desc)</param>
        /// <returns>Sorted query</returns>
        private IQueryable<Document> ApplySorting(IQueryable<Document> query, string sortBy, string sortOrder)
        {
            var isDescending = string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase);

            return sortBy?.ToLowerInvariant() switch
            {
                "name" => isDescending ? query.OrderByDescending(d => d.Name) : query.OrderBy(d => d.Name),
                "uploaddate" => isDescending ? query.OrderByDescending(d => d.CreatedAt) : query.OrderBy(d => d.CreatedAt),
                "size" => isDescending ? query.OrderByDescending(d => d.Size) : query.OrderBy(d => d.Size),
                "category" => isDescending ? query.OrderByDescending(d => d.Category) : query.OrderBy(d => d.Category),
                _ => query.OrderByDescending(d => d.CreatedAt) // Default sort by upload date descending
            };
        }
    }
}
