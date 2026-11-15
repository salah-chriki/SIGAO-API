namespace sigao.api.DTOs
{
    /// <summary>One holder of a dossier now (Utilities/DossierHold), with its wait measured and judged.</summary>
    public sealed class HoldDto
    {
        /// <summary>ST, SM, SB, CE, COMMISSION, TITULAIRE, CONTROLE or DELAI_LEGAL.</summary>
        public string Party { get; set; } = string.Empty;
        /// <summary>service, outside or legal.</summary>
        public string Kind { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        /// <summary>What the holder has to do (or, for the legal window, until when it runs).</summary>
        public string Step { get; set; } = string.Empty;
        /// <summary>The role that records the step in SIGAO when the holder is outside it (the SM).</summary>
        public string? RecordedBy { get; set; }
        public DateTime Since { get; set; }
        /// <summary>The end of the legal window (calendar day).</summary>
        public DateTime? Until { get; set; }
        public int WorkingDays { get; set; }
        public int CalendarDays { get; set; }
        /// <summary>normal, warning or critical against the stage's thresholds (working days).</summary>
        public string Level { get; set; } = "normal";
        public int WarningDays { get; set; }
        public int CriticalDays { get; set; }
        /// <summary>The thresholds are the defaults: nobody set them for this stage.</summary>
        public bool DefaultThresholds { get; set; }
        /// <summary>The day the wait becomes « attente longue » / « bloqué » (working days from Since); null for the legal window.</summary>
        public DateTime? WarningAt { get; set; }
        public DateTime? CriticalAt { get; set; }
        /// <summary>A holiday still « provisoire » (estimated) falls in the counted span: the dates may move by a day.</summary>
        public bool ProvisionalHolidays { get; set; }
        public bool Draft { get; set; }
        public List<string> MarketIds { get; set; } = [];
    }

    /// <summary>Where a dossier stands: who holds it, since when, and how long its whole treatment has taken.</summary>
    public sealed class FollowUpDto
    {
        public List<HoldDto> Holders { get; set; } = [];
        /// <summary>When the dossier entered its current stage; null when no move is recorded.</summary>
        public DateTime? StageEnteredAt { get; set; }
        public int? StageWorkingDays { get; set; }
        /// <summary>The move into the current stage was rebuilt from the history (« reconstitué »).</summary>
        public bool StageEnteredReconstructed { get; set; }
        /// <summary>Its date is not recorded anywhere: inferred from the latest action.</summary>
        public bool StageEnteredInferred { get; set; }
        /// <summary>The dossier's creation (first move).</summary>
        public DateTime? StartedAt { get; set; }
        public int? TotalWorkingDays { get; set; }
        public int? TotalCalendarDays { get; set; }
        /// <summary>The worst level of its holders.</summary>
        public string Level { get; set; } = "normal";
        /// <summary>The dossier has left the workflow (past contractualisation, or contractualised): nobody holds it.</summary>
        public bool Finished { get; set; }
        /// <summary>
        /// « Contractualisé »: still at CONTRACTING, but every market has had its ordre de service, the last step SIGAO
        /// follows. The end of the circuit, not a stage of its own (DossierHold.IsContracted).
        /// </summary>
        public bool Contracted { get; set; }
        /// <summary>The day the last market's ordre de service was notified.</summary>
        public DateTime? ContractedAt { get; set; }
    }

    /// <summary>One stage move of the dossier's journey (« Parcours »), with how long the dossier then stayed.</summary>
    public sealed class JourneyStepDto
    {
        public string Id { get; set; } = string.Empty;
        public string? FromStage { get; set; }
        public string ToStage { get; set; } = string.Empty;
        public DateTime At { get; set; }
        public DateTime RecordedAt { get; set; }
        public string? ActorName { get; set; }
        public string? ActorRole { get; set; }
        public string Kind { get; set; } = string.Empty;
        public string? Remark { get; set; }
        public bool Reconstructed { get; set; }
        public bool Inferred { get; set; }
        /// <summary>The visit number of this stage (2 = second time at this stage, after a return).</summary>
        public int Visit { get; set; }
        /// <summary>When the dossier left the stage it entered here; null while it is still there.</summary>
        public DateTime? LeftAt { get; set; }
        public int WorkingDays { get; set; }
        public int CalendarDays { get; set; }
        public bool Current { get; set; }
    }

    public sealed class JourneyDto
    {
        public FollowUpDto FollowUp { get; set; } = new();
        public List<JourneyStepDto> Steps { get; set; } = [];
        /// <summary>Returns for correction over the dossier's life.</summary>
        public int Returns { get; set; }
        /// <summary>The latest recorded action (draft saves excluded).</summary>
        public LastActionDto? LastAction { get; set; }
    }

    public sealed class LastActionDto
    {
        public string Action { get; set; } = string.Empty;
        public DateTime At { get; set; }
        public string? UserName { get; set; }
        public string? Role { get; set; }
    }
}
