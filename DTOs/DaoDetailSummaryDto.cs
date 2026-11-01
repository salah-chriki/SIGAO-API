using sigao.api.Models;

namespace sigao.api.DTOs
{
    public class DaoDetailSummaryDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string InitiatorId { get; set; } = string.Empty;
        public string InitiatorName { get; set; } = string.Empty;
        public string DivisionId { get; set; } = string.Empty;
        public string DirectionId { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public Dao Dao { get; set; } = new Dao();
        public ICollection<Bid>? Bids { get; set; }
        public string? AwardedBidId { get; set; }
        public Contract? Contract { get; set; }
        public object? Execution { get; set; } // Using object since Execution is commented out
        public object? Payment { get; set; } // Using object since Payment is commented out
        public ICollection<ProjectHistory> History { get; set; } = new List<ProjectHistory>();
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? ProjectMasterId { get; set; }
    }
}
