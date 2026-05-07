using sigao.api.Models;

public class Dao : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Stage { get; set; } = "ELABORATION";
    public string Priority { get; set; } = string.Empty;
    public DateTime ExpectedLaunchDate { get; set; }
    public string Nature { get; set; } = string.Empty;
    public string PassationMode { get; set; } = string.Empty;
    public string? Reference { get; set; }
    public bool? IsPublished { get; set; }
    public bool? CommissionTransmission { get; set; }
    public bool? DaoSigned { get; set; }
    
    // FK to Project (one-to-one)
    public string ProjectId { get; set; } = string.Empty;
    public Project? Project { get; set; }
    
    // Revisions are now polymorphic - query via ReviewableId/ReviewableType
    public ICollection<Lot> Lots { get; set; } = new List<Lot>();
}