using System.ComponentModel.DataAnnotations;

namespace sigao.api.DTOs
{
    public class CreateProjectWithDocumentsRequest
    {
        [Required]
        public string ProjectData { get; set; } = string.Empty; // JSON string of project
        
        public IFormFileCollection? Documents { get; set; }
        
        public string[]? DocumentCategories { get; set; } // Parallel array to Documents
    }
}