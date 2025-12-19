namespace sigao.api.DTOs
{

    public class ProjectDto
    {
        public string Id { get; set; } = string.Empty;
        public string? ProjectMasterId { get; set; } = string.Empty;
        public ProjectMaster? ProjectMaster { get; set; }        
        public string Name => Dao?.Title ?? string.Empty; // Computed for backward compatibility
        public string? InitiatorId { get; set; } = string.Empty;
        public string? InitiatorName { get; set; }
        public string Stage => Dao?.Stage ?? string.Empty; // Computed for backward compatibility
        // AwardedBidId removed (now in Lot)
        public string DirectionId { get; set; } = string.Empty;
        public string DirectionAbbreviation { get; set; } = string.Empty;
        public string DivisionId { get; set; } = string.Empty;
        public string DivisionAbbreviation { get; set; } = string.Empty;
        
        public DaoDto Dao { get; set; } = new DaoDto(); // Updated to DaoDto
        
        // Bids removed (now in Lot)
        public IEnumerable<ProjectHistoryDto> History { get; set; } = new List<ProjectHistoryDto>();
        
        // Markets (derived from Lots that have MarketId)
        public ICollection<MarketDto> Markets { get; set; } = new List<MarketDto>();
        
        // Contract removed (now in Market)

        // public Execution? Execution { get; set; }
        // public Payment? Payment { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class ProjectKpiDto
    {
        public string Id { get; set; } = string.Empty;
        public string? DirectionId { get; set; }
        public string Stage { get; set; } = string.Empty;
        public decimal? EstimatedBudget { get; set; }
        public int RevisionsCount { get; set; } = 0;
        public DateTime CreatedAt { get; set; }
    }
}