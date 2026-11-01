using System.ComponentModel.DataAnnotations;

namespace sigao.api.Models
{
    /// <summary>
    /// Configuration options for document caching
    /// </summary>
    public class DocumentCacheOptions
    {
        /// <summary>
        /// Whether to enable caching for document categories
        /// </summary>
        public bool EnableCategoriesCache { get; set; } = true;

        /// <summary>
        /// Cache duration for document categories in minutes
        /// </summary>
        [Range(1, 1440, ErrorMessage = "Categories cache duration must be between 1 and 1440 minutes (24 hours)")]
        public int CategoriesCacheMinutes { get; set; } = 60;

        /// <summary>
        /// Whether to enable caching for user permissions
        /// </summary>
        public bool EnablePermissionsCache { get; set; } = true;

        /// <summary>
        /// Cache duration for user permissions in minutes
        /// </summary>
        [Range(1, 60, ErrorMessage = "Permissions cache duration must be between 1 and 60 minutes")]
        public int PermissionsCacheMinutes { get; set; } = 15;

        /// <summary>
        /// Whether to enable caching for document metadata
        /// </summary>
        public bool EnableMetadataCache { get; set; } = true;

        /// <summary>
        /// Cache duration for document metadata in minutes
        /// </summary>
        [Range(1, 120, ErrorMessage = "Metadata cache duration must be between 1 and 120 minutes")]
        public int MetadataCacheMinutes { get; set; } = 30;

        /// <summary>
        /// Whether to enable caching for search results
        /// </summary>
        public bool EnableSearchCache { get; set; } = true;

        /// <summary>
        /// Cache duration for search results in minutes
        /// </summary>
        [Range(1, 30, ErrorMessage = "Search cache duration must be between 1 and 30 minutes")]
        public int SearchCacheMinutes { get; set; } = 5;

        /// <summary>
        /// Maximum number of search results to cache
        /// </summary>
        [Range(10, 1000, ErrorMessage = "Max cached search results must be between 10 and 1000")]
        public int MaxCachedSearchResults { get; set; } = 100;

        /// <summary>
        /// Whether to enable cache statistics logging
        /// </summary>
        public bool EnableCacheStatistics { get; set; } = false;

        /// <summary>
        /// Cache size limit in MB (0 = no limit)
        /// </summary>
        [Range(0, 1024, ErrorMessage = "Cache size limit must be between 0 and 1024 MB")]
        public int CacheSizeLimitMB { get; set; } = 100;
    }

    /// <summary>
    /// User document permissions cache model
    /// </summary>
    public class UserDocumentPermissions
    {
        public bool CanRead { get; set; }
        public bool CanModify { get; set; }
        public bool CanDelete { get; set; }
        public DateTime CachedAt { get; set; } = DateTime.UtcNow;
    }
}
