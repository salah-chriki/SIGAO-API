using sigao.api.Models;

public class ProjectMaster : BaseEntity
{
    public string Identifier { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? DivisionId { get; set; } = string.Empty;
    public Division? Division { get; set; }
    public string Priority { get; set; } = string.Empty;
    public DateTime ExpectedLaunchDate { get; set; }
    public string Nature { get; set; } = string.Empty;
    public string PassationMode { get; set; } = string.Empty;
    public bool IsPpm { get; set; }

    public ICollection<Project> Projects { get; set; } = new List<Project>();
} 