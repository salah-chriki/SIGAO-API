using System.ComponentModel.DataAnnotations;

namespace sigao.api.DTOs
{
    /// <summary>
    /// Request DTO for replacing a document file while keeping metadata
    /// </summary>
    public class ReplaceDocumentFileRequest
    {
        [Required]
        public IFormFile File { get; set; } = null!;
    }
}
