using sigao.api.DTOs;

namespace sigao.api.Interfaces
{
    /// <summary>
    /// Service interface for document search and filtering operations
    /// </summary>
    public interface IDocumentSearchService
    {
        /// <summary>
        /// Search documents with filtering, pagination, and sorting
        /// </summary>
        /// <param name="request">Search request with filters and pagination</param>
        /// <param name="userId">ID of the user performing the search</param>
        /// <param name="withinProjectIds">The projects the caller may see; null = no restriction (Admin)</param>
        /// <returns>Search results with documents and pagination info</returns>
        Task<DocumentSearchResult> SearchDocumentsAsync(DocumentSearchRequest request, string userId, IReadOnlyCollection<string>? withinProjectIds);

        /// <summary>
        /// Get all available document categories with descriptions
        /// </summary>
        /// <returns>List of document category information</returns>
        Task<IEnumerable<DocumentCategoryInfo>> GetDocumentCategoriesAsync();
    }
}
