namespace sigao.api.Models
{
    /// <summary>
    /// One move of a dossier from one workflow stage to another, written by the server in the same transaction as the
    /// stage change (business-alignment plan, phase 1). Append-only: the dossier's journey, the time spent at each stage
    /// and the returns for correction are computed from these rows, never from the stage tag a view put on a history
    /// entry.
    /// </summary>
    public class StageTransition : BaseEntity
    {
        public string ProjectId { get; set; } = string.Empty;
        public Project? Project { get; set; }

        /// <summary>The stage left; null for the dossier's creation.</summary>
        public string? FromStage { get; set; }
        public string ToStage { get; set; } = string.Empty;

        /// <summary>
        /// When the move happened: the action date entered with the move (validated against the previous record, see
        /// ProjectHistoryService.ValidateActionDate), else the server time. Durations are computed from it.
        /// </summary>
        public DateTime At { get; set; }

        /// <summary>When the server recorded the move (UTC). Differs from At when the move was entered after the fact.</summary>
        public DateTime RecordedAt { get; set; }

        public string? ActorId { get; set; }
        public User? Actor { get; set; }

        /// <summary>The actor's role at the time of the move (a later role change does not rewrite it).</summary>
        public string? ActorRole { get; set; }

        /// <summary>StageTransitionKinds: creation, forward, return, admin.</summary>
        public string Kind { get; set; } = StageTransitionKinds.Forward;

        /// <summary>The reason recorded with a return for correction (the remark), when there is one.</summary>
        public string? Remark { get; set; }

        /// <summary>The history entry that came with the move, when there is one.</summary>
        public string? HistoryEntryId { get; set; }

        /// <summary>
        /// Rebuilt from the history of a dossier that existed before this table: the stage and the date are inferred from
        /// the recorded actions and are shown as « reconstitué », never as exact.
        /// </summary>
        public bool Reconstructed { get; set; }
    }

    public static class StageTransitionKinds
    {
        public const string Creation = "creation";
        public const string Forward = "forward";
        public const string Return = "return";
        /// <summary>A move the workflow matrix does not allow, made by an administrator (data correction).</summary>
        public const string Admin = "admin";
    }
}
