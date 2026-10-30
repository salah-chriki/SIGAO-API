namespace sigao.api.DTOs
{
    /// <summary>
    /// DTO for Revision - used in both create/update and response
    /// </summary>
    public class RevisionDto
    {
        public string? Id { get; set; }  // Null for new revisions
        public string? ReviewableId { get; set; }  // Set by server based on context
        public string? ReviewableType { get; set; }  // Set by server: "Dao", "Market"
        
        public string UserId { get; set; } = string.Empty;
        public string? UserName { get; set; }  // Read-only, populated from User
        public string From { get; set; } = string.Empty;  // UserRole | "SM" | "CE"
        public string Comment { get; set; } = string.Empty;
        public DateTime Date { get; set; } = DateTime.UtcNow;
        public bool Treated { get; set; } = false;
    }
}
