using System.Globalization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;
using sigao.api.Models;
using sigao.api.Data;
using sigao.api.Utilities;

namespace sigao.api.Services
{
    public class ProjectService : IProjectService
    {
        private readonly IProjectRepository _repository;
        private readonly IProjectPropertiesService _propertiesService;
        private readonly IProjectHistoryService _historyService;
        private readonly IDocumentService _documentService;
        private readonly IFileStorageService _fileStorageService;
        private readonly AppDbContext _context;
        private readonly ILogger<ProjectService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IDossierService? _dossier;
        private readonly IWorkflowNotifier? _notifier;
        private readonly IDossierHoldService? _holds;
        private readonly TimeProvider _clock;
        private readonly ReadCache? _readCache;

        public ProjectService(
            IProjectRepository repository,
            IProjectPropertiesService propertiesService,
            IProjectHistoryService historyService,
            IDocumentService documentService,
            IFileStorageService fileStorageService,
            AppDbContext context,
            ILogger<ProjectService> logger,
            IHttpContextAccessor httpContextAccessor,
            IDossierService? dossier = null,
            IWorkflowNotifier? notifier = null,
            IDossierHoldService? holds = null,
            TimeProvider? clock = null,
            ReadCache? readCache = null
        )
        {
            _readCache = readCache;
            _clock = clock ?? TimeProvider.System;
            _repository = repository;
            _propertiesService = propertiesService;
            _historyService = historyService;
            _documentService = documentService;
            _fileStorageService = fileStorageService;
            _context = context;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            _dossier = dossier;
            _notifier = notifier;
            _holds = holds;
        }

        public async Task<IEnumerable<ProjectDto>> GetAllAsync(string? userId = null)
        {
            try
            {
                IEnumerable<Project> projects;
                if (string.IsNullOrWhiteSpace(userId))
                    projects = await _repository.GetAllAsync();
                else
                    projects = await _repository.GetByUserAccessAsync(userId);

                return await ToDtosWithRevisionsAsync(projects.ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all projects");
                throw;
            }
        }

        // ProjectDtos with their DAO revisions, as GET /projects returns them; shared with GET /projects/{id}/full so the
        // detail page gets exactly the list's element (perf/adr/0002 step 3)
        private async Task<IEnumerable<ProjectDto>> ToDtosWithRevisionsAsync(List<Project> projectList)
        {
            // Get all DAO IDs for batch query of revisions
            var daoIds = projectList
                .Where(p => p.Dao != null)
                .Select(p => p.Dao!.Id)
                .ToList();

            // Query all revisions for these DAOs in one query
            var allRevisions = await _context.Set<Revision>()
                .Where(r => daoIds.Contains(r.ReviewableId) && r.ReviewableType == ReviewableTypes.Dao)
                .Include(r => r.User)
                .ToListAsync();

            // Group revisions by DAO ID
            var revisionsByDaoId = allRevisions
                .GroupBy(r => r.ReviewableId)
                .ToDictionary(g => g.Key, g => g.ToList());

            // Map projects with their revisions
            // Markets are loaded via navigation: Dao.Lots.Market (via repository include)
            return projectList.Select(p =>
            {
                var revisions = p.Dao != null && revisionsByDaoId.TryGetValue(p.Dao.Id, out var daoRevisions)
                    ? daoRevisions
                    : [];

                return ProjectMapper.ToDto(p, revisions);
            });
        }

        // One project exactly as GET /projects returns it to this user (userId null = Admin), or null when it doesn't
        // exist or is out of the user's scope (perf/adr/0002 step 3)
        public async Task<ProjectDto?> GetInListScopeAsync(string id, string? userId)
        {
            var project = await _repository.GetInListScopeAsync(id, userId);
            return project == null ? null : (await ToDtosWithRevisionsAsync([project])).Single();
        }

        public Task<bool> ExistsAsync(string id) => _repository.ExistsAsync(id);

        public Task<HashSet<string>> GetAccessibleProjectIdsAsync(string userId) => _repository.GetAccessibleProjectIdsAsync(userId);
        public Task<string?> ResolveProjectIdAsync(string projectDaoOrMarketId) => _repository.ResolveProjectIdAsync(projectDaoOrMarketId);

        public async Task<IEnumerable<ProjectKpiDto>> GetProjectsForKpis(string? userId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                {
                    var projects = await _repository.GetProjectsForKpis();
                    return projects;
                }

                // one projection, not the whole in-scope graph (perf/round-4)
                return await _repository.GetProjectsForKpisInScopeAsync(userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve projects for KPIs");
                throw;
            }
        }

        public async Task<ProjectDto?> GetByIdAsync(string id)
        {
            try
            {
                // GetByIdAsync does not load the DAO, so GET /projects/{id} used to return a project with an empty
                // DAO (no title, lots or documents); the details loader includes it.
                var project = await _repository.GetWithDetailsAsync(id);
                if (project == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found", id);
                    return null;
                }

                // Query revisions for this DAO (polymorphic - stored separately)
                var revisions = project.Dao != null
                    ? _context.Set<Revision>()
                        .Where(r => r.ReviewableId == project.Dao.Id && r.ReviewableType == ReviewableTypes.Dao)
                        .Include(r => r.User)
                        .ToList()
                    : [];

                return ProjectMapper.ToDto(project, revisions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get project {ProjectId}", id);
                throw;
            }
        }

        public async Task<ProjectDto> CreateAsync(Project project)
        {
            try
            {
                // Business logic validation
                if (project.Dao == null)
                {
                    throw new ArgumentException("Project must have a DAO (Dossier d'Appel d'Offres)");
                }

                if (string.IsNullOrWhiteSpace(project.Dao.Title))
                {
                    _logger.LogWarning("Attempt to create project with empty Dao.Title");
                    throw new ArgumentException("Project title is required");
                }

                // Lots, amounts, lists and lengths: the same rules as the client's form
                sigao.api.Utilities.DaoInputRules.NormalizeAndValidateNew(project.Dao);

                if (string.IsNullOrWhiteSpace(project.ProjectMasterId))
                {
                    _logger.LogWarning("Attempt to create project with empty ProjectMasterId");
                    throw new ArgumentException("Project Master ID is required");
                }
                if (string.IsNullOrWhiteSpace(project.InitiatorId))
                {
                    _logger.LogWarning("Attempt to create project with empty InitiatorId");
                    throw new ArgumentException("Initiator ID is required");
                }

                await EnsureReferencedRowsExistAsync(project);

                TrackCreation(project);
                var created = await _repository.AddAsync(project);
                return ProjectMapper.ToDto(created);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create project {ProjectTitle}", project.Dao?.Title);
                throw;
            }
        }

        /// <summary>
        /// The dossier's first stage moves, saved with it: the creation (in elaboration) and, for « Créer et soumettre »,
        /// the move to the SM's validation. Dated by the creation entries, actor = the initiator (the caller).
        /// </summary>
        private void TrackCreation(Project project)
        {
            var role = _httpContextAccessor?.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value;
            var now = _clock.GetUtcNow().UtcDateTime;
            var created = project.History.FirstOrDefault(h => h.Action.StartsWith("DAO_CREATED", StringComparison.Ordinal));
            var createdAt = created != null && created.ActionDate != default ? created.ActionDate : now;
            StageTransition Move(string? from, string to, DateTime at, ProjectHistory? entry) => new()
            {
                Project = project,
                ProjectId = project.Id,
                FromStage = from,
                ToStage = to,
                At = at,
                RecordedAt = now,
                ActorId = string.IsNullOrEmpty(project.InitiatorId) ? null : project.InitiatorId,
                ActorRole = role,
                Kind = StageTransitionRules.KindOf(from, to),
                HistoryEntryId = entry?.Id,
            };
            _context.StageTransitions.Add(Move(null, "ELABORATION", createdAt, created));
            var stage = project.Dao?.Stage ?? "ELABORATION";
            if (stage != "ELABORATION")
            {
                var submitted = project.History.FirstOrDefault(h => StageTransitionRules.StageOf(h.Action, h.Details) == stage);
                var at = submitted != null && submitted.ActionDate != default ? submitted.ActionDate : createdAt;
                _context.StageTransitions.Add(Move("ELABORATION", stage, at < createdAt ? createdAt : at, submitted));
            }
        }

        /// <summary>
        /// The row of a stage change: dated by the action date entered with the entry that makes the move (else the latest
        /// entry of the write, else now), with the reason given on a return (the entry's text, else the new remark).
        /// </summary>
        internal static StageTransition StageTransitionFor(Project existing, string from, string to, IReadOnlyList<ProjectHistory> added,
            ProjectDto incoming, string? actorId, string? actorRole, DateTime now, DateTime? previousAt = null)
        {
            var entry = added.LastOrDefault(h => StageTransitionRules.StageOf(h.Action, h.Details) == to)
                ?? added.Where(h => !h.Action.StartsWith("STAGE_CHANGED", StringComparison.Ordinal)).OrderBy(h => h.ActionDate).LastOrDefault()
                ?? (added.Count > 0 ? added[^1] : null);
            var kind = StageTransitionRules.KindOf(from, to);
            if (kind == StageTransitionKinds.Admin && actorRole != "Admin") kind = StageTransitionKinds.Forward;
            string? remark = null;
            if (kind == StageTransitionKinds.Return)
            {
                // a remark sent with the return is new: it has no id yet (RevisionDto.Id)
                var revision = (incoming.Dao?.Revisions ?? []).Where(r => string.IsNullOrEmpty(r.Id))
                    .Select(r => r.Comment).LastOrDefault(c => !string.IsNullOrWhiteSpace(c));
                var text = !string.IsNullOrWhiteSpace(entry?.Details) && !entry.Action.StartsWith("STAGE_CHANGED", StringComparison.Ordinal)
                    ? entry.Details : revision;
                remark = string.IsNullOrWhiteSpace(text) ? null : text.Trim()[..Math.Min(text.Trim().Length, 1000)];
            }
            return new StageTransition
            {
                ProjectId = existing.Id,
                FromStage = from,
                ToStage = to,
                // never before the previous move: an action date has no time, the previous move may have one
                At = Latest(entry != null && entry.ActionDate != default ? entry.ActionDate : now, previousAt),
                RecordedAt = now,
                ActorId = actorId,
                ActorRole = actorRole,
                Kind = kind,
                Remark = remark,
                HistoryEntryId = entry?.Id,
            };
        }

        private static DateTime Latest(DateTime at, DateTime? previous) => previous is { } p && p > at ? p : at;

        public const int OverrideJustificationMinLength = 20;

        /// <summary>
        /// Publishing while the SB's latest estimation verdict is a réserve is the SM's decision to override it
        /// (audit R6): the request must carry a TENDER_PUBLISHED_OVER_SB_RESERVE entry with a written justification.
        /// </summary>
        private static void EnsureSbReserveOverrideIsJustified(Project existing, ProjectDto projectDto)
        {
            var publishing = existing.Dao != null && existing.Dao.IsPublished != true && projectDto.Dao?.IsPublished == true;
            if (!publishing) return;

            var latestSbVerdict = existing.History
                .Where(h => h.Action.StartsWith("DAO_ESTIMATION_VALIDATED_SB", StringComparison.Ordinal) || h.Action.StartsWith("DAO_ESTIMATION_REJECTED_SB", StringComparison.Ordinal))
                .OrderByDescending(h => h.Timestamp)
                .FirstOrDefault();
            if (latestSbVerdict == null || !latestSbVerdict.Action.StartsWith("DAO_ESTIMATION_REJECTED_SB", StringComparison.Ordinal)) return;

            var justified = projectDto.History?.Any(h =>
                h.Action.StartsWith("TENDER_PUBLISHED_OVER_SB_RESERVE", StringComparison.Ordinal)
                && (h.Details?.Trim().Length ?? 0) >= OverrideJustificationMinLength) ?? false;
            if (!justified)
                throw new ArgumentException($"Le SB a émis une réserve sur l'estimation : publier malgré cette réserve exige une justification écrite d'au moins {OverrideJustificationMinLength} caractères.");
        }

        public async Task UpdateAsync(string id, ProjectDto projectDto, string? currentUserId)
        {
            try
            {
                var existing = await _repository.GetWithDetailsAsync(id);
                if (existing == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found for update", id);
                    throw new KeyNotFoundException($"Project with id {id} not found");
                }

                // The caller edited a copy of the dossier: refuse the write when the dossier has changed since that
                // copy was read (another user's decision, or this user's own first click on the same button)
                if (projectDto.RowVersion is { Length: > 0 } seen && !seen.AsSpan().SequenceEqual(existing.RowVersion))
                {
                    _logger.LogWarning("Stale write refused for {UserId} on project {ProjectId}", currentUserId, id);
                    throw new Exceptions.StaleDossierException();
                }

                // Role rules, before anything is applied (audit SEC-10)
                if (existing.Dao != null)
                {
                    var marketIds = existing.Dao.Lots.Where(l => l.MarketId != null).Select(l => l.MarketId!).ToList();
                    var markets = await _context.Markets.AsNoTracking().Include(m => m.Contract).Where(m => marketIds.Contains(m.Id)).ToListAsync();
                    var role = _httpContextAccessor?.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value;
                    var violation = WorkflowWriteGuard.Violation(role, existing.Dao, markets, projectDto)
                        ?? WorkflowWriteGuard.TransitionViolation(role, existing.Dao, projectDto);
                    // a wrong bid id is a bad request, whoever sends it
                    if (projectDto.Dao != null && WorkflowWriteGuard.AwardViolation(existing.Dao, projectDto) is { } awardError)
                        throw new ArgumentException(awardError);
                    if (violation == null && role != "Admin" && WorkflowWriteGuard.PreconditionViolation(existing.Dao, existing.History.Select(h => h.Id).ToList(), projectDto) is { } unmet)
                        throw new DossierGateException("WORKFLOW_PRECONDITION", unmet, []);
                    if (violation != null)
                    {
                        _logger.LogWarning("Workflow write refused for {UserId} ({Role}) on project {ProjectId}: {Violation}", currentUserId, role, id, violation);
                        throw new WorkflowPermissionException(violation);
                    }

                    // Dossier v2: required pieces before submitting, validators' reads before moving on
                    if (_dossier != null && projectDto.Dao != null)
                        await _dossier.EnsureStageChangeAllowedAsync(id, existing.Dao.Stage, projectDto.Dao.Stage, currentUserId, role);

                    // A stage change always leaves a trace, even when the client sent no history entry with it
                    if (projectDto.Dao != null && projectDto.Dao.Stage != existing.Dao.Stage
                        && !(projectDto.History ?? []).Any(h => string.IsNullOrEmpty(h.Id) || !existing.History.Any(e => e.Id == h.Id)))
                    {
                        projectDto.History = (projectDto.History ?? []).Append(new ProjectHistoryDto
                        {
                            ProjectId = id,
                            Action = "STAGE_CHANGED",
                            Stage = projectDto.Dao.Stage,
                            Details = $"{existing.Dao.Stage} → {projectDto.Dao.Stage}",
                        }).ToList();
                    }
                }

                if (projectDto.Dao != null) sigao.api.Utilities.DaoInputRules.ValidateUpdate(projectDto.Dao);

                // Before anything is applied: author and validate the new history entries (audit R16)
                var actorRole = _httpContextAccessor?.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value;
                _historyService.AuthorNewEntries(projectDto, existing.History, currentUserId, actorRole);
                // a one-time milestone is recorded once (Admin corrects data and may)
                if (actorRole != "Admin" && WorkflowWriteGuard.DuplicateMilestone(
                        existing.History.Select(h => (h.Action, h.MarketId)),
                        (projectDto.History ?? []).Where(h => string.IsNullOrEmpty(h.Id) || !existing.History.Any(e => e.Id == h.Id))
                            .Select(h => (h.Action, h.MarketId))) is { } duplicate)
                {
                    throw new DossierGateException("WORKFLOW_PRECONDITION", duplicate, []);
                }
                var fromStage = existing.Dao?.Stage;
                EnsureSbReserveOverrideIsJustified(existing, projectDto);

                // what was pending before the change, to tell only those who now have a new step
                var before = _notifier == null ? null : await _notifier.CaptureAsync(id);
                var existingHistoryIds = existing.History.Select(h => h.Id).ToHashSet();

                // The dossier, its lots, bids, markets, remarks and history entries are written by several
                // SaveChanges calls: one transaction, so a failure half-way leaves nothing behind (a stage without
                // its history entry, a history entry for a change that was refused).
                try
                {
                    await using var transaction = await _context.Database.BeginTransactionAsync();
                    _propertiesService.UpdateProjectProperties(existing, projectDto);
                    existing.UpdatedAt = DateTime.UtcNow;
                    var added = await _historyService.UpdateProjectHistory(projectDto, existingHistoryIds);
                    // every stage change is recorded by the server as its own row, whatever entries the client sent
                    if (fromStage != null && existing.Dao != null && existing.Dao.Stage != fromStage)
                    {
                        var previous = await _context.StageTransitions.Where(t => t.ProjectId == id).MaxAsync(t => (DateTime?)t.At);
                        _context.StageTransitions.Add(StageTransitionFor(existing, fromStage, existing.Dao.Stage, added, projectDto,
                            currentUserId, actorRole, _clock.GetUtcNow().UtcDateTime, previous));
                    }
                    await _repository.UpdateAsync(existing);
                    // contractualisation over: the dossier is archived in the same transaction (document versions, step 4)
                    if (fromStage != null && existing.Dao != null && existing.Dao.Stage != fromStage
                        && !DossierPolicy.IsFrozenStage(fromStage) && DossierPolicy.IsFrozenStage(existing.Dao.Stage)
                        && _httpContextAccessor?.HttpContext?.RequestServices.GetService(typeof(IDossierArchiveService)) is IDossierArchiveService archive)
                    {
                        await archive.FreezeAsync(id, currentUserId, fromStage, existing.Dao.Stage);
                    }
                    await transaction.CommitAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    // another request saved this dossier between this one's read and its write
                    throw new Exceptions.StaleDossierException();
                }

                // after the commit: a notification never announces a change that was rolled back
                if (_notifier != null) await _notifier.NotifyAsync(id, before, currentUserId);
            }
            catch (Exception ex) when (ex is not KeyNotFoundException and not ArgumentException and not Exceptions.ReferenceConflictException and not WorkflowPermissionException and not DossierGateException and not Exceptions.StaleDossierException)
            {
                _logger.LogError(ex, "Failed to update project {ProjectId}", id);
                throw;
            }
        }

        /// <summary>Whether a DAO ("dao") or market ("market") reference is free; excludeId is the DAO's project id or the market id.</summary>
        public async Task<ReferenceCheckDto> CheckReferenceAsync(string kind, string reference, string? excludeId, string? scopeUserId)
        {
            var r = reference.Trim();
            if (kind == "market")
            {
                var taken = await _context.Set<Market>().AnyAsync(m => m.Id != excludeId && m.Reference == r);
                return new ReferenceCheckDto { Available = !taken, UsedBy = taken ? "un autre marché" : null };
            }
            var other = await _context.Set<Dao>().Where(d => d.ProjectId != excludeId && d.Reference == r)
                .Select(d => new { d.ProjectId, d.Title }).FirstOrDefaultAsync();
            if (other == null) return new ReferenceCheckDto { Available = true };
            // References are unique across directions, so availability is global, but the title of another
            // direction's DAO is not the caller's to read (security audit 2026-11-14)
            var visible = scopeUserId == null || (await _repository.GetAccessibleProjectIdsAsync(scopeUserId)).Contains(other.ProjectId);
            return new ReferenceCheckDto { Available = false, UsedBy = visible ? other.Title : "un autre dossier" };
        }

        public async Task DeleteAsync(string id)
        {
            try
            {
                var exists = await _repository.ExistsAsync(id);
                if (!exists)
                {
                    _logger.LogWarning("Project {ProjectId} not found for deletion", id);
                    throw new KeyNotFoundException($"Project with id {id} not found");
                }

                // Lots, bids and markets are Restrict-ed in the model, and history, notifications, revisions and
                // documents point at the project or its DAO without a cascading key: they are removed here, in the
                // one SaveChanges, which EF orders by dependency (bids, lots, markets, then the project).
                var project = await _context.Projects
                    .Include(p => p.Dao!).ThenInclude(d => d.Lots).ThenInclude(l => l.Bids)
                    .SingleAsync(p => p.Id == id);
                var daoId = project.Dao?.Id;
                var lots = project.Dao?.Lots.ToList() ?? [];
                var marketIds = lots.Where(l => l.MarketId != null).Select(l => l.MarketId!).Distinct().ToList();

                // withdrawn documents too (the query filter would leave them without a project), with every version's file
                var documents = await _context.Documents.IgnoreQueryFilters()
                    .Where(d => d.DocumentableId == id || (daoId != null && d.DocumentableId == daoId)).ToListAsync();
                var documentIds = documents.Select(d => d.Id).ToList();
                var versionPaths = await _context.DocumentVersions
                    .Where(v => documentIds.Contains(v.DocumentId)).Select(v => v.StoragePath).ToListAsync();

                _context.Bids.RemoveRange(lots.SelectMany(l => l.Bids));
                _context.Lots.RemoveRange(lots);
                _context.Markets.RemoveRange(await _context.Markets.Where(m => marketIds.Contains(m.Id)).ToListAsync());
                _context.Revisions.RemoveRange(await _context.Revisions.Where(r => daoId != null && r.ReviewableId == daoId).ToListAsync());
                _context.ProjectHistories.RemoveRange(await _context.ProjectHistories.Where(h => h.ProjectId == id).ToListAsync());
                _context.Notifications.RemoveRange(await _context.Notifications.Where(n => n.ProjectId == id).ToListAsync());
                _context.Documents.RemoveRange(documents);
                _context.ReviewFindings.RemoveRange(await _context.ReviewFindings.Where(f => f.ProjectId == id).ToListAsync());
                _context.DocumentReviews.RemoveRange(await _context.DocumentReviews.Where(r => r.ProjectId == id).ToListAsync());
                _context.Projects.Remove(project);
                await _context.SaveChangesAsync();

                // stored files go after the rows, best effort: a file left behind is harmless, a row without its
                // project is not
                var urls = documents.Select(d => d.Url).Concat(versionPaths)
                    .Where(u => !string.IsNullOrEmpty(u)).Distinct().ToList();
                if (urls.Count > 0)
                    await CleanupStoredFilesAsync(urls, $"delete-{id}");
            }
            catch (Exception ex) when (ex is not KeyNotFoundException)
            {
                _logger.LogError(ex, "Failed to delete project {ProjectId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByProjectMasterAsync(string projectMasterId)
        {
            try
            {
                var projects = await _repository.GetByProjectMasterAsync(projectMasterId);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get projects for ProjectMaster {ProjectMasterId}",
                    projectMasterId
                );
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByInitiatorAsync(string initiatorId)
        {
            try
            {
                var projects = await _repository.GetByInitiatorAsync(initiatorId);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get projects for Initiator {InitiatorId}",
                    initiatorId
                );
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByStageAsync(string stage)
        {
            try
            {
                var projects = await _repository.GetByStageAsync(stage);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get projects for Stage {Stage}", stage);
                throw;
            }
        }

        public async Task<ProjectDto?> GetWithDetailsAsync(string id)
        {
            try
            {
                var project = await _repository.GetWithDetailsAsync(id);
                if (project == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found with details", id);
                    return null;
                }
                return ProjectMapper.ToDto(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get project details for {ProjectId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<ProjectSummaryDto>> GetProjectsSummaryAsync(string? userId = null)
        {
            try
            {
                var rows = await _repository.GetSummaryRowsAsync(string.IsNullOrWhiteSpace(userId) ? null : userId);
                return await WithDocumentCountsAsync(rows.Select(ProjectMapper.ToProjectSummaryDto).ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve projects summary for user {UserId}", userId ?? "(all)");
                throw;
            }
        }

        // The /daos list filtered and paged on the server (perf/adr/0002). Same items, in the same order, as the
        // page's client-side filtering of the unpaged summary (rules: perf/contract/README.md).
        public async Task<ProjectSummaryPageDto> GetProjectsSummaryPageAsync(string? userId, ProjectSummaryQuery query)
        {
            var rows = await _repository.GetSummaryRowsAsync(string.IsNullOrWhiteSpace(userId) ? null : userId);
            var words = SearchText.Words(query.Search);
            var utcNow = _clock.GetUtcNow().UtcDateTime;
            var matching = rows.Where(r => MatchesSummaryQuery(r, query, words, utcNow)).ToList(); // rows come newest first
            matching = await MatchingFollowUpAsync(matching, query);
            if (SummarySort.Parse(query.Sort) is { } sort)
            {
                // "attente" needs every matching row's wait, not just the page's: the start of its longest current
                // wait (DossierHold), else its latest activity
                Dictionary<string, DateTime>? waitStart = null;
                if (sort.Key == "attente")
                {
                    // the latest activity of every dossier of the scope, kept until the next write (Services/ReadCache):
                    // read for every matching row on each page change, 0.4 s for an Admin of 5,000 dossiers
                    waitStart = _readCache == null
                        ? await _repository.GetLastActivityAsync(matching.Select(r => r.Id).ToList())
                        : new Dictionary<string, DateTime>(await _readCache.GetOrLoadAsync(
                            $"last-activity|{(string.IsNullOrWhiteSpace(userId) ? "*" : userId)}",
                            () => _repository.GetLastActivityAsync(rows.Select(r => r.Id).ToList())));
                    foreach (var (id, followUp) in await FollowUpOfRowsAsync(matching))
                    {
                        if (followUp.Holders.Count > 0) waitStart[id] = followUp.Holders.Min(h => h.Since);
                        else if (followUp.Finished) waitStart.Remove(id);
                    }
                }
                else if (sort.Key is "arrivee" or "age")
                {
                    // the recorded moves: arrival at the current stage, or the start of the treatment
                    waitStart = [];
                    foreach (var (id, followUp) in await FollowUpOfRowsAsync(matching))
                    {
                        var at = sort.Key == "arrivee" ? followUp.StageEnteredAt : followUp.StartedAt;
                        if (at is { } value && (sort.Key == "arrivee" || !followUp.Finished)) waitStart[id] = value;
                    }
                }
                matching = SummarySort.Apply(matching, query.Sort, waitStart);
            }

            IEnumerable<ProjectSummaryRow> pageRows = matching;
            if (query.PageSize is > 0)
            {
                var page = Math.Max(query.Page ?? 1, 1);
                pageRows = matching.Skip((page - 1) * query.PageSize.Value).Take(query.PageSize.Value);
            }

            var pageList = pageRows.ToList();
            var items = await WithDocumentCountsAsync(pageList.Select(ProjectMapper.ToProjectSummaryDto).ToList());
            await WithFollowUpAsync(pageList, items);
            return new ProjectSummaryPageDto { Items = items, Total = matching.Count };
        }

        // "En attente de" and "depuis" for the rows of one page (ProjectSummaryDto.WaitingOn / LastActivityAt)
        private async Task WithFollowUpAsync(List<ProjectSummaryRow> rows, List<ProjectSummaryDto> items)
        {
            var contractingDaoIds = rows.Where(r => r.DaoStage == "CONTRACTING" && r.DaoId != null).Select(r => r.DaoId!).ToList();
            var markets = contractingDaoIds.Count > 0
                ? await _repository.GetMarketsByDaoAsync(contractingDaoIds)
                : [];
            var lastActivity = await _repository.GetLastActivityAsync(rows.Select(r => r.Id).ToList());
            var followUps = await FollowUpOfRowsAsync(rows, markets);
            for (var i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                items[i].WaitingOn = [.. DaoFollowUp.RolesWaitedOn(r.DaoStage,
                    r.DaoId != null && markets.TryGetValue(r.DaoId, out var m) ? m : null)];
                items[i].LastActivityAt = lastActivity.TryGetValue(r.Id, out var at) ? at : null;
                items[i].FollowUp = followUps.GetValueOrDefault(r.Id);
            }
            var lastActions = await LastActionsAsync(rows.Select(r => r.Id).ToList());
            for (var i = 0; i < rows.Count; i++) items[i].LastAction = lastActions.GetValueOrDefault(rows[i].Id);
        }

        // The latest recorded action of each dossier (draft saves excluded), with who did it: for one page (≤ 100 ids)
        private async Task<Dictionary<string, LastActionDto>> LastActionsAsync(List<string> ids)
        {
            if (ids.Count == 0) return [];
            var rows = await _context.ProjectHistories.AsNoTracking()
                .Where(h => h.ProjectId != null && ids.Contains(h.ProjectId) && h.Action != "DAO_DRAFT_SAVED")
                .Select(h => new
                {
                    h.ProjectId, h.Action, h.ActionDate, h.Timestamp, h.ActorRole,
                    UserName = h.User != null ? h.User.FullName : null, UserRole = h.User != null ? h.User.Role : null,
                })
                .ToListAsync();
            return rows.GroupBy(h => h.ProjectId!).ToDictionary(g => g.Key, g =>
            {
                // by day, then by record time: an action date often has no time, the creation entry has one
                var last = g.OrderByDescending(h => StageTransitionRules.EventAt(h.ActionDate, h.Timestamp).Date).ThenByDescending(h => h.Timestamp).First();
                return new LastActionDto
                {
                    Action = last.Action,
                    At = StageTransitionRules.EventAt(last.ActionDate, last.Timestamp),
                    UserName = last.UserName,
                    Role = last.ActorRole ?? last.UserRole,
                };
            });
        }

        // Who holds each row's dossier and since when (DossierHoldService.ComputeForRowsAsync)
        private async Task<Dictionary<string, FollowUpDto>> FollowUpOfRowsAsync(List<ProjectSummaryRow> rows,
            Dictionary<string, List<DashboardMarketDto>>? markets = null) =>
            _holds == null ? [] : await _holds.ComputeForRowsAsync(rows, markets);

        public async Task<JourneyDto?> GetJourneyAsync(string id) => _holds == null ? null : await _holds.GetJourneyAsync(id);

        public async Task<ProjectSummaryFacetsDto> GetProjectsSummaryFacetsAsync(string? userId)
        {
            var rows = await _repository.GetSummaryRowsAsync(string.IsNullOrWhiteSpace(userId) ? null : userId);
            return new ProjectSummaryFacetsDto
            {
                DirectionIds = rows.Select(r => r.DirectionId ?? string.Empty).Distinct().ToList(),
                DivisionIds = rows.Where(r => !string.IsNullOrEmpty(r.DivisionId)).Select(r => r.DivisionId!).Distinct().ToList(),
                Stages = rows.Select(r => r.DaoStage ?? string.Empty).Distinct().ToList(),
                ProjectMasterIds = rows.Where(r => !string.IsNullOrEmpty(r.ProjectMasterId)).Select(r => r.ProjectMasterId!).Distinct().ToList(),
                Natures = DistinctValues(rows.Select(r => r.DaoNature)),
                PassationModes = DistinctValues(rows.Select(r => r.DaoPassationMode)),
                Priorities = DistinctValues(rows.Select(r => r.DaoPriority)),
                LaunchYears = [.. rows
                    .Where(r => r.DaoExpectedLaunchDate is { } d && d != default)
                    .Select(r => r.DaoExpectedLaunchDate!.Value.Year)
                    .Distinct()
                    .OrderByDescending(y => y)],
            };
        }

        // Input of the Admin dashboard's pending-actions widget (perf/adr/0002 step 2)
        public async Task<List<PendingActionProjectDto>> GetPendingActionProjectsAsync(string? userId)
        {
            var all = await _repository.GetPendingActionProjectsAsync(string.IsNullOrWhiteSpace(userId) ? null : userId);
            // At CONTRACTING the inbox's tasks come only from the markets still in contracting (web task-inbox.ts
            // contractingMarkets): a dossier whose markets all went on to execution has none. Left out before the
            // follow-up is computed: two thirds of the list on the perf data (2,999 of 4,561 dossiers).
            var projects = all.Where(p => p.Stage != "CONTRACTING" || p.Markets.Any(m => m.Stage == "CONTRACTING")).ToList();
            var followUps = await FollowUpOfAsync(projects.Select(p =>
                new HoldSubject(p.Id, p.Stage, p.Dao.EstimatedBudget, p.Dao.Revisions.Count > 0, p.Markets)));
            foreach (var project in projects)
            {
                project.FollowUp = followUps.GetValueOrDefault(project.Id);
                // The supervision inbox runs the same rules as the role inboxes: the events they read
                // (DashboardHistory.Keep), whether the DAO came back with remarks, and the markets in contracting.
                // The whole list was 11 MB for an Admin of 4,500 pending dossiers.
                project.History = DashboardHistory.Keep(project.History);
                if (project.Dao.Revisions.Count > 1) project.Dao.Revisions = project.Dao.Revisions.Take(1).ToList();
                project.Markets = project.Markets.Where(m => m.Stage == "CONTRACTING").ToList();
            }
            return projects;
        }

        // The same follow-up as the /daos list and the dossier page (DossierHoldService), so the inbox's « Attente
        // longue » and « Bloqué » are the levels shown everywhere else, in working days against the stage's thresholds
        private async Task<Dictionary<string, FollowUpDto>> FollowUpOfAsync(IEnumerable<HoldSubject> subjects) =>
            _holds == null ? [] : await _holds.ComputeAsync([.. subjects]);

        // Input of the role dashboards and the "Mes tâches" inbox (perf/adr/0002 step 4), with only the history events
        // those views read (Utilities/DashboardHistory.cs). The alert centre reads the repository's full history.
        public async Task<List<DashboardProjectDto>> GetDashboardProjectsAsync(string? userId)
        {
            var projects = await _repository.GetDashboardProjectsAsync(string.IsNullOrWhiteSpace(userId) ? null : userId);
            // computed before the history is trimmed: DossierHold reads the stored moves, not this history
            var followUps = await FollowUpOfAsync(projects.Select(p =>
                new HoldSubject(p.Id, p.Dao.Stage, p.Dao.EstimatedBudget, p.Dao.Revisions.Count > 0, p.Markets)));
            foreach (var project in projects)
            {
                project.History = DashboardHistory.Keep(project.History);
                project.FollowUp = followUps.GetValueOrDefault(project.Id);
            }
            return projects;
        }

        // Input of /reports/delais (perf/adr/0002). Only null means "every project": an empty id is a user without scope.
        public Task<List<DelayReportRowDto>> GetDelayReportRowsAsync(string? scopeUserId) =>
            _repository.GetDelayReportRowsAsync(scopeUserId);

        // The /daos filters (ProjectSummaryQuery): the search on the DAO title, reference, initiator, project title and
        // direction / division abbreviations (Utilities/SearchText rules); "all" or no value skips a filter;
        // projectMaster "none" keeps projects without a master.
        private static bool MatchesSummaryQuery(ProjectSummaryRow r, ProjectSummaryQuery q, string[] words, DateTime utcNow)
        {
            if (!SearchText.Matches(words, r.DaoTitle, r.DaoReference, r.InitiatorName, r.MasterTitle,
                    r.DirectionAbbreviation, r.DivisionAbbreviation))
            {
                return false;
            }

            if (!PageRequest.Accepts(q.DirectionId, r.DirectionId ?? string.Empty)) return false;
            if (!PageRequest.Accepts(q.DivisionId, r.DivisionId ?? string.Empty)) return false;
            if (!DaoFollowUp.AcceptsStage(q.Stage, r.DaoStage ?? string.Empty)) return false;
            if (!PageRequest.Accepts(q.Nature, r.DaoNature ?? string.Empty)) return false;
            if (!PageRequest.Accepts(q.PassationMode, r.DaoPassationMode ?? string.Empty)) return false;
            if (!PageRequest.Accepts(q.Priority, r.DaoPriority ?? string.Empty)) return false;
            if (IsSet(q.LaunchYear)
                && !(r.DaoExpectedLaunchDate is { } launch && launch != default && launch.Year.ToString(CultureInfo.InvariantCulture) == q.LaunchYear!.Trim()))
            {
                return false;
            }

            if (IsSet(q.Situation) && q.Situation!.Trim() == DaoFollowUp.SituationLate
                && !DaoFollowUp.IsLaunchLate(r.DaoStage, r.DaoExpectedLaunchDate, utcNow))
            {
                return false;
            }

            if (IsSet(q.ProjectMaster))
            {
                if (q.ProjectMaster!.Trim() == "none")
                {
                    if (!string.IsNullOrEmpty(r.ProjectMasterId)) return false;
                }
                else if (!PageRequest.Accepts(q.ProjectMaster, r.ProjectMasterId))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool IsSet(string? filter) => !PageRequest.IsAny(filter);

        private static List<string> DistinctValues(IEnumerable<string?> values) =>
            [.. values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!).Distinct().OrderBy(v => v, StringComparer.Ordinal)];

        // The follow-up filters that need more than the summary row: revisions (situation "correction") and, for the
        // contracting dossiers, their markets (waitingFor). Read only when such a filter is on, for the rows left.
        private async Task<List<ProjectSummaryRow>> MatchingFollowUpAsync(List<ProjectSummaryRow> rows, ProjectSummaryQuery q)
        {
            var situation = IsSet(q.Situation) ? q.Situation!.Trim() : null;
            if (situation == DaoFollowUp.SituationCorrection)
            {
                var returned = rows.Any(r => r.DaoStage == "ELABORATION")
                    ? await _repository.GetDaoIdsWithRevisionsAsync()
                    : [];
                rows = rows.Where(r => DaoFollowUp.IsReturnedForCorrection(r.DaoStage, r.DaoId != null && returned.Contains(r.DaoId))).ToList();
            }
            else if (situation == DaoFollowUp.SituationRework)
            {
                var reworked = (await _context.StageTransitions.AsNoTracking()
                        .Where(t => t.Kind == StageTransitionKinds.Return)
                        .GroupBy(t => t.ProjectId)
                        .Where(g => g.Count() >= DaoFollowUp.ReworkReturns)
                        .Select(g => g.Key)
                        .ToListAsync())
                    .ToHashSet();
                rows = rows.Where(r => reworked.Contains(r.Id)).ToList();
            }
            else if (situation is not null and not DaoFollowUp.SituationLate)
            {
                return []; // an unknown situation matches nothing, like an unknown stage
            }

            // who holds it now, how long, since when (DossierHold): every remaining row's follow-up
            var holder = IsSet(q.Holder) ? q.Holder!.Trim() : null;
            var wait = IsSet(q.Wait) ? q.Wait!.Trim() : null;
            if (holder != null || wait != null || q.MinDays is > 0 || q.ArrivedFrom != null || q.ArrivedTo != null)
            {
                if (wait is not (null or DossierHold.Levels.Warning or DossierHold.Levels.Critical)) return [];
                var followUps = await FollowUpOfRowsAsync(rows);
                bool Matches(ProjectSummaryRow r)
                {
                    if (!followUps.TryGetValue(r.Id, out var f) || f.Finished) return false;
                    var held = holder == null ? f.Holders : f.Holders.Where(h => h.Party == holder).ToList();
                    if (held.Count == 0) return false;
                    if (wait == DossierHold.Levels.Critical && !held.Any(h => h.Level == DossierHold.Levels.Critical)) return false;
                    if (wait == DossierHold.Levels.Warning && !held.Any(h => h.Level != DossierHold.Levels.Normal)) return false;
                    if (q.MinDays is > 0 && !held.Any(h => h.Kind != DossierHold.Kinds.Legal && h.WorkingDays >= q.MinDays)) return false;
                    if (q.ArrivedFrom is { } from && (f.StageEnteredAt is not { } a1 || a1.Date < from.Date)) return false;
                    if (q.ArrivedTo is { } to && (f.StageEnteredAt is not { } a2 || a2.Date > to.Date)) return false;
                    return true;
                }
                rows = rows.Where(Matches).ToList();
            }

            if (IsSet(q.WaitingFor))
            {
                var role = q.WaitingFor!.Trim();
                var contractingDaoIds = rows.Where(r => r.DaoStage == "CONTRACTING" && r.DaoId != null).Select(r => r.DaoId!).ToList();
                var markets = contractingDaoIds.Count > 0
                    ? await _repository.GetMarketsByDaoAsync(contractingDaoIds)
                    : [];
                rows = rows.Where(r => DaoFollowUp.RolesWaitedOn(r.DaoStage,
                        r.DaoId != null && markets.TryGetValue(r.DaoId, out var m) ? m : null).Contains(role))
                    .ToList();
            }
            return rows;
        }

        private async Task<List<ProjectSummaryDto>> WithDocumentCountsAsync(List<ProjectSummaryDto> summaryDtos)
        {
            // Get document counts for every project's DAO in one query (was one query per project)
            Dictionary<string, int> documentCounts;
            try
            {
                documentCounts = await _documentService.GetDaoDocumentCountsAsync(summaryDtos.Select(s => s.Id));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to get documents counts for {ProjectCount} projects, using default value", summaryDtos.Count);
                documentCounts = [];
            }
            foreach (var summary in summaryDtos)
            {
                summary.Dao.DocumentsCount = summary.Id != null && documentCounts.TryGetValue(summary.Id, out var count) ? count : 0;
            }
            return summaryDtos;
        }

        public async Task<IEnumerable<DirectionDaoSummaryDto>> GetDirectionDaoSummaryAsync(
            string directionId
        )
        {
            try
            {
                var projects = (await _repository.GetByDirectionAsync(directionId)).ToList();

                // Document counts for every project's DAO in one query (was one query per project)
                Dictionary<string, int> documentCounts;
                try
                {
                    documentCounts = await _documentService.GetDaoDocumentCountsAsync(projects.Select(p => p.Id));
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to get documents counts for direction {DirectionId}, using default value", directionId);
                    documentCounts = [];
                }

                return projects.Select(project =>
                {
                    var summaryDto = ProjectMapper.ToDirectionDaoSummaryDto(project);
                    summaryDto.Dao.DocumentsCount = documentCounts.TryGetValue(project.Id, out var count) ? count : 0;
                    return summaryDto;
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve direction DAO summary for direction {DirectionId}",
                    directionId
                );
                throw;
            }
        }

        public async Task<DaoDetailSummaryDto?> GetDaoDetailSummaryAsync(string id)
        {
            try
            {
                var project = await _repository.GetWithDetailsAsync(id);
                if (project == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found for DAO detail summary", id);
                    return null;
                }
                return ProjectMapper.ToDaoDetailSummaryDto(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get DAO detail summary for project {ProjectId}",
                    id
                );
                throw;
            }
        }

        public async Task<ProcessOverviewSummaryDto> GetProcessOverviewSummaryAsync(
            string directionId,
            string divisionId,
            string? scopeUserId = null
        )
        {
            try
            {
                var projects = await _repository.GetByDirectionAndDivisionAsync(
                    directionId,
                    divisionId
                );
                if (scopeUserId != null)
                {
                    var accessible = await _repository.GetAccessibleProjectIdsAsync(scopeUserId);
                    projects = projects.Where(p => accessible.Contains(p.Id)).ToList();
                }

                var stageCounts = projects
                    .GroupBy(p => p.Dao?.Stage ?? string.Empty)
                    .ToDictionary(g => g.Key, g => g.Count());

                var totalBudget = projects.Sum(p => p.Dao?.Lots.Sum(l => l.EstimatedBudget) ?? 0);

                // Calculate average processing time (simplified - you may need more complex logic)
                var completedProjects = projects.Where(p => p.Dao?.Stage == "CLOSED").ToList();
                var averageProcessingTime = completedProjects.Count != 0
                    ? completedProjects.Average(p => (p.UpdatedAt - p.CreatedAt).TotalDays)
                    : 0;

                // Calculate delayed projects (simplified - projects older than 30 days in non-final stages)
                var delayedProjects = projects.Count(p =>
                    p.Dao?.Stage != "CLOSED" && (_clock.GetUtcNow().UtcDateTime - p.CreatedAt).TotalDays > 30
                );

                return new ProcessOverviewSummaryDto
                {
                    DirectionId = directionId,
                    DivisionId = divisionId,
                    StageCounts = stageCounts,
                    TotalProjects = projects.Count(),
                    TotalBudget = totalBudget,
                    AverageProcessingTime = averageProcessingTime,
                    DelayedProjects = delayedProjects,
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get process overview summary for direction {DirectionId} and division {DivisionId}",
                    directionId,
                    divisionId
                );
                throw;
            }
        }
        // At most this many events per request (the dashboards ask for 5 to 50)
        private const int MaxRecentHistory = 200;

        public async Task<IEnumerable<ProjectHistoryDto>> GetRecentHistory(int limit = 5, string? userId = null, string? directionId = null)
        {
            limit = Math.Clamp(limit, 1, MaxRecentHistory);
            var history = await _repository.GetRecentHistoryAsync(
                limit, string.IsNullOrWhiteSpace(userId) ? null : userId, PageRequest.IsAny(directionId) ? null : directionId);
            // The DTO's ProjectName is history.Project.Dao.Title, which the history query doesn't include
            await _repository.LoadDaosAsync(history.Where(h => h.ProjectId != null).Select(h => h.ProjectId!));
            return ProjectHistoryMapper.ToDtos(history);
        }

        public async Task<int> DeleteHistoryForStage(string projectId, string stage)
        {
            return await _historyService.DeleteHistoryForStage(projectId, stage);
        }

        public async Task FixDirectionAndDivisionIdAsync()
        {
            try
            {
                var projects = await _repository.GetAllAsync();
                foreach (var project in projects)
                {
                    if (string.IsNullOrWhiteSpace(project.DirectionId))
                    {
                        project.DirectionId = project.Initiator?.Division?.DirectionId;
                    }
                    if (string.IsNullOrWhiteSpace(project.DivisionId))
                    {
                        project.DivisionId = project.Initiator?.DivisionId;
                    }
                    await _repository.UpdateAsync(project);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to fix Direction and Division IDs for projects");
                throw;
            }
        }

        /// <summary>
        /// Validates project data for creation with comprehensive error messages
        /// </summary>
        // A project that points at a master, initiator, direction or division that does not exist used to fail on
        // the foreign key and come back as a 500; it is a bad request.
        private async Task EnsureReferencedRowsExistAsync(Project project)
        {
            var errors = new List<string>();
            if (!string.IsNullOrWhiteSpace(project.ProjectMasterId) && !await _context.ProjectMasters.AnyAsync(m => m.Id == project.ProjectMasterId))
                errors.Add($"Project master '{project.ProjectMasterId}' does not exist");
            if (!string.IsNullOrWhiteSpace(project.InitiatorId) && !await _context.Users.AnyAsync(u => u.Id == project.InitiatorId))
                errors.Add($"Initiator '{project.InitiatorId}' does not exist");
            if (!string.IsNullOrWhiteSpace(project.DirectionId) && !await _context.Directions.AnyAsync(d => d.Id == project.DirectionId))
                errors.Add($"Direction '{project.DirectionId}' does not exist");
            if (!string.IsNullOrWhiteSpace(project.DivisionId) && !await _context.Divisions.AnyAsync(d => d.Id == project.DivisionId))
                errors.Add($"Division '{project.DivisionId}' does not exist");
            if (errors.Count > 0)
                throw new ArgumentException($"Project validation failed: {string.Join("; ", errors)}");
        }

        private void ValidateProjectForCreation(Project project)
        {
            var validationErrors = new List<string>();

            if (project.Dao != null && string.IsNullOrWhiteSpace(project.Dao.Title))
            {
                validationErrors.Add("Project title (Dao.Title) is required and cannot be empty");
            }
            else if (project.Dao != null && project.Dao.Title.Length > 200) // Assuming max length
            {
                validationErrors.Add("Project title cannot exceed 200 characters");
            }

            if (string.IsNullOrWhiteSpace(project.ProjectMasterId))
            {
                validationErrors.Add("Project Master ID is required");
            }

            if (string.IsNullOrWhiteSpace(project.InitiatorId))
            {
                validationErrors.Add("Initiator ID is required");
            }

            if (project.Dao == null)
            {
                validationErrors.Add("Project must have a DAO (Dossier d'Appel d'Offres)");
            }

            if (validationErrors.Count > 0)
            {
                var errorMessage = $"Project validation failed: {string.Join("; ", validationErrors)}";
                _logger.LogWarning("Project validation failed for {ProjectTitle}: {ValidationErrors}", project.Dao?.Title, string.Join(", ", validationErrors));
                throw new ArgumentException(errorMessage);
            }
        }

        /// <summary>
        /// Processes documents for a project with comprehensive error handling
        /// </summary>
        private async Task<IEnumerable<Document>> ProcessDocumentsForProject(
            Project project,
            IEnumerable<CreateDocumentRequest> documentRequests,
            List<string> storedFilePaths,
            string transactionId)
        {
            var processedDocuments = new List<Document>();
            var currentUser = _httpContextAccessor?.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "system";

            foreach (var (request, index) in documentRequests.Select((req, idx) => (req, idx)))
            {
                try
                {
                    _logger.LogDebug("Processing document {DocumentIndex}: {DocumentName} for project {ProjectId}",
                        index, request.Name, project.Id);

                    // Validate document request
                    ValidateDocumentRequest(request, index);

                    // Update document request to reference the created project's DAO and set UploadedBy
                    var updatedRequest = new CreateDocumentRequest
                    {
                        Name = request.Name,
                        Url = request.Url,
                        Size = request.Size,
                        Category = request.Category,
                        Type = request.Type,
                        DaoId = project.Id, // Use project ID as the DAO reference
                        UploadedBy = currentUser // Set the user who uploaded the document
                    };

                    // Track file path for potential cleanup
                    if (!string.IsNullOrEmpty(request.Url))
                    {
                        storedFilePaths.Add(request.Url);
                    }

                    var document = await _documentService.CreateDocumentAsync(updatedRequest);
                    processedDocuments.Add(document);

                    _logger.LogDebug("Successfully processed document {DocumentIndex}: {DocumentId} for project {ProjectId}",
                        index, document.Id, project.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process document {DocumentIndex}: {DocumentName} for project {ProjectId} in transaction {TransactionId}",
                        index, request.Name, project.Id, transactionId);
                    throw new InvalidOperationException($"Failed to process document '{request.Name}' (index {index}): {ex.Message}", ex);
                }
            }

            return processedDocuments;
        }

        /// <summary>
        /// Validates a document request with detailed error reporting
        /// </summary>
        private static void ValidateDocumentRequest(CreateDocumentRequest request, int index)
        {
            var validationErrors = new List<string>();

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                validationErrors.Add("Document name is required");
            }
            else if (request.Name.Length > 255) // Assuming max length
            {
                validationErrors.Add("Document name cannot exceed 255 characters");
            }

            if (request.Size <= 0)
            {
                validationErrors.Add("Document size must be greater than zero");
            }

            if (string.IsNullOrWhiteSpace(request.Type))
            {
                validationErrors.Add("Document type (MIME type) is required");
            }

            if (!Enum.IsDefined(request.Category))
            {
                validationErrors.Add($"Invalid document category: {request.Category}");
            }

            if (validationErrors.Count > 0)
            {
                var errorMessage = $"Document validation failed at index {index}: {string.Join("; ", validationErrors)}";
                throw new ArgumentException(errorMessage);
            }
        }

        /// <summary>
        /// Creates a project with file uploads, handling actual file storage
        /// </summary>
        public async Task<ProjectDto> CreateWithDocumentsAsync(Project project, IFormFileCollection files, string[]? documentCategories = null)
        {
            var transactionId = Guid.NewGuid().ToString("N")[..8];
            var storedFilePaths = new List<string>();

            _logger.LogInformation("Starting project creation with file uploads. Transaction ID: {TransactionId}, Project: {ProjectTitle}, Files: {FileCount}",
                transactionId, project.Dao?.Title, files?.Count ?? 0);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Comprehensive business logic validation
                ValidateProjectForCreation(project);
                // the JSON of this request is parsed by hand: the DTO attributes never ran on it, and it may have no DAO
                var dao = project.Dao ?? throw new ArgumentException("Project title (Dao.Title) is required and cannot be empty");
                sigao.api.Utilities.DaoInputRules.NormalizeAndValidateNew(dao);
                await EnsureReferencedRowsExistAsync(project);

                // Create the project first
                TrackCreation(project);
                var createdProject = await _repository.AddAsync(project);
                _logger.LogInformation("Created project {ProjectId} with DAO in transaction {TransactionId}",
                    createdProject.Id, transactionId);

                // Process file uploads if any
                if (files != null && files.Count > 0)
                {
                    var documentRequests = await ProcessFileUploadsAsync(files, documentCategories, createdProject.Id, storedFilePaths, transactionId);
                    var processedDocuments = await ProcessDocumentsForProject(createdProject, documentRequests, storedFilePaths, transactionId);
                    _logger.LogInformation("Processed {DocumentCount} file uploads for project {ProjectId} in transaction {TransactionId}",
                        processedDocuments.Count(), createdProject.Id, transactionId);
                }

                // Commit the transaction
                await transaction.CommitAsync();
                _logger.LogInformation("Successfully committed transaction {TransactionId} for project {ProjectId}", transactionId, createdProject.Id);

                // Return the project with documents included
                var projectWithDetails = await _repository.GetWithDetailsAsync(createdProject.Id);
                if (projectWithDetails == null)
                {
                    _logger.LogError("Failed to retrieve created project {ProjectId} after successful creation", createdProject.Id);
                    throw new InvalidOperationException($"Failed to retrieve created project {createdProject.Id}");
                }

                return ProjectMapper.ToDto(projectWithDetails);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transaction {TransactionId} failed for project {ProjectTitle}, initiating rollback", transactionId, project.Dao?.Title);

                try
                {
                    // Rollback database transaction
                    await transaction.RollbackAsync();
                    _logger.LogInformation("Database transaction {TransactionId} rolled back successfully", transactionId);

                    // Clean up any stored files
                    if (storedFilePaths.Count > 0)
                    {
                        await CleanupStoredFilesAsync(storedFilePaths, transactionId);
                    }
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogError(rollbackEx, "Error during rollback of transaction {TransactionId}", transactionId);
                }

                // A validation failure is the caller's to fix: pass it on as it is (the controller answers 400 with
                // its message) instead of hiding it behind the transaction id.
                if (ex is ArgumentException)
                    throw;

                // Re-throw with enhanced error information. The reason is added for exceptions the service raised
                // itself; anything else (database, IO) is not echoed to the client.
                var reason = ex is InvalidOperationException ? $" {ex.Message}" : string.Empty;
                throw new InvalidOperationException($"Failed to create project with file uploads.{reason} Transaction {transactionId} was rolled back.", ex);
            }
        }

        /// <summary>
        /// Processes file uploads and returns document requests with stored file information
        /// </summary>
        private async Task<List<CreateDocumentRequest>> ProcessFileUploadsAsync(
            IFormFileCollection files,
            string[]? documentCategories,
            string projectId,
            List<string> storedFilePaths,
            string transactionId)
        {
            var documentRequests = new List<CreateDocumentRequest>();

            for (int i = 0; i < files.Count; i++)
            {
                var file = files[i];

                try
                {
                    _logger.LogDebug("Processing file upload {FileIndex}: {FileName} for project {ProjectId}",
                        i, file.FileName, projectId);

                    // Validate file before storage
                    if (file == null || file.Length == 0)
                    {
                        throw new ArgumentException($"File at index {i} is empty or null");
                    }

                    // Store the file using FileStorageService
                    var storageResult = await _fileStorageService.StoreFileAsync(file, projectId);

                    if (!storageResult.Success)
                    {
                        throw new InvalidOperationException($"Failed to store file '{file.FileName}': {storageResult.ErrorMessage}");
                    }

                    // Track stored file path for potential cleanup
                    storedFilePaths.Add(storageResult.FilePath!);

                    // Generate accessible URL for the stored file
                    var fileUrl = GenerateFileUrl(storageResult.FilePath!, storageResult.FileName!);

                    // Get category from parallel array or default to "Autre"
                    var categoryString = documentCategories != null && i < documentCategories.Length
                        ? documentCategories[i]
                        : "Autre";

                    if (!DocumentCategoryValidator.TryParseCategory(categoryString, out var category))
                    {
                        _logger.LogWarning("Invalid document category: {Category} at index {Index}, defaulting to Autre", categoryString, i);
                        category = DocumentCategory.Autre;
                    }

                    // Create document request with stored file information
                    var documentRequest = new CreateDocumentRequest
                    {
                        Name = file.FileName,
                        Url = fileUrl,
                        Size = file.Length,
                        Category = category,
                        Type = _fileStorageService.AcceptedMimeType(file.FileName, file.ContentType) ?? file.ContentType,
                        DaoId = projectId // Use project ID as the DAO reference
                        // Note: UploadedBy will be set in ProcessDocumentsForProject method
                    };

                    documentRequests.Add(documentRequest);

                    _logger.LogDebug("Successfully processed file upload {FileIndex}: {FileName} -> {FilePath} for project {ProjectId}",
                        i, file.FileName, storageResult.FilePath, projectId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process file upload {FileIndex}: {FileName} for project {ProjectId} in transaction {TransactionId}",
                        i, file.FileName, projectId, transactionId);
                    throw new InvalidOperationException($"Failed to process file '{file.FileName}' (index {i}): {ex.Message}", ex);
                }
            }

            return documentRequests;
        }

        /// <summary>
        /// Generates a publicly accessible URL for a stored file
        /// </summary>
        private string GenerateFileUrl(string filePath, string fileName)
        {
            try
            {
                // Normalize the file path to use forward slashes
                var normalizedFilePath = filePath.Replace('\\', '/');

                // Get the current directory and normalize it
                var currentDirectory = Directory.GetCurrentDirectory().Replace('\\', '/');

                // Remove the current directory prefix if present to get relative path
                string relativePath;
                if (normalizedFilePath.StartsWith(currentDirectory, StringComparison.OrdinalIgnoreCase))
                {
                    relativePath = normalizedFilePath[currentDirectory.Length..].TrimStart('/');
                }
                else
                {
                    // If the path doesn't start with current directory, assume it's already relative
                    relativePath = normalizedFilePath.TrimStart('/');
                }

                // The static file serving is configured to serve files from "uploads/documents" at "/uploads/documents"
                // If the relative path already contains the full path including "uploads/documents", use it directly
                // Otherwise, we need to construct the proper path for the static file endpoint
                string fileUrl;
                if (relativePath.StartsWith("uploads/documents/", StringComparison.OrdinalIgnoreCase))
                {
                    // Path already includes uploads/documents, use the relative path after removing it
                    var pathAfterUploads = relativePath["uploads/documents/".Length..];
                    fileUrl = $"/uploads/documents/{pathAfterUploads}";
                }
                else
                {
                    // Path doesn't include uploads/documents, assume it's just the file path within the uploads directory
                    fileUrl = $"/uploads/documents/{relativePath}";
                }

                _logger.LogDebug("Generated file URL: {FilePath} -> {FileUrl}", filePath, fileUrl);
                return fileUrl;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating file URL for path: {FilePath}", filePath);
                // Fallback to a basic URL structure using just the filename
                return $"/uploads/documents/{fileName}";
            }
        }

        /// <summary>
        /// Cleans up stored files during rollback using FileStorageService
        /// </summary>
        private async Task CleanupStoredFilesAsync(List<string> filePaths, string transactionId)
        {
            _logger.LogInformation("Cleaning up {FileCount} stored files for transaction {TransactionId}", filePaths.Count, transactionId);

            var cleanupTasks = filePaths.Select(async filePath =>
            {
                try
                {
                    var deleted = await _fileStorageService.DeleteFileAsync(filePath);
                    if (deleted)
                    {
                        _logger.LogInformation("Successfully deleted file during rollback: {FilePath}", filePath);
                    }
                    else
                    {
                        _logger.LogWarning("File not found for deletion during rollback: {FilePath}", filePath);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to delete file during rollback: {FilePath}", filePath);
                }
            });

            await Task.WhenAll(cleanupTasks);
        }
    }
}
