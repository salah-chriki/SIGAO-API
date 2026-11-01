namespace sigao.api.DTOs
{
    /// <summary>
    /// Response model for document search operations
    /// </summary>
    public class DocumentSearchResult
    {
        /// <summary>
        /// List of documents matching the search criteria
        /// </summary>
        public IEnumerable<DocumentDto> Documents { get; set; } = new List<DocumentDto>();

        /// <summary>
        /// Pagination information
        /// </summary>
        public PaginationInfo Pagination { get; set; } = new PaginationInfo();

        /// <summary>
        /// Applied search filters
        /// </summary>
        public DocumentSearchFilters Filters { get; set; } = new DocumentSearchFilters();
    }

    /// <summary>
    /// Pagination information for search results
    /// </summary>
    public class PaginationInfo
    {
        /// <summary>
        /// Current page offset
        /// </summary>
        public int Offset { get; set; }

        /// <summary>
        /// Number of items per page
        /// </summary>
        public int Limit { get; set; }

        /// <summary>
        /// Total number of items available
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// Total number of pages
        /// </summary>
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / Limit);

        /// <summary>
        /// Whether there are more pages available
        /// </summary>
        public bool HasNextPage => Offset + Limit < TotalCount;

        /// <summary>
        /// Whether there are previous pages available
        /// </summary>
        public bool HasPreviousPage => Offset > 0;
    }

    /// <summary>
    /// Applied search filters information
    /// </summary>
    public class DocumentSearchFilters
    {
        public string? Search { get; set; }
        public DocumentCategory? Category { get; set; }
        public string? ProjectId { get; set; }
        public string? UserId { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string SortBy { get; set; } = "uploadDate";
        public string SortOrder { get; set; } = "desc";
    }
}
