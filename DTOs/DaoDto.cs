namespace sigao.api.DTOs
{
    public class DaoDto
    {
        public string Id { get; set; } = string.Empty;
        public string ProjectId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Stage { get; set; } = "ELABORATION";
        public string Priority { get; set; } = string.Empty;
        public DateTime ExpectedLaunchDate { get; set; }
        public string Nature { get; set; } = string.Empty;
        public string PassationMode { get; set; } = string.Empty;
        
        // Computed from Lots - not stored in DB
        public decimal EstimatedBudget => Lots?.Sum(l => l.EstimatedBudget) ?? 0;
        public string? Reference { get; set; }
        public bool? IsPublished { get; set; }
        public bool? CommissionTransmission { get; set; }
        public bool? DaoSigned { get; set; }
        
        public ICollection<LotDto> Lots { get; set; } = new List<LotDto>();
        
        // Revisions (polymorphic - will be linked via ReviewableId = Dao.Id, ReviewableType = "Dao")
        public ICollection<RevisionDto> Revisions { get; set; } = new List<RevisionDto>();
    }
}
