using System.ComponentModel.DataAnnotations;

namespace sigao.api.DTOs
{
    public class CreateDocumentRequest
    {
        [Required]
        [StringLength(255, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Url { get; set; } = string.Empty;

        [Range(0, long.MaxValue)]
        public long Size { get; set; }

        [Required]
        public DocumentCategory Category { get; set; }

        public string? Type { get; set; } // MIME type

        [Required]
        public string DaoId { get; set; } = string.Empty; // Direct reference to DAO

        [Required]
        [StringLength(450)]
        public string UploadedBy { get; set; } = string.Empty; // User ID who uploaded the document
    }
}
