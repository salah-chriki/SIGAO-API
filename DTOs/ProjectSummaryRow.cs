namespace sigao.api.DTOs
{
    // The columns /projects/summary needs, read by one projection query instead of the whole project graph.
    // Null navigations come back as null fields; ProjectMapper.ToProjectSummaryDto applies the same fallbacks
    // the entity-based mapping did.
    public class ProjectSummaryRow
    {
        public string Id { get; set; } = string.Empty;
        public string? InitiatorId { get; set; }
        public string? InitiatorName { get; set; }
        public string? InitiatorRole { get; set; }
        public string? DirectionId { get; set; }
        public string? DirectionAbbreviation { get; set; }
        public string? DivisionId { get; set; }
        public string? DivisionAbbreviation { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? ProjectMasterId { get; set; }
        public string? MasterId { get; set; }
        public string? MasterTitle { get; set; }
        public string? DaoId { get; set; }
        public string? DaoTitle { get; set; }
        public string? DaoStage { get; set; }
        public string? DaoReference { get; set; }
        public DateTime? DaoExpectedLaunchDate { get; set; }
        public List<decimal> LotBudgets { get; set; } = new();
        // Read by the /daos filters only (not sent: ProjectMapper.ToProjectSummaryDto leaves them out)
        public string? DaoNature { get; set; }
        public string? DaoPassationMode { get; set; }
        public string? DaoPriority { get; set; }
    }
}
