using System.ComponentModel.DataAnnotations;
using sigao.api.Models;

namespace sigao.api.DTOs
{
    /// <summary>
    /// Request DTO for document upload operations
    /// </summary>
    public class UploadDocumentRequest
    {
        [Required]
        public IFormFile File { get; set; } = null!;

        [Required]
        [StringLength(255, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public DocumentCategory Category { get; set; }

        [Required]
        public string DaoId { get; set; } = string.Empty; // Reference to DAO

        [StringLength(500)]
        public string? Description { get; set; }
    }
}
