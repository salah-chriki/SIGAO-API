using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Interfaces
{
    /// <summary>
    /// Service interface for caching document-related data
    /// </summary>
    public interface IDocumentCacheService
    {
        /// <summary>
        /// Gets cached document categories
        /// </summary>
        Task<IEnumerable<DocumentCategoryInfo>?> GetCachedCategoriesAsync();

        /// <summary>
        /// Caches document categories
        /// </summary>
        Task SetCachedCategoriesAsync(IEnumerable<DocumentCategoryInfo> categories);

        /// <summary>
        /// Gets cached user permissions for a document
        /// </summary>
        Task<UserDocumentPermissions?> GetCachedUserPermissionsAsync(string userId, string documentId);

        /// <summary>
        /// Caches user permissions for a document
        /// </summary>
        Task SetCachedUserPermissionsAsync(string userId, string documentId, UserDocumentPermissions permissions);

        /// <summary>
        /// Gets cached document metadata
        /// </summary>
        Task<DocumentDto?> GetCachedDocumentMetadataAsync(string documentId);

        /// <summary>
        /// Caches document metadata
        /// </summary>
        Task SetCachedDocumentMetadataAsync(string documentId, DocumentDto document);

        /// <summary>
        /// Gets cached search results
        /// </summary>
        Task<DocumentSearchResult?> GetCachedSearchResultsAsync(string searchKey);

        /// <summary>
        /// Caches search results
        /// </summary>
        Task SetCachedSearchResultsAsync(string searchKey, DocumentSearchResult results);

        /// <summary>
        /// Invalidates cached data for a specific document
        /// </summary>
        Task InvalidateDocumentCacheAsync(string documentId);

        /// <summary>
        /// Invalidates cached permissions for a specific user
        /// </summary>
        Task InvalidateUserPermissionsCacheAsync(string userId);

        /// <summary>
        /// Clears all cached data
        /// </summary>
        Task ClearAllCacheAsync();

        /// <summary>
        /// Generates a cache key for search results
        /// </summary>
        string GenerateSearchCacheKey(DocumentSearchRequest request, string userId);
    }
}
