using sigao.api.Models;
namespace sigao.api.Interfaces
{
    public interface IDocumentRepository : IRepository<Document>
    {
        /// <summary>Every file the document has had, oldest first (DocumentVersions).</summary>
        Task<IReadOnlyList<DocumentVersion>> GetVersionsAsync(string documentId);
        /// <summary>Display names of the given users (accounts that no longer exist are left out).</summary>
        Task<Dictionary<string, string>> GetUserNamesAsync(IEnumerable<string> userIds);

        // Core polymorphic query methods
        Task<IEnumerable<Document>> GetDocumentsByDocumentableIdAsync(string documentableId);
        Task<IEnumerable<Document>> GetDocumentsByDocumentableTypeAsync(string documentableType);
        Task<IEnumerable<Document>> GetByDocumentableAsync(
            string documentableId,
            string documentableType
        );

        // Specific helper methods for different entity types
        Task<IEnumerable<Document>> GetDaoDocumentsAsync(string projectId);
        Task<Dictionary<string, int>> GetDaoDocumentCountsAsync(IEnumerable<string> projectIds);
        Task<IEnumerable<Document>> GetProjectDocumentsAsync(string projectId);

        // Additional query methods
        Task<IEnumerable<Document>> GetDocumentsByCategoryAsync(DocumentCategory category);
        Task<IEnumerable<Document>> GetDocumentsByTypeAsync(
            string documentableType,
            DocumentCategory category
        );

        // Legacy method for backward compatibility
        Task<IEnumerable<Document>> GetByDaoIdAsync(string daoId);

        // New search and filtering methods
        Task<(IEnumerable<Document> Documents, int TotalCount)> SearchDocumentsAsync(
            string? searchTerm,
            DocumentCategory? category,
            string? projectId,
            string? userId,
            int offset,
            int limit,
            string sortBy,
            string sortOrder,
            IReadOnlyCollection<string>? withinProjectIds = null);

        // Bulk operation methods
        Task<IEnumerable<Document>> GetDocumentsByIdsAsync(IEnumerable<string> documentIds);
        Task<IEnumerable<Document>> GetDocumentsReferencedByActiveProjectsAsync(IEnumerable<string> documentIds);
        Task<bool> IsDocumentReferencedByActiveProjectAsync(string documentId);

        // User-specific query methods
        Task<int> GetDocumentCountByUserAsync(string userId);
        Task<long> GetTotalDocumentSizeByUserAsync(string userId);
    }
}
