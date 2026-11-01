using sigao.api.DTOs;

namespace sigao.api.DTOs
{
    public class ProjectMasterSummaryDto
    {
        public string Id { get; set; } = string.Empty;
        public string Identifier { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string DirectionId { get; set; } = string.Empty;
        public string DivisionId { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public DateTime ExpectedLaunchDate { get; set; }
        public string Nature { get; set; } = string.Empty;
        public string PassationMode { get; set; } = string.Empty;
        public bool IsPpm { get; set; }
        public int ProjectsCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
