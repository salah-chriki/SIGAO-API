using sigao.api.DTOs;

namespace sigao.api.DTOs
{
    public class DirectionDaoSummaryDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public string InitiatorName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DaoInfoDto Dao { get; set; } = new DaoInfoDto();
        public string? ProjectMasterId { get; set; }
        public ExecutionInfoDto? Execution { get; set; }
    }

    public class DaoInfoDto
    {
        public string? Reference { get; set; }
        public decimal EstimatedBudget { get; set; }
        public DateTime? ExpectedLaunchDate { get; set; }
        public int DocumentsCount { get; set; }
        public int LotsCount { get; set; }
    }

    public class ExecutionInfoDto
    {
        public string Status { get; set; } = string.Empty;
    }
}
