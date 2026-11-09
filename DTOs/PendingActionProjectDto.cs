namespace sigao.api.DTOs
{
    // What the Admin/Consultant supervision inbox reads from a project (perf/adr/0002 step 2): the task rules' inputs
    // (SIGAO-3 lib/task-inbox.ts), the reference and title, and only two history events (the latest one, for "En
    // attente depuis", and the SB's latest estimation verdict). Same field names and values as the matching parts of
    // ProjectDto, so the rules run unchanged on either.
    public class PendingActionProjectDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public string DirectionId { get; set; } = string.Empty;
        public PendingActionDaoDto Dao { get; set; } = new();
        public List<DashboardHistoryDto> History { get; set; } = new();
        public List<DashboardMarketDto> Markets { get; set; } = new();
    }

    public class PendingActionDaoDto
    {
        public string Title { get; set; } = string.Empty;
        public string? Reference { get; set; }
        public List<DashboardIdDto> Revisions { get; set; } = new();
    }
}
