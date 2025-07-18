public class ProjectHistory
{
    public string? UserId { get; set; } = string.Empty;
    public User? User { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime ActionDate { get; set; }
    public DateTime? EndDate { get; set; }
}