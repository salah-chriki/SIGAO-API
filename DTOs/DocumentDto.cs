namespace sigao.api.DTOs
{
    /// <summary>
    /// Data transfer object for document information
    /// </summary>
    public class DocumentDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public long Size { get; set; }
        public DocumentCategory Category { get; set; }
        public string? Type { get; set; }
        public string DocumentableId { get; set; } = string.Empty;
        public string DocumentableType { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? Description { get; set; }
        public string? UploadedBy { get; set; }
        public UserDto? UploadedByUser { get; set; } // Denormalized user information for display
        public int FileVersion { get; set; } = 1;
        // Only what the dossier shows about the uploader (not the whole user: email, permissions, access)
        public string? UploaderName { get; set; }
        public bool? UploaderActive { get; set; }
    }
}
