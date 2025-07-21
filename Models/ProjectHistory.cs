public class ProjectHistory
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string? UserId { get; set; } = string.Empty;
    public string Action { get; set; }
    public string Stage { get; set; }
    public DateTime ActionDate { get; set; }
    public string Details { get; set; } = string.Empty;
    public DateTime? EndDate { get; set; }
}