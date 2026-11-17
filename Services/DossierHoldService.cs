using Microsoft.EntityFrameworkCore;
using sigao.api.Data;
using sigao.api.DTOs;
using sigao.api.Models;
using sigao.api.Utilities;

namespace sigao.api.Services
{
    /// <summary>What DossierHold needs to know about a dossier besides what the stored moves and history say.</summary>
    public sealed record HoldSubject(string ProjectId, string Stage, decimal EstimatedBudget, bool HasRevisions,
        IReadOnlyList<DashboardMarketDto> Markets);

    public interface IDossierHoldService
    {
        /// <summary>The follow-up (holders, waits, total duration) of each dossier, from the stored moves and history.</summary>
        Task<Dictionary<string, FollowUpDto>> ComputeAsync(IReadOnlyList<HoldSubject> subjects);

        /// <summary>The dossier's journey: every stage move with the time spent after it. Null when the dossier does not exist.</summary>
        Task<JourneyDto?> GetJourneyAsync(string projectId);

        /// <summary>The follow-up of list rows (/daos, the bottleneck report). `markets`: the contracting DAOs' markets, when already read.</summary>
        Task<Dictionary<string, FollowUpDto>> ComputeForRowsAsync(IReadOnlyList<ProjectSummaryRow> rows,
            Dictionary<string, List<DashboardMarketDto>>? markets = null);
    }

    /// <summary>
    /// Reads the stored moves (StageTransitions), the publication date and the contracting steps of a set of dossiers in
    /// a few queries, and applies DossierHold with the working-day calendar and the stage thresholds. Shared by the
    /// /daos list, the alert centre and the dossier page so they never disagree.
    /// </summary>
    public class DossierHoldService(AppDbContext context, IWorkCalendarService calendar, sigao.api.Interfaces.IProjectRepository projects,
        TimeProvider? clock = null, FollowUpCache? cache = null) : IDossierHoldService
    {
        // SQL Server caps a query at 2,100 parameters
        private const int Chunk = 500;

        private DateTime Today() => AlertRules.Today((clock ?? TimeProvider.System).GetUtcNow().UtcDateTime);

        // Moves are read in the order the server recorded them (RecordedAt), then by date: an action date is often a
        // day without a time, so it can sort before a move recorded earlier the same day. Rebuilt moves share one
        // RecordedAt and are in date order.
        private sealed record Move(string ProjectId, string? FromStage, string ToStage, DateTime At, DateTime RecordedAt, bool Reconstructed, string? Remark);

        // The cached follow-ups (FollowUpCache), the others computed and kept
        public async Task<Dictionary<string, FollowUpDto>> ComputeAsync(IReadOnlyList<HoldSubject> subjects)
        {
            if (cache is not { Enabled: true } || subjects.Count == 0) return await ComputeUncachedAsync(subjects);
            var generation = cache.Generation;
            var today = Today();
            var result = new Dictionary<string, FollowUpDto>();
            var missing = new List<(HoldSubject Subject, string Key)>();
            foreach (var subject in subjects)
            {
                var key = FollowUpCache.Key(subject, today);
                if (cache.TryGet(key, generation, out var cached))
                {
                    if (cached != null)
                    {
                        result[subject.ProjectId] = cached;
                    }
                }
                else
                {
                    missing.Add((subject, key));
                }
            }
            if (missing.Count == 0) return result;
            var computed = await ComputeUncachedAsync([.. missing.Select(m => m.Subject)]);
            foreach (var (subject, key) in missing)
            {
                var value = computed.GetValueOrDefault(subject.ProjectId);
                cache.Set(key, generation, value);
                if (value != null)
                {
                    result[subject.ProjectId] = value;
                }
            }
            return result;
        }

        private async Task<Dictionary<string, FollowUpDto>> ComputeUncachedAsync(IReadOnlyList<HoldSubject> subjects)
        {
            var result = new Dictionary<string, FollowUpDto>();
            if (subjects.Count == 0) return result;
            var workingDays = await calendar.GetWorkingDaysAsync();
            var thresholds = await calendar.GetThresholdsAsync();
            var today = Today();

            foreach (var chunk in subjects.Chunk(Chunk))
            {
                var ids = chunk.Select(s => s.ProjectId).ToList();
                var moves = (await context.StageTransitions.AsNoTracking()
                        .Where(t => ids.Contains(t.ProjectId))
                        .Select(t => new Move(t.ProjectId, t.FromStage, t.ToStage, t.At, t.RecordedAt, t.Reconstructed, t.Remark))
                        .ToListAsync())
                    .ToLookup(m => m.ProjectId);

                var tendering = chunk.Where(s => s.Stage == "TENDERING").Select(s => s.ProjectId).ToList();
                var published = tendering.Count == 0 ? [] : (await context.ProjectHistories.AsNoTracking()
                        .Where(h => h.ProjectId != null && tendering.Contains(h.ProjectId) && h.Action.StartsWith("TENDER_PUBLISHED"))
                        .Select(h => new { h.ProjectId, h.ActionDate, h.Timestamp })
                        .ToListAsync())
                    .GroupBy(h => h.ProjectId!)
                    .ToDictionary(g => g.Key, g => g.Max(h => StageTransitionRules.EventAt(h.ActionDate, h.Timestamp)));

                var contracting = chunk.Where(s => s.Stage == "CONTRACTING").Select(s => s.ProjectId).ToList();
                // the contracting steps, and the ordre de service that ends a market's contracting (« Contractualisé »)
                string[] steps = [.. DossierHold.ContractStepActions, DossierHold.ServiceOrderAction];
                var marketEvents = (contracting.Count == 0
                        ? []
                        : (await context.ProjectHistories.AsNoTracking()
                            .Where(h => h.ProjectId != null && h.MarketId != null && contracting.Contains(h.ProjectId) && steps.Contains(h.Action))
                            .Select(h => new { h.ProjectId, h.MarketId, h.Action, h.ActionDate, h.Timestamp })
                            .ToListAsync())
                            .Select(h => (ProjectId: h.ProjectId!, Event: new DossierHold.MarketEvent(h.MarketId!, h.Action,
                                StageTransitionRules.EventAt(h.ActionDate, h.Timestamp))))
                            .ToList())
                    .ToLookup(x => x.ProjectId, x => x.Event);

                // dossiers without any move (the rebuild has not run): their latest action stands in, said to be inferred
                var withoutMoves = ids.Where(id => !moves[id].Any()).ToList();
                var lastActivity = withoutMoves.Count == 0 ? [] : (await context.ProjectHistories.AsNoTracking()
                        .Where(h => h.ProjectId != null && withoutMoves.Contains(h.ProjectId) && h.Action != "DAO_DRAFT_SAVED")
                        .Select(h => new { h.ProjectId, h.ActionDate, h.Timestamp })
                        .ToListAsync())
                    .GroupBy(h => h.ProjectId!)
                    .ToDictionary(g => g.Key, g => g.Max(h => StageTransitionRules.EventAt(h.ActionDate, h.Timestamp)));

                foreach (var subject in chunk)
                {
                    var projectMoves = moves[subject.ProjectId].OrderBy(m => m.RecordedAt).ThenBy(m => m.At).ToList();
                    result[subject.ProjectId] = Build(subject, projectMoves,
                        published.TryGetValue(subject.ProjectId, out var p) ? p : null,
                        [.. marketEvents[subject.ProjectId]],
                        lastActivity.TryGetValue(subject.ProjectId, out var a) ? a : null,
                        today, workingDays, thresholds);
                }
            }
            return result;
        }

        private static FollowUpDto Build(HoldSubject s, List<Move> moves, DateTime? publishedAt, List<DossierHold.MarketEvent> marketEvents,
            DateTime? lastActivity, DateTime today, WorkingDays workingDays, StageThresholds thresholds)
        {
            var dto = new FollowUpDto();
            var entered = moves.LastOrDefault(m => m.ToStage == s.Stage);
            var started = moves.FirstOrDefault();
            dto.StartedAt = started?.At;
            dto.StageEnteredAt = entered?.At ?? lastActivity;
            dto.StageEnteredReconstructed = entered?.Reconstructed == true;
            dto.StageEnteredInferred = entered == null || entered.Remark == StageTransitionRules.InferredRemark;

            if (DossierHold.IsContracted(s.Stage, s.Markets))
            {
                // every market has its ordre de service: the circuit ends with the last one
                dto.Finished = true;
                dto.Contracted = true;
                var orders = marketEvents.Where(e => e.Action == DossierHold.ServiceOrderAction).Select(e => e.Date).ToList();
                dto.ContractedAt = orders.Count > 0 ? orders.Max() : null;
                var end = dto.ContractedAt ?? entered?.At;
                if (started != null && end != null)
                {
                    dto.TotalWorkingDays = workingDays.Between(started.At, end.Value);
                    dto.TotalCalendarDays = WorkingDays.CalendarDays(started.At, end.Value);
                }
                return dto;
            }

            if (AlertRules.OutOfWorkflowStages.Contains(s.Stage))
            {
                dto.Finished = true;
                // the treatment ends when the dossier leaves contractualisation (or is closed)
                var end = moves.FirstOrDefault(m => AlertRules.OutOfWorkflowStages.Contains(m.ToStage))?.At ?? entered?.At;
                if (started != null && end != null)
                {
                    dto.TotalWorkingDays = workingDays.Between(started.At, end.Value);
                    dto.TotalCalendarDays = WorkingDays.CalendarDays(started.At, end.Value);
                }
                return dto;
            }

            if (started != null)
            {
                dto.TotalWorkingDays = workingDays.Between(started.At, today);
                dto.TotalCalendarDays = WorkingDays.CalendarDays(started.At, today);
            }
            if (dto.StageEnteredAt is not { } since) return dto;
            dto.StageWorkingDays = workingDays.Between(since, today);

            var (warning, critical, isDefault) = thresholds.For(s.Stage);
            var holders = DossierHold.Holders(new DossierHold.Input
            {
                Stage = s.Stage,
                StageEnteredAt = since,
                Markets = s.Markets,
                HasRevisions = s.HasRevisions,
                PublishedAt = publishedAt,
                EstimatedBudget = s.EstimatedBudget,
                MarketEvents = marketEvents,
            }, today);
            foreach (var h in holders)
            {
                var (wd, cd) = DossierHold.Elapsed(h, today, workingDays);
                dto.Holders.Add(new HoldDto
                {
                    Party = h.Party,
                    Kind = h.Kind,
                    Label = h.Label,
                    Step = h.Step,
                    RecordedBy = h.RecordedBy,
                    Since = h.Since,
                    Until = h.Until,
                    WorkingDays = wd,
                    CalendarDays = cd,
                    Level = DossierHold.Level(h, wd, warning, critical),
                    WarningDays = warning,
                    CriticalDays = critical,
                    DefaultThresholds = isDefault,
                    WarningAt = h.Kind == DossierHold.Kinds.Legal ? null : workingDays.AddWorkingDays(h.Since, warning),
                    CriticalAt = h.Kind == DossierHold.Kinds.Legal ? null : workingDays.AddWorkingDays(h.Since, critical),
                    ProvisionalHolidays = h.Kind != DossierHold.Kinds.Legal
                        && workingDays.HasProvisionalBetween(h.Since, workingDays.AddWorkingDays(h.Since, critical)),
                    Draft = h.Draft,
                    MarketIds = [.. h.MarketIds],
                });
            }
            dto.Level = dto.Holders.Select(h => h.Level)
                .OrderBy(l => l switch { DossierHold.Levels.Critical => 0, DossierHold.Levels.Warning => 1, _ => 2 })
                .FirstOrDefault() ?? DossierHold.Levels.Normal;
            return dto;
        }

        public async Task<Dictionary<string, FollowUpDto>> ComputeForRowsAsync(IReadOnlyList<ProjectSummaryRow> rows,
            Dictionary<string, List<DashboardMarketDto>>? markets = null)
        {
            var withDao = rows.Where(r => r.DaoId != null && r.DaoStage != null).ToList();
            if (withDao.Count == 0) return [];
            if (markets == null)
            {
                var contractingDaoIds = withDao.Where(r => r.DaoStage == "CONTRACTING").Select(r => r.DaoId!).ToList();
                markets = contractingDaoIds.Count > 0 ? await projects.GetMarketsByDaoAsync(contractingDaoIds) : [];
            }
            var returned = withDao.Any(r => r.DaoStage == "ELABORATION") ? await projects.GetDaoIdsWithRevisionsAsync() : [];
            return await ComputeAsync([.. withDao.Select(r => new HoldSubject(r.Id, r.DaoStage!, r.LotBudgets.Sum(),
                returned.Contains(r.DaoId!), markets.TryGetValue(r.DaoId!, out var m) ? m : []))]);
        }

        public async Task<JourneyDto?> GetJourneyAsync(string projectId)
        {
            var project = await context.Projects.AsNoTracking()
                .Where(p => p.Id == projectId && p.Dao != null)
                .Select(p => new { p.Id, Stage = p.Dao!.Stage, EstimatedBudget = p.Dao.Lots.Sum(l => l.EstimatedBudget), DaoId = p.Dao.Id })
                .FirstOrDefaultAsync();
            if (project == null) return null;

            var hasRevisions = await context.Revisions.AsNoTracking()
                .AnyAsync(r => r.ReviewableId == project.DaoId && r.ReviewableType == ReviewableTypes.Dao);
            var markets = project.Stage == "CONTRACTING"
                ? (await projects.GetMarketsByDaoAsync([project.DaoId])).GetValueOrDefault(project.DaoId) ?? []
                : [];

            var followUp = (await ComputeAsync([new HoldSubject(project.Id, project.Stage, project.EstimatedBudget, hasRevisions, markets)]))[project.Id];
            var workingDays = await calendar.GetWorkingDaysAsync();
            var today = Today();

            var moves = await context.StageTransitions.AsNoTracking()
                .Where(t => t.ProjectId == projectId)
                .OrderBy(t => t.RecordedAt).ThenBy(t => t.At)
                .Select(t => new
                {
                    t.Id, t.FromStage, t.ToStage, t.At, t.RecordedAt, t.Kind, t.Remark, t.Reconstructed, t.ActorRole,
                    ActorName = t.Actor != null ? t.Actor.FullName : null,
                })
                .ToListAsync();
            var visits = new Dictionary<string, int>();
            var steps = new List<JourneyStepDto>();
            for (var i = 0; i < moves.Count; i++)
            {
                var m = moves[i];
                visits[m.ToStage] = visits.GetValueOrDefault(m.ToStage) + 1;
                var current = i == moves.Count - 1;
                DateTime? left = current ? null : moves[i + 1].At;
                var end = left ?? (AlertRules.OutOfWorkflowStages.Contains(m.ToStage) ? m.At : today);
                steps.Add(new JourneyStepDto
                {
                    Id = m.Id,
                    FromStage = m.FromStage,
                    ToStage = m.ToStage,
                    At = m.At,
                    RecordedAt = m.RecordedAt,
                    ActorName = m.ActorName,
                    ActorRole = m.ActorRole,
                    Kind = m.Kind,
                    Remark = m.Remark == StageTransitionRules.InferredRemark ? null : m.Remark,
                    Reconstructed = m.Reconstructed,
                    Inferred = m.Remark == StageTransitionRules.InferredRemark,
                    Visit = visits[m.ToStage],
                    LeftAt = left,
                    WorkingDays = workingDays.Between(m.At, end),
                    CalendarDays = WorkingDays.CalendarDays(m.At, end),
                    Current = current,
                });
            }

            var lastRows = await context.ProjectHistories.AsNoTracking()
                .Where(h => h.ProjectId == projectId && h.Action != "DAO_DRAFT_SAVED")
                .Select(h => new { h.Action, h.ActionDate, h.Timestamp, h.ActorRole, UserName = h.User != null ? h.User.FullName : null, UserRole = h.User != null ? h.User.Role : null })
                .ToListAsync();
            // by day, then by record time: an action date often has no time, the creation entry has one
            var last = lastRows
                .OrderByDescending(h => StageTransitionRules.EventAt(h.ActionDate, h.Timestamp).Date)
                .ThenByDescending(h => h.Timestamp)
                .FirstOrDefault();

            return new JourneyDto
            {
                FollowUp = followUp,
                Steps = steps,
                Returns = steps.Count(s => s.Kind == StageTransitionKinds.Return),
                LastAction = last == null ? null : new LastActionDto
                {
                    Action = last.Action,
                    At = StageTransitionRules.EventAt(last.ActionDate, last.Timestamp),
                    UserName = last.UserName,
                    Role = last.ActorRole ?? last.UserRole,
                },
            };
        }
    }
}
