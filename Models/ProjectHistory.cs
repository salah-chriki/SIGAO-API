using sigao.api.Models;

public class ProjectHistory : BaseEntity
{
    public DateTime Timestamp { get; set; }
    public string? ProjectId { get; set; } = string.Empty;
    public Project? Project { get; set; }
    public string? UserId { get; set; }
    public User? User { get; set; }
    /// <summary>The author's role when the entry was written; null on entries older than this column.</summary>
    public string? ActorRole { get; set; }
    public string? MarketId { get; set; }
    public Market? Market { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public DateTime ActionDate { get; set; }
    public string Details { get; set; } = string.Empty;
    public DateTime? EndDate { get; set; }
}
