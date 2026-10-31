namespace sigao.api.DTOs
{
    // What the Admin dashboard's pending-actions widget reads from a project (perf/adr/0002 step 2). Same field
    // names and values as the matching parts of ProjectDto, so the widget's rules run unchanged on either.
    public class PendingActionProjectDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public string DirectionId { get; set; } = string.Empty;
        public List<PendingActionMarketDto> Markets { get; set; } = new();
    }

    public class PendingActionMarketDto
    {
        public string Id { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public PendingActionContractDto Contract { get; set; } = new();
    }

    public class PendingActionContractDto
    {
        public bool SignedByST { get; set; }
        public bool? BudgetApproved { get; set; }
    }
}
