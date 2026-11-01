using System.ComponentModel.DataAnnotations;

namespace sigao.api.DTOs
{
    /// <summary>
    /// Request model for updating document metadata
    /// </summary>
    public class UpdateDocumentRequest
    {
        /// <summary>
        /// New document name
        /// </summary>
        [MaxLength(255, ErrorMessage = "Document name cannot exceed 255 characters")]
        public string? Name { get; set; }

        /// <summary>
        /// New document category
        /// </summary>
        public DocumentCategory? Category { get; set; }

        /// <summary>
        /// New document description
        /// </summary>
        [MaxLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
        public string? Description { get; set; }
    }
}
