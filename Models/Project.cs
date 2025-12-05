namespace sigao.api.Models
{
    public class Project : BaseEntity
    {
        public string? ProjectMasterId { get; set; } = string.Empty;
        public ProjectMaster? ProjectMaster { get; set; }
        // Name removed - use Dao.Title instead
        public string? InitiatorId { get; set; } = string.Empty;
        public User? Initiator { get; set; }
        public string? DirectionId { get; set; } = string.Empty;
        public Direction? Direction { get; set; }
        public string? DivisionId { get; set; } = string.Empty;
        public Division? Division { get; set; }
        public Dao Dao { get; set; } = new Dao();
        public List<ProjectHistory> History { get; set; } = new List<ProjectHistory>();

        // public Execution? Execution { get; set; }
        // public Payment? Payment { get; set; }
    }
}