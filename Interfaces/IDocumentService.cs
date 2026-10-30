using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Interfaces
{
    public interface IDocumentService
    {
        Task<Document> CreateDocumentAsync(CreateDocumentRequest request);
        Task<IEnumerable<Document>> CreateDocumentsAsync(
            IEnumerable<CreateDocumentRequest> requests
        );
        Task<Document?> GetByIdAsync(string id);
        Task<IEnumerable<Document>> GetByDaoIdAsync(string daoId);
        Task DeleteAsync(string id);
        Task<bool> ExistsAsync(string id);

        // New polymorphic methods for different entity types
        Task<IEnumerable<Document>> GetDocumentsByEntityAsync(string entityId, string entityType);
        Task<IEnumerable<Document>> GetDaoDocumentsAsync(string projectId);
        Task<int> GetDaoDocumentCountAsync(string projectId);
        Task<Dictionary<string, int>> GetDaoDocumentCountsAsync(IEnumerable<string> projectIds);
        Task<IEnumerable<Document>> GetProjectDocumentsAsync(string projectId);

        // Enhanced methods with validation and ownership
        Task<Document> CreateDocumentAsync(
            string name,
            string url,
            long size,
            DocumentCategory category,
            string? type,
            string documentableId,
            string documentableType,
            string uploadedBy
        );
        Task<Document> UpdateDocumentAsync(
            string documentId,
            string name,
            string url,
            long size,
            DocumentCategory category,
            string? type
        );
    }
}
