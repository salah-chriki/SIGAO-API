using System.ComponentModel.DataAnnotations;

namespace sigao.api.Models
{
    public class FileStorageOptions
    {
        [Required]
        public string StoragePath { get; set; } = "uploads";
        
        [Range(1, long.MaxValue, ErrorMessage = "MaxFileSize must be greater than 0")]
        public long MaxFileSize { get; set; } = 10 * 1024 * 1024; // 10MB
        
        [Required]
        [MinLength(1, ErrorMessage = "At least one MIME type must be allowed")]
        public string[] AllowedMimeTypes { get; set; } = {
            "application/pdf",
            "application/msword",
            "application/vnd.ms-excel",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "image/jpeg",
            "image/png",
            "text/plain"
        };
    }
}