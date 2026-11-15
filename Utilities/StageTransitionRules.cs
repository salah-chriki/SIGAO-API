using sigao.api.Models;
using sigao.api.Services;

namespace sigao.api.Utilities
{
    /// <summary>
    /// How a stage move is classified and dated, and how the moves of a dossier created before the StageTransitions table
    /// are rebuilt from its history (business-alignment plan, phase 1). Pure functions, unit-tested.
    /// </summary>
    public static class StageTransitionRules
    {
        /// <summary>The returns for correction of the workflow matrix (WorkflowWriteGuard.Transitions): they carry a remark.</summary>
        public static readonly HashSet<(string From, string To)> Returns =
        [
            ("VALIDATION_SM", "ELABORATION"),
            ("VALIDATION_CE", "VALIDATION_SM"),
        ];

        /// <summary>
        /// The recorded action that moves a dossier into a stage. Used to date a live move (the action date entered with
        /// it) and to rebuild the moves of older dossiers. Longest codes first: some codes start with others.
        /// </summary>
        public static readonly IReadOnlyList<(string Action, string Stage)> ActionStage =
        [
            ("DAO_ESTIMATION_VALIDATED_SB", "READY_FOR_PUBLICATION"),
            ("DAO_ESTIMATION_REJECTED_SB", "READY_FOR_PUBLICATION"),
            ("DAO_TRANSMITTED_COMMISSION", "TENDERING"),
            ("BIDDING_CLOSED_OPENING_PLIS", "AWARDING"),
            ("DAO_REVISION_REQUEST_CE", "VALIDATION_SM"),
            ("PASS_TO_CONTRACTING", "CONTRACTING"),
            ("DAO_RETURNED_TO_ST", "ELABORATION"),
            ("DAO_SUBMITTED_SM", "VALIDATION_SM"),
            ("DAO_VALIDATED_CE", "VALIDATION_ESTIMATION_SB"),
            ("DAO_SENT_TO_CE", "VALIDATION_CE"),
            ("DAO_CREATED", "ELABORATION"),
        ];

        /// <summary>The stage an action moves the dossier into, or null. STAGE_CHANGED carries « FROM → TO » in its details.</summary>
        public static string? StageOf(string action, string? details)
        {
            if (action.StartsWith("STAGE_CHANGED", StringComparison.Ordinal) && details is { } d)
            {
                var arrow = d.IndexOf('→');
                return arrow < 0 ? null : d[(arrow + 1)..].Trim() is { Length: > 0 } to ? to : null;
            }
            foreach (var (code, stage) in ActionStage)
                if (action.StartsWith(code, StringComparison.Ordinal)) return stage;
            return null;
        }

        /// <summary>creation, return, forward (a move of the matrix), or admin (outside the matrix: a data correction).</summary>
        public static string KindOf(string? from, string to)
        {
            if (from == null) return StageTransitionKinds.Creation;
            if (Returns.Contains((from, to))) return StageTransitionKinds.Return;
            return from == to || AnyRoleMay(from, to)
                ? StageTransitionKinds.Forward
                : StageTransitionKinds.Admin;
        }

        private static readonly string[] WorkflowRoles = ["ST", "SM", "CE", "SB"];
        private static bool AnyRoleMay(string from, string to) => WorkflowRoles.Any(r => WorkflowWriteGuard.IsAllowedTransition(r, from, to));

        /// <summary>One history entry, as the rebuild reads it.</summary>
        public sealed record HistoryEvent(string Id, string Action, string? Details, DateTime ActionDate, DateTime Timestamp,
            string? UserId, string? Role);

        /// <summary>The day an entry counts for: the action date entered, else when it was recorded.</summary>
        public static DateTime EventAt(DateTime actionDate, DateTime timestamp) => actionDate != default ? actionDate : timestamp;

        /// <summary>
        /// Rebuilds a dossier's moves from its history: each action that moves into another stage than the current one is
        /// a move, dated by the action. The first move is the creation. When the history does not end in the dossier's
        /// current stage, a last move to it is added, dated by the latest entry and said to be inferred. Every row is
        /// marked Reconstructed. Dates never go backwards.
        /// </summary>
        public static List<StageTransition> Rebuild(string projectId, DateTime createdAt, string currentStage,
            IEnumerable<HistoryEvent> history, DateTime recordedAt)
        {
            var events = history
                .OrderBy(h => h.Timestamp).ThenBy(h => EventAt(h.ActionDate, h.Timestamp))
                .ToList();
            var moves = new List<StageTransition>();
            string? current = null;
            var last = DateTime.MinValue;

            StageTransition Add(string? from, string to, DateTime at, HistoryEvent? source, string? remark)
            {
                if (at < last) at = last;
                last = at;
                var move = new StageTransition
                {
                    ProjectId = projectId,
                    FromStage = from,
                    ToStage = to,
                    At = at,
                    // one record time per dossier, a millisecond apart: the moves keep their order even when two
                    // share a date (readers sort by RecordedAt, then At)
                    RecordedAt = recordedAt.AddMilliseconds(moves.Count),
                    ActorId = source?.UserId is { Length: > 0 } u ? u : null,
                    ActorRole = source?.Role is { Length: > 0 } r ? r : null,
                    Kind = KindOf(from, to),
                    Remark = remark,
                    HistoryEntryId = source?.Id,
                    Reconstructed = true,
                };
                moves.Add(move);
                return move;
            }

            foreach (var e in events)
            {
                var to = StageOf(e.Action, e.Details);
                if (to == null) continue;
                var at = EventAt(e.ActionDate, e.Timestamp);
                if (current == null)
                {
                    // the dossier starts where its first move says (a draft created then submitted at once starts in
                    // elaboration and moves the same day)
                    var start = e.Action.StartsWith("DAO_CREATED", StringComparison.Ordinal) ? to : "ELABORATION";
                    Add(null, start, Min(createdAt, at), e.Action.StartsWith("DAO_CREATED", StringComparison.Ordinal) ? e : null, null);
                    current = start;
                }
                if (to == current) continue;
                var kind = KindOf(current, to);
                Add(current, to, at, e, kind == StageTransitionKinds.Return && !string.IsNullOrWhiteSpace(e.Details) ? Trim(e.Details) : null);
                current = to;
            }

            if (current == null)
            {
                Add(null, "ELABORATION", createdAt, null, null);
                current = "ELABORATION";
            }
            if (current != currentStage)
            {
                var latest = events.Count > 0 ? events.Max(e => EventAt(e.ActionDate, e.Timestamp)) : createdAt;
                Add(current, currentStage, latest, null, InferredRemark);
            }
            return moves;
        }

        /// <summary>Said on a rebuilt move whose date is not recorded anywhere.</summary>
        public const string InferredRemark = "Date non enregistrée : déduite de la dernière action du dossier.";

        private static DateTime Min(DateTime a, DateTime b) => a <= b ? a : b;
        private static string Trim(string s) => s.Length <= 1000 ? s.Trim() : s[..1000].Trim();
    }
}
