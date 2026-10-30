using sigao.api.Models;

namespace sigao.api.DTOs
{
    public class ProjectSummaryDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string InitiatorId { get; set; } = string.Empty;
        public object Initiator { get; set; } = new object();
        public string DirectionId { get; set; } = string.Empty;
        public string DirectionAbbreviation { get; set; } = string.Empty;
        public string DivisionId { get; set; } = string.Empty;
        public string DivisionAbbreviation { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        // DAO summary data
        public DaoSummaryDto Dao { get; set; } = new DaoSummaryDto();

        // Optional awarded bid info
        public AwardedBidDto? AwardedBid { get; set; }

        // Optional execution status
        public ExecutionStatusDto? Execution { get; set; }

        // Project master reference
        public string? ProjectMasterId { get; set; }
        public object ProjectMaster { get; set; } = new object();
    }

    public class DaoSummaryDto
    {
        public string? Reference { get; set; }
        public decimal EstimatedBudget { get; set; }
        public DateTime? ExpectedLaunchDate { get; set; }
        public int DocumentsCount { get; set; }
        public int LotsCount { get; set; }
    }

    public class AwardedBidDto
    {
        public string Id { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
    }

    public class ExecutionStatusDto
    {
        public string Status { get; set; } = string.Empty;
    }
}
