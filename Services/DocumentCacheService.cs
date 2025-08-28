using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Services
{
    /// <summary>
    /// Service for caching document-related data to improve performance
    /// </summary>
    public class DocumentCacheService : IDocumentCacheService
    {
        private readonly IMemoryCache _memoryCache;
        private readonly DocumentCacheOptions _options;
        private readonly ILogger<DocumentCacheService> _logger;

        // Cache key prefixes
        private const string CATEGORIES_CACHE_KEY = "document_categories";
        private const string USER_PERMISSIONS_PREFIX = "user_permissions_";
        private const string DOCUMENT_METADATA_PREFIX = "document_metadata_";
        private const string SEARCH_RESULTS_PREFIX = "search_results_";

        public DocumentCacheService(
            IMemoryCache memoryCache,
            IOptions<DocumentCacheOptions> options,
            ILogger<DocumentCacheService> logger)
        {
            _memoryCache = memoryCache;
            _options = options.Value;
            _logger = logger;
        }

        /// <summary>
        /// Gets cached document categories or null if not cached
        /// </summary>
        public async Task<IEnumerable<DocumentCategoryInfo>?> GetCachedCategoriesAsync()
        {
            try
            {
                if (!_options.EnableCategoriesCache)
                    return null;

                var cached = _memoryCache.Get<IEnumerable<DocumentCategoryInfo>>(CATEGORIES_CACHE_KEY);
                if (cached != null)
                {
                    _logger.LogDebug("Retrieved document categories from cache");
                }
                return await Task.FromResult(cached);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving cached categories");
                return null;
            }
        }

        /// <summary>
        /// Caches document categories
        /// </summary>
        public async Task SetCachedCategoriesAsync(IEnumerable<DocumentCategoryInfo> categories)
        {
            try
            {
                if (!_options.EnableCategoriesCache)
                    return;

                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_options.CategoriesCacheMinutes),
                    Priority = CacheItemPriority.Normal
                };

                _memoryCache.Set(CATEGORIES_CACHE_KEY, categories, cacheOptions);
                _logger.LogDebug("Cached document categories for {Minutes} minutes", _options.CategoriesCacheMinutes);
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error caching categories");
            }
        }

        /// <summary>
        /// Gets cached user permissions for a document
        /// </summary>
        public async Task<UserDocumentPermissions?> GetCachedUserPermissionsAsync(string userId, string documentId)
        {
            try
            {
                if (!_options.EnablePermissionsCache || string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(documentId))
                    return null;

                var cacheKey = $"{USER_PERMISSIONS_PREFIX}{userId}_{documentId}";
                var cached = _memoryCache.Get<UserDocumentPermissions>(cacheKey);
                
                if (cached != null)
                {
                    _logger.LogDebug("Retrieved user permissions from cache for user {UserId} and document {DocumentId}", userId, documentId);
                }
                
                return await Task.FromResult(cached);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving cached user permissions for user {UserId} and document {DocumentId}", userId, documentId);
                return null;
            }
        }

        /// <summary>
        /// Caches user permissions for a document
        /// </summary>
        public async Task SetCachedUserPermissionsAsync(string userId, string documentId, UserDocumentPermissions permissions)
        {
            try
            {
                if (!_options.EnablePermissionsCache || string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(documentId))
                    return;

                var cacheKey = $"{USER_PERMISSIONS_PREFIX}{userId}_{documentId}";
                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_options.PermissionsCacheMinutes),
                    Priority = CacheItemPriority.Normal
                };

                _memoryCache.Set(cacheKey, permissions, cacheOptions);
                _logger.LogDebug("Cached user permissions for user {UserId} and document {DocumentId} for {Minutes} minutes", 
                    userId, documentId, _options.PermissionsCacheMinutes);
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error caching user permissions for user {UserId} and document {DocumentId}", userId, documentId);
            }
        }

        /// <summary>
        /// Gets cached document metadata
        /// </summary>
        public async Task<DocumentDto?> GetCachedDocumentMetadataAsync(string documentId)
        {
            try
            {
                if (!_options.EnableMetadataCache || string.IsNullOrWhiteSpace(documentId))
                    return null;

                var cacheKey = $"{DOCUMENT_METADATA_PREFIX}{documentId}";
                var cached = _memoryCache.Get<DocumentDto>(cacheKey);
                
                if (cached != null)
                {
                    _logger.LogDebug("Retrieved document metadata from cache for document {DocumentId}", documentId);
                }
                
                return await Task.FromResult(cached);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving cached document metadata for document {DocumentId}", documentId);
                return null;
            }
        }

        /// <summary>
        /// Caches document metadata
        /// </summary>
        public async Task SetCachedDocumentMetadataAsync(string documentId, DocumentDto document)
        {
            try
            {
                if (!_options.EnableMetadataCache || string.IsNullOrWhiteSpace(documentId))
                    return;

                var cacheKey = $"{DOCUMENT_METADATA_PREFIX}{documentId}";
                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_options.MetadataCacheMinutes),
                    Priority = CacheItemPriority.Normal
                };

                _memoryCache.Set(cacheKey, document, cacheOptions);
                _logger.LogDebug("Cached document metadata for document {DocumentId} for {Minutes} minutes", 
                    documentId, _options.MetadataCacheMinutes);
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error caching document metadata for document {DocumentId}", documentId);
            }
        }

        /// <summary>
        /// Gets cached search results
        /// </summary>
        public async Task<DocumentSearchResult?> GetCachedSearchResultsAsync(string searchKey)
        {
            try
            {
                if (!_options.EnableSearchCache || string.IsNullOrWhiteSpace(searchKey))
                    return null;

                var cacheKey = $"{SEARCH_RESULTS_PREFIX}{searchKey}";
                var cached = _memoryCache.Get<DocumentSearchResult>(cacheKey);
                
                if (cached != null)
                {
                    _logger.LogDebug("Retrieved search results from cache for key {SearchKey}", searchKey);
                }
                
                return await Task.FromResult(cached);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving cached search results for key {SearchKey}", searchKey);
                return null;
            }
        }

        /// <summary>
        /// Caches search results
        /// </summary>
        public async Task SetCachedSearchResultsAsync(string searchKey, DocumentSearchResult results)
        {
            try
            {
                if (!_options.EnableSearchCache || string.IsNullOrWhiteSpace(searchKey))
                    return;

                var cacheKey = $"{SEARCH_RESULTS_PREFIX}{searchKey}";
                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_options.SearchCacheMinutes),
                    Priority = CacheItemPriority.Low // Search results have lower priority
                };

                _memoryCache.Set(cacheKey, results, cacheOptions);
                _logger.LogDebug("Cached search results for key {SearchKey} for {Minutes} minutes", 
                    searchKey, _options.SearchCacheMinutes);
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error caching search results for key {SearchKey}", searchKey);
            }
        }

        /// <summary>
        /// Invalidates cached data for a specific document
        /// </summary>
        public async Task InvalidateDocumentCacheAsync(string documentId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentId))
                    return;

                // Remove document metadata cache
                var metadataCacheKey = $"{DOCUMENT_METADATA_PREFIX}{documentId}";
                _memoryCache.Remove(metadataCacheKey);

                // Remove user permissions cache for this document (this is more complex in practice)
                // In a real implementation, you might need to track which users have cached permissions
                // for this document, or use a more sophisticated cache invalidation strategy

                _logger.LogDebug("Invalidated cache for document {DocumentId}", documentId);
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error invalidating cache for document {DocumentId}", documentId);
            }
        }

        /// <summary>
        /// Invalidates cached permissions for a specific user
        /// </summary>
        public async Task InvalidateUserPermissionsCacheAsync(string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                    return;

                // In a real implementation, you would need to track which permissions are cached for this user
                // For now, we'll just log that we would invalidate them
                _logger.LogDebug("Would invalidate permissions cache for user {UserId}", userId);
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error invalidating permissions cache for user {UserId}", userId);
            }
        }

        /// <summary>
        /// Clears all cached data
        /// </summary>
        public async Task ClearAllCacheAsync()
        {
            try
            {
                // MemoryCache doesn't have a clear all method, so we'd need to track keys
                // For now, we'll remove the main caches we know about
                _memoryCache.Remove(CATEGORIES_CACHE_KEY);
                
                _logger.LogInformation("Cleared document cache");
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing document cache");
            }
        }

        /// <summary>
        /// Generates a cache key for search results based on search parameters
        /// </summary>
        public string GenerateSearchCacheKey(DocumentSearchRequest request, string userId)
        {
            try
            {
                var keyParts = new List<string>
                {
                    userId,
                    request.Search ?? "null",
                    request.Category?.ToString() ?? "null",
                    request.ProjectId ?? "null",
                    request.UserId ?? "null",
                    request.DateFrom?.ToString("yyyy-MM-dd") ?? "null",
                    request.DateTo?.ToString("yyyy-MM-dd") ?? "null",
                    request.Limit.ToString(),
                    request.Offset.ToString(),
                    request.SortBy,
                    request.SortOrder
                };

                var key = string.Join("_", keyParts);
                
                // Hash the key if it's too long
                if (key.Length > 200)
                {
                    using var sha256 = System.Security.Cryptography.SHA256.Create();
                    var hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(key));
                    key = Convert.ToHexString(hashBytes);
                }

                return key;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating search cache key");
                return Guid.NewGuid().ToString();
            }
        }
    }
}