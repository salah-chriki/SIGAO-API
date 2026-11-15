namespace sigao.api.DTOs
{
    // Filters of GET /projects/summary with query parameters (perf/adr/0002): the search (Utilities/SearchText rules)
    // on the DAO title, reference, initiator, project title and direction / division abbreviations, and an exact
    // match on direction, division, stage and project master ("none": projects without one).
    // Follow-up filters (Utilities/DaoFollowUp): the stage may be a phase (PHASE_PREPARATION, PHASE_PASSATION);
    // waitingFor keeps the dossiers waiting on a role (ST, SM, CE, SB); situation "late" (planned launch passed, AO not
    // launched) or "correction" (back with the ST after remarks); launchYear the year of the planned launch; nature,
    // passationMode and priority an exact match on the DAO's.
    public class ProjectSummaryQuery
    {
        public string? Search { get; set; }
        public string? DirectionId { get; set; }
        public string? DivisionId { get; set; }
        public string? Stage { get; set; }
        public string? ProjectMaster { get; set; }
        public string? WaitingFor { get; set; }
        public string? Situation { get; set; }
        public string? LaunchYear { get; set; }
        public string? Nature { get; set; }
        public string? PassationMode { get; set; }
        public string? Priority { get; set; }
        // Who holds the dossier now (Utilities/DossierHold): a role (ST, SM, CE, SB) or an outside party (COMMISSION,
        // TITULAIRE, CONTROLE, DELAI_LEGAL)
        public string? Holder { get; set; }
        // The wait against the stage's thresholds: "warning" (attente longue or worse), "critical" (bloqué)
        public string? Wait { get; set; }
        // At least this many working days with the current holder
        public int? MinDays { get; set; }
        // Arrived at the current stage on or after / on or before this day
        public DateTime? ArrivedFrom { get; set; }
        public DateTime? ArrivedTo { get; set; }
        // Order of the list (Utilities/SummarySort): a key, "-" first for descending ("-lancement"). Null: newest first.
        public string? Sort { get; set; }
        public int? Page { get; set; }
        // Null or 0: all matching rows (used by Export)
        public int? PageSize { get; set; }

        public bool IsEmpty =>
            Search == null && DirectionId == null && DivisionId == null && Stage == null && ProjectMaster == null
            && WaitingFor == null && Situation == null && LaunchYear == null && Nature == null && PassationMode == null
            && Priority == null && Holder == null && Wait == null && MinDays == null && ArrivedFrom == null && ArrivedTo == null
            && Sort == null && Page == null && PageSize == null;
    }

    public class ProjectSummaryPageDto
    {
        public List<ProjectSummaryDto> Items { get; set; } = [];
        public int Total { get; set; }
    }

    public class ProjectSummaryFacetsDto
    {
        public List<string> DirectionIds { get; set; } = [];
        public List<string> DivisionIds { get; set; } = [];
        public List<string> Stages { get; set; } = [];
        public List<string> ProjectMasterIds { get; set; } = [];
        public List<string> Natures { get; set; } = [];
        public List<string> PassationModes { get; set; } = [];
        public List<string> Priorities { get; set; } = [];
        // Years of the planned launch dates, newest first
        public List<int> LaunchYears { get; set; } = [];
    }
}
