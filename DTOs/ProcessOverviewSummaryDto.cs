using sigao.api.DTOs;

namespace sigao.api.DTOs
{
    public class ProcessOverviewSummaryDto
    {
        public string DirectionId { get; set; } = string.Empty;
        public string DivisionId { get; set; } = string.Empty;
        public Dictionary<string, int> StageCounts { get; set; } = new Dictionary<string, int>();
        public int TotalProjects { get; set; }
        public decimal TotalBudget { get; set; }
        public double AverageProcessingTime { get; set; }
        public int DelayedProjects { get; set; }
    }
}
