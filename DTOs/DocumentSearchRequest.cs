using System.ComponentModel.DataAnnotations;

namespace sigao.api.DTOs
{
    /// <summary>
    /// Request model for searching and filtering documents
    /// </summary>
    public class DocumentSearchRequest
    {
        /// <summary>
        /// Text search term for document names
        /// </summary>
        public string? Search { get; set; }

        /// <summary>
        /// Filter by document category
        /// </summary>
        public DocumentCategory? Category { get; set; }

        /// <summary>
        /// Filter by project ID
        /// </summary>
        public string? ProjectId { get; set; }

        /// <summary>
        /// Filter by user ID
        /// </summary>
        public string? UserId { get; set; }

        /// <summary>
        /// Filter by date range - start date
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Filter by date range - end date
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Number of results to return (default: 50, max: 100)
        /// </summary>
        [Range(1, 100, ErrorMessage = "Limit must be between 1 and 100")]
        public int Limit { get; set; } = 50;

        /// <summary>
        /// Number of results to skip for pagination
        /// </summary>
        [Range(0, int.MaxValue, ErrorMessage = "Offset must be non-negative")]
        public int Offset { get; set; } = 0;

        /// <summary>
        /// Field to sort by (name, uploadDate, size, category)
        /// </summary>
        [Required(ErrorMessage = "SortBy is required")]
        [RegularExpression("^(name|uploadDate|size|category)$", ErrorMessage = "SortBy must be one of: name, uploadDate, size, category")]
        public string SortBy { get; set; } = "uploadDate";

        /// <summary>
        /// Sort order (asc, desc)
        /// </summary>
        [Required(ErrorMessage = "SortOrder is required")]
        [RegularExpression("^(asc|desc)$", ErrorMessage = "SortOrder must be either 'asc' or 'desc'")]
        public string SortOrder { get; set; } = "desc";
    }
}
