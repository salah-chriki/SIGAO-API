namespace sigao.api.DTOs
{
    /// <summary>
    /// One appel d'offres of the milestone delay report (/reports/delais), with only what that page reads
    /// (perf/adr/0002: pages fetch what they show instead of the whole project list). The page still computes the
    /// planned dates and delays itself (lib/timeline-logic.ts, lib/milestone-utils.ts) from these inputs.
    /// </summary>
    public class DelayReportRowDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Reference { get; set; }
        public string DirectionId { get; set; } = string.Empty;
        public string DivisionId { get; set; } = string.Empty;
        public DateTime ExpectedLaunchDate { get; set; }
        /// <summary>Sum of the lots' estimated budgets, as DaoDto.EstimatedBudget.</summary>
        public decimal EstimatedBudget { get; set; }
        public int LotCount { get; set; }
        /// <summary>
        /// The history entries the report dates come from (CE validation and the AO and market milestones), newest first
        /// as in ProjectDto.History, so "the first matching entry" picks the same one.
        /// </summary>
        public List<DelayReportEventDto> History { get; set; } = [];
        /// <summary>The DAO's markets that are not closed, in lot order as in ProjectDto.Markets.</summary>
        public List<DelayReportMarketDto> Markets { get; set; } = [];
    }

    public class DelayReportEventDto
    {
        public string Action { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public DateTime ActionDate { get; set; }
        public string? MarketId { get; set; }
    }

    public class DelayReportMarketDto
    {
        public string Id { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        /// <summary>Sum of the awarded bids of the market's lots (milestone-utils.ts getMarketAwardedAmount).</summary>
        public decimal AwardedAmount { get; set; }
    }
}
