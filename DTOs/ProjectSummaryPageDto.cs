namespace sigao.api.DTOs
{
    // Filters of GET /projects/summary with query parameters (perf/adr/0002). They reproduce the /daos page's
    // client-side rules (perf/contract/README.md), so the paged result equals that page's list for the same input.
    public class ProjectSummaryQuery
    {
        public string? Search { get; set; }
        public string? DirectionId { get; set; }
        public string? Stage { get; set; }
        public string? ProjectMaster { get; set; }
        public int? Page { get; set; }
        // Null or 0: all matching rows (used by Export)
        public int? PageSize { get; set; }

        public bool IsEmpty =>
            Search == null && DirectionId == null && Stage == null && ProjectMaster == null && Page == null && PageSize == null;
    }

    public class ProjectSummaryPageDto
    {
        public List<ProjectSummaryDto> Items { get; set; } = new();
        public int Total { get; set; }
    }

    public class ProjectSummaryFacetsDto
    {
        public List<string> DirectionIds { get; set; } = new();
        public List<string> Stages { get; set; } = new();
        public List<string> ProjectMasterIds { get; set; } = new();
    }
}
