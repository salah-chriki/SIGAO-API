using Microsoft.EntityFrameworkCore;
using sigao.api.Data;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Utilities;

namespace sigao.api.Services
{
    /// <summary>
    /// « Délais et goulets » (business-alignment plan, phase 6): where the dossiers wait now and where time went over a
    /// period, computed from the recorded stage moves (StageTransitions) and the current holders (DossierHold), over
    /// the dossiers the viewer may see (the /daos scope). Nothing is estimated: a figure from fewer than
    /// MinSample visits shows no percentile, and rebuilt moves are counted so the page can say how many there are.
    ///
    /// Definitions (shown on the page):
    /// - a visit is one stay at a stage, from the move into it to the move out of it, in working days;
    /// - a visit counts in the period when the dossier left the stage within it;
    /// - median: middle value (mean of the two middle ones); 90th percentile: nearest rank;
    /// - end-to-end: from the dossier's creation to its first arrival at contractualisation, by month of arrival.
    /// </summary>
    public interface IBottleneckService
    {
        Task<BottleneckReportDto> GetAsync(string? scopeUserId, DateTime? periodStart, DateTime? periodEnd, string? directionId);
    }

    public class BottleneckService(AppDbContext context, IProjectRepository projects, IDossierHoldService holds,
        IWorkCalendarService calendar, TimeProvider? clock = null) : IBottleneckService
    {
        public const int MinSample = 5;
        private const int Chunk = 500;

        /// <summary>Age buckets of the current waits, in working days: [0-4], [5-9], [10-19], [20+].</summary>
        public static readonly int[] BucketStarts = [0, 5, 10, 20];

        /// <summary>The workflow stages, in order; the report stops at contractualisation.</summary>
        public static readonly string[] Stages =
            ["ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION", "TENDERING", "AWARDING", "CONTRACTING"];

        /// <summary>Who holds a dossier at each stage (DossierHold), as said in the per-stage table.</summary>
        public static readonly IReadOnlyDictionary<string, (string Holder, string Kind)> StageHolders = new Dictionary<string, (string, string)>
        {
            ["ELABORATION"] = ("Service technique", DossierHold.Kinds.Service),
            ["VALIDATION_SM"] = ("Service des marchés", DossierHold.Kinds.Service),
            ["VALIDATION_CE"] = ("Contrôleur d’État", DossierHold.Kinds.Outside),
            ["VALIDATION_ESTIMATION_SB"] = ("Service budget", DossierHold.Kinds.Service),
            ["READY_FOR_PUBLICATION"] = ("Service des marchés", DossierHold.Kinds.Service),
            ["TENDERING"] = ("Délai légal, puis service des marchés", "mixed"),
            ["AWARDING"] = ("Commission d’appel d’offres", DossierHold.Kinds.Outside),
            ["CONTRACTING"] = ("Plusieurs : ST, SB, SM, titulaire, visa", "mixed"),
        };

        public async Task<BottleneckReportDto> GetAsync(string? scopeUserId, DateTime? periodStart, DateTime? periodEnd, string? directionId)
        {
            var now = (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
            var today = AlertRules.Today(now);
            var end = (periodEnd ?? today).Date;
            var start = (periodStart ?? end.AddMonths(-12)).Date;
            if (start > end) (start, end) = (end, start);

            var rows = (await projects.GetSummaryRowsAsync(string.IsNullOrWhiteSpace(scopeUserId) ? null : scopeUserId))
                .Where(r => r.DaoId != null && (string.IsNullOrWhiteSpace(directionId) || r.DirectionId == directionId))
                .ToList();
            var report = new BottleneckReportDto { From = start, To = end, GeneratedAt = now };
            var workingDays = await calendar.GetWorkingDaysAsync();
            var byId = rows.ToDictionary(r => r.Id);

            // ---- now: who holds the dossiers in the workflow, for how long
            var inWorkflow = rows.Where(r => Stages.Contains(r.DaoStage)).ToList();
            var followUps = await holds.ComputeForRowsAsync(inWorkflow);
            report.Dossiers = inWorkflow.Count;
            var current = followUps.SelectMany(f => f.Value.Holders.Select(h => (ProjectId: f.Key, Hold: h))).ToList();
            static IEnumerable<int> perDossier(IEnumerable<(string ProjectId, HoldDto Hold)> waits) => waits
                .Where(c => c.Hold.Kind != DossierHold.Kinds.Legal)
                .GroupBy(c => c.ProjectId)
                .Select(d => d.Max(c => c.Hold.WorkingDays));
            report.Backlog = [.. current
                .GroupBy(c => c.Hold.Party)
                .Select(g =>
                {
                    var oldest = g.Where(c => c.Hold.Kind != DossierHold.Kinds.Legal).OrderByDescending(c => c.Hold.WorkingDays).FirstOrDefault();
                    var first = g.First().Hold;
                    return new BacklogRowDto
                    {
                        Party = g.Key,
                        Label = first.Label,
                        Kind = first.Kind,
                        Dossiers = g.Select(c => c.ProjectId).Distinct().Count(),
                        Warning = g.Where(c => c.Hold.Level == DossierHold.Levels.Warning).Select(c => c.ProjectId).Distinct().Count(),
                        Critical = g.Where(c => c.Hold.Level == DossierHold.Levels.Critical).Select(c => c.ProjectId).Distinct().Count(),
                        // one wait per dossier (its longest with this party): a dossier with two steps at the same party
                        // (several markets) is counted once, like in « Dossiers »
                        Buckets = [.. BucketStarts.Select((b, i) => perDossier(g).Count(d =>
                            d >= b && (i == BucketStarts.Length - 1 || d < BucketStarts[i + 1])))],
                        AccumulatedDays = perDossier(g).Sum(),
                        Oldest = oldest.ProjectId == null ? null : Ref(byId[oldest.ProjectId], oldest.Hold.WorkingDays),
                    };
                })
                .OrderByDescending(b => b.AccumulatedDays).ThenByDescending(b => b.Dossiers)];

            report.Oldest = [.. current
                .Where(c => c.Hold.Kind != DossierHold.Kinds.Legal)
                .GroupBy(c => c.ProjectId)
                .Select(g => g.OrderByDescending(c => c.Hold.WorkingDays).First())
                .OrderByDescending(c => c.Hold.WorkingDays)
                .Take(10)
                .Select(c => new OldestDossierDto
                {
                    Dossier = Ref(byId[c.ProjectId], c.Hold.WorkingDays),
                    Stage = byId[c.ProjectId].DaoStage!,
                    HolderLabel = c.Hold.Label,
                    HolderKind = c.Hold.Kind,
                    Level = c.Hold.Level,
                    Since = c.Hold.Since,
                })];

            // ---- over the period: the recorded moves of the dossiers in scope
            var ids = rows.Select(r => r.Id).ToList();
            var moves = new List<(string ProjectId, string? From, string To, DateTime At, DateTime RecordedAt, string Kind, bool Rebuilt, string? Role, string? Actor)>();
            foreach (var chunk in ids.Chunk(Chunk))
            {
                var part = chunk.ToList();
                moves.AddRange((await context.StageTransitions.AsNoTracking()
                        .Where(t => part.Contains(t.ProjectId))
                        .Select(t => new { t.ProjectId, t.FromStage, t.ToStage, t.At, t.RecordedAt, t.Kind, t.Reconstructed, t.ActorRole, Actor = t.Actor != null ? t.Actor.FullName : null })
                        .ToListAsync())
                    .Select(t => (t.ProjectId, t.FromStage, t.ToStage, t.At, t.RecordedAt, t.Kind, t.Reconstructed, t.ActorRole, t.Actor)));
            }

            var visits = new List<(string ProjectId, string Stage, DateTime Start, DateTime End, int Days, bool Rebuilt)>();
            foreach (var group in moves.GroupBy(m => m.ProjectId))
            {
                var ordered = group.OrderBy(m => m.RecordedAt).ThenBy(m => m.At).ToList();
                for (var i = 0; i + 1 < ordered.Count; i++)
                {
                    var leftAt = ordered[i + 1].At;
                    if (leftAt.Date < start || leftAt.Date > end) continue;
                    visits.Add((group.Key, ordered[i].To, ordered[i].At, leftAt, workingDays.Between(ordered[i].At, leftAt),
                        ordered[i].Rebuilt || ordered[i + 1].Rebuilt));
                }
            }
            report.Visits = visits.Count;
            report.ReconstructedVisits = visits.Count(v => v.Rebuilt);

            var totalDays = visits.Where(v => Stages.Contains(v.Stage)).Sum(v => v.Days);
            report.StageDurations = [.. Stages.Select(stage =>
            {
                var of = visits.Where(v => v.Stage == stage).Select(v => v.Days).OrderBy(d => d).ToList();
                var now = current.Where(c => byId[c.ProjectId].DaoStage == stage).GroupBy(c => c.ProjectId)
                    .Select(g => g.Where(c => c.Hold.Kind != DossierHold.Kinds.Legal).Select(c => c.Hold.WorkingDays).DefaultIfEmpty(0).Max()).ToList();
                var (holder, kind) = StageHolders[stage];
                return new StageDurationRowDto
                {
                    Stage = stage,
                    Holder = holder,
                    HolderKind = kind,
                    Current = now.Count,
                    CurrentAccumulatedDays = now.Sum(),
                    Completed = of.Count,
                    Median = of.Count >= MinSample ? Median(of) : null,
                    P90 = of.Count >= MinSample ? NearestRank(of, 0.90) : null,
                    Max = of.Count > 0 ? of[^1] : null,
                    TotalDays = of.Sum(),
                    Share = totalDays > 0 ? Math.Round(100m * of.Sum() / totalDays, 1) : null,
                    Reconstructed = visits.Count(v => v.Stage == stage && v.Rebuilt),
                    Values = of,
                };
            })];
            report.HolderDurations = [.. Stages
                .GroupBy(stage => StageHolders[stage])
                .Select(g =>
                {
                    var stages = g.ToList();
                    var of = visits.Where(v => stages.Contains(v.Stage)).Select(v => v.Days).OrderBy(d => d).ToList();
                    return new HolderDurationRowDto
                    {
                        Holder = g.Key.Holder,
                        HolderKind = g.Key.Kind,
                        Stages = stages,
                        Completed = of.Count,
                        Median = of.Count >= MinSample ? Median(of) : null,
                        P90 = of.Count >= MinSample ? NearestRank(of, 0.90) : null,
                        Max = of.Count > 0 ? of[^1] : null,
                        TotalDays = of.Sum(),
                        Share = totalDays > 0 ? Math.Round(100m * of.Sum() / totalDays, 1) : null,
                        Reconstructed = visits.Count(v => stages.Contains(v.Stage) && v.Rebuilt),
                        Values = of,
                    };
                })
                .OrderByDescending(h => h.TotalDays)];

            // returns for corrections in the period: at which stage, by whom
            report.Returns = [.. moves
                .Where(m => m.Kind == StageTransitionKinds.Return && m.At.Date >= start && m.At.Date <= end)
                .GroupBy(m => (m.From, m.To, m.Role, m.Actor))
                .Select(g => new ReturnRowDto { FromStage = g.Key.From ?? "", ToStage = g.Key.To, ReviewerRole = g.Key.Role, Reviewer = g.Key.Actor, Count = g.Count() })
                .OrderByDescending(r => r.Count)];
            report.ReworkedDossiers = moves.Where(m => m.Kind == StageTransitionKinds.Return)
                .GroupBy(m => m.ProjectId).Count(g => g.Count() >= DaoFollowUp.ReworkReturns);

            // end-to-end: creation → first arrival at contractualisation, by month of arrival
            var ends = moves.GroupBy(m => m.ProjectId)
                .Select(g =>
                {
                    var ordered = g.OrderBy(m => m.RecordedAt).ThenBy(m => m.At).ToList();
                    var arrival = ordered.FirstOrDefault(m => m.To == "CONTRACTING");
                    return arrival.ProjectId == null ? ((DateTime At, int Days)?)null
                        : (arrival.At, workingDays.Between(ordered[0].At, arrival.At));
                })
                .OfType<(DateTime At, int Days)>()
                .Where(e => e.At.Date >= start && e.At.Date <= end)
                .ToList();
            report.Trend = [.. ends
                .GroupBy(e => new DateTime(e.At.Year, e.At.Month, 1))
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var days = g.Select(e => e.Days).OrderBy(d => d).ToList();
                    return new TrendRowDto
                    {
                        Month = g.Key.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture),
                        Count = days.Count,
                        Median = days.Count >= MinSample ? Median(days) : null,
                        Max = days[^1],
                    };
                })];
            return report;
        }

        private static DossierRefDto Ref(ProjectSummaryRow r, int days) => new()
        {
            ProjectId = r.Id,
            Reference = r.DaoReference,
            Title = string.IsNullOrWhiteSpace(r.DaoTitle) ? "Sans titre" : r.DaoTitle!,
            WorkingDays = days,
        };

        /// <summary>Middle value; the mean of the two middle values for an even count. `sorted` ascending.</summary>
        public static decimal Median(IReadOnlyList<int> sorted) =>
            sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[(sorted.Count / 2) - 1] + sorted[sorted.Count / 2]) / 2m;

        /// <summary>Nearest-rank percentile: the smallest value with at least p of the values at or below it. `sorted` ascending.</summary>
        public static int NearestRank(IReadOnlyList<int> sorted, double p) =>
            sorted[Math.Max(0, (int)Math.Ceiling(p * sorted.Count) - 1)];
    }
}
