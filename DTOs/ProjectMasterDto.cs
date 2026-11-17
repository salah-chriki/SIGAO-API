namespace sigao.api.DTOs
{
    public class ProjectMasterDto
    {
        public string Id { get; set; } = string.Empty;
        public string Identifier { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? DivisionId { get; set; }
        public string? DirectionId { get; set; }
        public string Priority { get; set; } = string.Empty;
        public DateTime ExpectedLaunchDate { get; set; }
        public string Nature { get; set; } = string.Empty;
        public string PassationMode { get; set; } = string.Empty;
        public bool IsPpm { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    // A project as the pickers use it (the /daos filter, the DAO form's « Projet », whose priority, nature, mode and
    // launch date a new DAO inherits, and whose direction and division it must belong to): GET /api/projectMasters/options. The full list carried every description,
    // 2 MB for an Admin of 3,500 projects, loaded on every page.
    public class ProjectMasterOptionDto
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? DirectionId { get; set; }
        public string? DivisionId { get; set; }
        public string Priority { get; set; } = string.Empty;
        public DateTime ExpectedLaunchDate { get; set; }
        public string Nature { get; set; } = string.Empty;
        public string PassationMode { get; set; } = string.Empty;
    }
}
