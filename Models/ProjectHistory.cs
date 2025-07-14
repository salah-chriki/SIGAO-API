using System;

public class ProjectHistory : BaseEntity
{
    public string ProjectId { get; set; } = string.Empty;
    public Project? Project { get; set; }

    public string User { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;

    public DateTime ActionDate { get; set; }
    public DateTime Timestamp { get; set; }
    public DateTime? EndDate { get; set; }
} 