using System.ComponentModel.DataAnnotations;

namespace sigao.api.DTOs
{
    /// <summary>
    /// Request model for bulk operations on documents
    /// </summary>
    public class BulkOperationRequest
    {
        /// <summary>
        /// Type of bulk operation (delete, update)
        /// </summary>
        [Required(ErrorMessage = "Operation is required")]
        [RegularExpression("^(delete|update)$", ErrorMessage = "Operation must be either 'delete' or 'update'")]
        public string Operation { get; set; } = string.Empty;

        /// <summary>
        /// List of document IDs to operate on
        /// </summary>
        [Required(ErrorMessage = "DocumentIds is required")]
        [MinLength(1, ErrorMessage = "At least one document ID is required")]
        public IEnumerable<string> DocumentIds { get; set; } = [];

        /// <summary>
        /// Update data for bulk update operations
        /// </summary>
        public BulkUpdateRequest? Updates { get; set; }

        /// <summary>
        /// Force operation even if documents are referenced by active projects
        /// </summary>
        public bool Force { get; set; }

        /// <summary>Why the documents are withdrawn (required for a delete, 5 characters at least, when dossier v2 is on)</summary>
        [MaxLength(1000)]
        public string? Reason { get; set; }
    }

    /// <summary>
    /// Update data for bulk update operations
    /// </summary>
    public class BulkUpdateRequest
    {
        /// <summary>
        /// New category for all documents
        /// </summary>
        public DocumentCategory? Category { get; set; }

        /// <summary>
        /// New description for all documents
        /// </summary>
        [MaxLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
        public string? Description { get; set; }
    }
}
