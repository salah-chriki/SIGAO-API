namespace sigao.api.Models
{
    public class Project : BaseEntity
    {
        public string? ProjectMasterId { get; set; } = string.Empty;
        public ProjectMaster? ProjectMaster { get; set; }
        
        public string? InitiatorId { get; set; } = string.Empty;
        public User? Initiator { get; set; }
        
        public string? DirectionId { get; set; } = string.Empty;
        public Direction? Direction { get; set; }
        
        public string? DivisionId { get; set; } = string.Empty;
        public Division? Division { get; set; }
        
        // Dao is now a standalone entity with FK
        public string? DaoId { get; set; }
        public Dao? Dao { get; set; }
        
        public List<ProjectHistory> History { get; set; } = new List<ProjectHistory>();

        // public Execution? Execution { get; set; }
        // public Payment? Payment { get; set; }
    }
}