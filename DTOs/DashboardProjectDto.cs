namespace sigao.api.DTOs
{
    // What the role dashboards (ST, SM, CE, SB, SOR, TP) and the "Mes tâches" inbox read from a project
    // (perf/adr/0002 step 4). Same field names and values as the matching parts of ProjectDto, so the dashboards'
    // rules and ProjectCard run unchanged on either. Lots and revisions carry only their id: the web reads their count.
    public class DashboardProjectDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public string DirectionId { get; set; } = string.Empty;
        public string DivisionId { get; set; } = string.Empty;
        public string? InitiatorName { get; set; }
        public DashboardDaoDto Dao { get; set; } = new();
        public List<DashboardHistoryDto> History { get; set; } = [];
        public List<DashboardMarketDto> Markets { get; set; } = [];
        // Who holds the dossier, since how many working days and how late against the stage's thresholds
        // (DossierHoldService): the inbox's « Attente longue » is this level, the same as the list's and the dossier page's
        public FollowUpDto? FollowUp { get; set; }
    }

    public class DashboardDaoDto
    {
        public string Title { get; set; } = string.Empty;
        public string Stage { get; set; } = "ELABORATION";
        public string? Reference { get; set; }
        public DateTime ExpectedLaunchDate { get; set; }
        public decimal EstimatedBudget { get; set; }
        public List<DashboardIdDto> Lots { get; set; } = [];
        public List<DashboardIdDto> Revisions { get; set; } = [];
    }

    public class DashboardIdDto
    {
        public string Id { get; set; } = string.Empty;
    }

    public class DashboardHistoryDto
    {
        public DateTime Timestamp { get; set; }
        public string Action { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public DateTime ActionDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public class DashboardMarketDto
    {
        public string Id { get; set; } = string.Empty;
        public string? Reference { get; set; }
        public string Stage { get; set; } = string.Empty;
        // Sum of the market's lots' awarded bids (not in ProjectDto, where the web adds up lots[].bids itself)
        public decimal AwardedAmount { get; set; }
        public DashboardContractDto Contract { get; set; } = new();
    }

    public class DashboardContractDto
    {
        public bool SignedByST { get; set; }
        public bool? SignedByHolder { get; set; }
        public bool? MarketApproved { get; set; }
        public bool? BudgetApproved { get; set; }
        public bool? MarketVisa { get; set; }
        public bool? ApprovalNotified { get; set; }
        public bool? PrestataireSigned { get; set; }
        public string? FinalGuaranteeUrl { get; set; }
    }
}
