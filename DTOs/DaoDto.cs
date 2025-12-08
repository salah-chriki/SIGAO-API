using sigao.api.Models;

namespace sigao.api.DTOs
{
    public class DaoDto
    {
        public string Id { get; set; } = string.Empty;
        public string ProjectId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Stage { get; set; } = "ELABORATION";
        public DateTime ExpectedLaunchDate { get; set; }
        
        // Computed from Lots - not stored in DB
        public decimal EstimatedBudget => Lots?.Sum(l => l.EstimatedBudget) ?? 0;
        public string? Reference { get; set; }
        public bool? IsPublished { get; set; }
        public bool? CommissionTransmission { get; set; }
        public bool? DaoSigned { get; set; }
        
        // Use LotDto instead of Lot entity
        public ICollection<LotDto> Lots { get; set; } = new List<LotDto>();
        
        // Keep Revision entity for now as it's simple, or create RevisionDto if needed
        public ICollection<Revision> Revisions { get; set; } = new List<Revision>();
    }
}
