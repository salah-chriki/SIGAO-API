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
}
