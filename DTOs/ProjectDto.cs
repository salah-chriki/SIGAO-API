namespace sigao.api.DTOs
{

    public class ProjectDto
    {
        public string Id { get; set; } = string.Empty;
        public string? ProjectMasterId { get; set; } = string.Empty;
        public ProjectMaster? ProjectMaster { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? InitiatorId { get; set; } = string.Empty;
        public string? InitiatorName { get; set; }
        public string Stage { get; set; } = string.Empty;
        public int? AwardedBidId { get; set; }
        public string DirectionId { get; set; } = string.Empty;
        public string DirectionAbbreviation { get; set; } = string.Empty;
        public string DivisionId { get; set; } = string.Empty;
        public string DivisionAbbreviation { get; set; } = string.Empty;
        public Dao Dao { get; set; } = new Dao();
        public ICollection<Bid> Bids { get; set; } = new List<Bid>();
        public IEnumerable<ProjectHistoryDto> History { get; set; } = new List<ProjectHistoryDto>();
        public Contract Contract { get; set; } = new Contract();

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