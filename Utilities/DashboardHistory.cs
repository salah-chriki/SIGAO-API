using sigao.api.DTOs;

namespace sigao.api.Utilities
{
    /// <summary>
    /// The history events of a dossier that the views fed by GET /api/projects/dashboard-projects (and the supervision
    /// inbox's GET /api/projects/pending-action-projects, which runs the same inbox rules) read, out of the
    /// whole history (perf round 5: SB 4.9 MB, SM 3.2 MB, Admin 33 MB, almost all history). Those views and what they
    /// read, in the web app:
    /// <list type="bullet">
    /// <item>task-inbox.ts <c>lastActivity</c> (inbox, /daos stage board): the latest date among events other than
    /// DAO_DRAFT_SAVED;</item>
    /// <item>task-inbox.ts <c>rulesFor</c> → <c>latestOf</c>: the latest of the SB's estimation verdicts;</item>
    /// <item>ce-dashboard.tsx: the latest CE decision (validated or revision requested);</item>
    /// <item>project-card.tsx → LifecycleTracker <c>compact</c> → stage-journey.ts: whether a TENDER_UNSUCCESSFUL*
    /// event exists, and which stages appear at all (only their presence, never dates or counts).</item>
    /// </list>
    /// For each of those, every event that can decide the answer is kept, ties on the date included, in the original
    /// order (the web breaks date ties by order). So each function gives the same result on the kept events as on the
    /// whole history. The date is the action date, as the web's <c>actionDate ?? timestamp</c> (the DTO's
    /// ActionDate is never null). A view that needs more must read the full project (GET /api/projects/{id}) or
    /// this list must keep more: tests/.../DashboardHistoryTests.cs pins each rule.
    /// </summary>
    public static class DashboardHistory
    {
        private const string DraftSaved = "DAO_DRAFT_SAVED";
        private const string Unsuccessful = "TENDER_UNSUCCESSFUL";
        private static readonly string[] SbVerdicts = ["DAO_ESTIMATION_VALIDATED_SB", "DAO_ESTIMATION_REJECTED_SB"];
        private static readonly string[] CeDecisions = ["DAO_VALIDATED_CE", "DAO_REVISION_REQUEST_CE"];

        public static List<DashboardHistoryDto> Keep(List<DashboardHistoryDto> history)
        {
            if (history.Count <= 1)
                return history;

            var keep = new bool[history.Count];

            // every event dated at the maximum among those matching: enough for "latest" whatever the tie order
            void KeepLatest(Func<DashboardHistoryDto, bool> matches)
            {
                DateTime? max = null;
                foreach (var e in history)
                {
                    if (matches(e) && (max == null || e.ActionDate > max))
                        max = e.ActionDate;
                }

                if (max == null) return;
                for (var i = 0; i < history.Count; i++)
                {
                    if (matches(history[i]) && history[i].ActionDate == max)
                        keep[i] = true;
                }
            }

            KeepLatest(e => e.Action != DraftSaved);
            KeepLatest(e => SbVerdicts.Contains(e.Action));
            KeepLatest(e => CeDecisions.Contains(e.Action));

            var stages = new HashSet<string>(StringComparer.Ordinal);
            var unsuccessfulKept = false;
            for (var i = 0; i < history.Count; i++)
            {
                var e = history[i];
                if (!string.IsNullOrEmpty(e.Stage) && stages.Add(e.Stage))
                    keep[i] = true;
                if (!unsuccessfulKept && e.Action.StartsWith(Unsuccessful, StringComparison.Ordinal))
                {
                    keep[i] = true;
                    unsuccessfulKept = true;
                }
            }

            var kept = new List<DashboardHistoryDto>();
            for (var i = 0; i < history.Count; i++)
                if (keep[i]) kept.Add(history[i]);
            return kept;
        }
    }
}
