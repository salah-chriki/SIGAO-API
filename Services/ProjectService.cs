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
        private readonly IBidService _bidService;
        private readonly IDocumentService _documentService;
        private readonly IDocumentManagementService _documentManagementService;
        private readonly IFileStorageService _fileStorageService;
        private readonly AppDbContext _context;
        private readonly ILogger<ProjectService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IDossierService? _dossier;

        public ProjectService(
            IProjectRepository repository,
            IProjectPropertiesService propertiesService,
            IProjectHistoryService historyService,
            IBidService bidService,
            IDocumentService documentService,
            IDocumentManagementService documentManagementService,
            IFileStorageService fileStorageService,
            AppDbContext context,
            ILogger<ProjectService> logger,
            IHttpContextAccessor httpContextAccessor,
            IDossierService? dossier = null
        )
        {
            _repository = repository;
            _propertiesService = propertiesService;
            _historyService = historyService;
            _bidService = bidService;
            _documentService = documentService;
            _documentManagementService = documentManagementService;
            _fileStorageService = fileStorageService;
            _context = context;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            _dossier = dossier;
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
                    : new List<Revision>();

                return ProjectMapper.ToDto(p, revisions);
            });
        }

        // One project exactly as GET /projects returns it to this user (userId null = Admin), or null when it doesn't
        // exist or is out of the user's scope (perf/adr/0002 step 3)
        public async Task<ProjectDto?> GetInListScopeAsync(string id, string? userId)
        {
            var project = await _repository.GetInListScopeAsync(id, userId);
            return project == null ? null : (await ToDtosWithRevisionsAsync(new List<Project> { project })).Single();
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

                var projectsForUser = await _repository.GetByUserAccessAsync(userId);
                return projectsForUser.Select(p => new ProjectKpiDto
                {
                    Id = p.Id,
                    DirectionId = p.ProjectMaster != null && p.ProjectMaster.Division != null ? p.ProjectMaster.Division.DirectionId : null,
                    Stage = p.Dao.Stage,
                    EstimatedBudget = p.Dao.Lots.Sum(l => l.EstimatedBudget),
                    RevisionsCount = 0 // TODO: Query revisions by ReviewableId
                });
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
                    : new List<Revision>();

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

                var created = await _repository.AddAsync(project);
                return ProjectMapper.ToDto(created);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create project {ProjectTitle}", project.Dao.Title);
                throw;
            }
        }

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
                .Where(h => h.Action.StartsWith("DAO_ESTIMATION_VALIDATED_SB") || h.Action.StartsWith("DAO_ESTIMATION_REJECTED_SB"))
                .OrderByDescending(h => h.Timestamp)
                .FirstOrDefault();
            if (latestSbVerdict == null || !latestSbVerdict.Action.StartsWith("DAO_ESTIMATION_REJECTED_SB")) return;

            var justified = projectDto.History?.Any(h =>
                h.Action.StartsWith("TENDER_PUBLISHED_OVER_SB_RESERVE")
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

                // Role rules, before anything is applied (audit SEC-10)
                if (existing.Dao != null)
                {
                    var marketIds = existing.Dao.Lots.Where(l => l.MarketId != null).Select(l => l.MarketId!).ToList();
                    var markets = await _context.Markets.AsNoTracking().Include(m => m.Contract).Where(m => marketIds.Contains(m.Id)).ToListAsync();
                    var role = _httpContextAccessor?.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value;
                    var violation = WorkflowWriteGuard.Violation(role, existing.Dao, markets, projectDto);
                    if (violation != null)
                    {
                        _logger.LogWarning("Workflow write refused for {UserId} ({Role}) on project {ProjectId}: {Violation}", currentUserId, role, id, violation);
                        throw new WorkflowPermissionException(violation);
                    }

                    // Dossier v2: required pieces before submitting, validators' reads before moving on
                    if (_dossier != null)
                        await _dossier.EnsureStageChangeAllowedAsync(id, existing.Dao.Stage, projectDto.Dao.Stage, currentUserId, role);

                    // A stage change always leaves a trace, even when the client sent no history entry with it
                    if (projectDto.Dao.Stage != existing.Dao.Stage
                        && !(projectDto.History ?? Enumerable.Empty<ProjectHistoryDto>()).Any(h => string.IsNullOrEmpty(h.Id) || !existing.History.Any(e => e.Id == h.Id)))
                        projectDto.History = (projectDto.History ?? Enumerable.Empty<ProjectHistoryDto>()).Append(new ProjectHistoryDto
                        {
                            ProjectId = id,
                            Action = "STAGE_CHANGED",
                            Stage = projectDto.Dao.Stage,
                            Details = $"{existing.Dao.Stage} → {projectDto.Dao.Stage}",
                        }).ToList();
                }

                if (projectDto.Dao != null) sigao.api.Utilities.DaoInputRules.ValidateUpdate(projectDto.Dao);

                // Before anything is applied: author and validate the new history entries (audit R16)
                _historyService.AuthorNewEntries(projectDto, existing.History, currentUserId);
                EnsureSbReserveOverrideIsJustified(existing, projectDto);

                _propertiesService.UpdateProjectProperties(existing, projectDto);
                await _historyService.UpdateProjectHistory(projectDto);
                await _repository.UpdateAsync(existing);
            }
            catch (Exception ex) when (ex is not KeyNotFoundException and not ArgumentException and not Exceptions.ReferenceConflictException and not WorkflowPermissionException and not DossierGateException)
            {
                _logger.LogError(ex, "Failed to update project {ProjectId}", id);
                throw;
            }
        }

        /// <summary>Whether a DAO ("dao") or market ("market") reference is free; excludeId is the DAO's project id or the market id.</summary>
        public async Task<ReferenceCheckDto> CheckReferenceAsync(string kind, string reference, string? excludeId)
        {
            var r = reference.Trim();
            if (kind == "market")
            {
                var taken = await _context.Set<Market>().AnyAsync(m => m.Id != excludeId && m.Reference == r);
                return new ReferenceCheckDto { Available = !taken, UsedBy = taken ? "un autre marché" : null };
            }
            var other = await _context.Set<Dao>().Where(d => d.ProjectId != excludeId && d.Reference == r).Select(d => d.Title).FirstOrDefaultAsync();
            return new ReferenceCheckDto { Available = other == null, UsedBy = other };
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
                var lots = project.Dao?.Lots.ToList() ?? new List<Lot>();
                var marketIds = lots.Where(l => l.MarketId != null).Select(l => l.MarketId!).Distinct().ToList();

                var documents = await _context.Documents
                    .Where(d => d.DocumentableId == id || (daoId != null && d.DocumentableId == daoId)).ToListAsync();

                _context.Bids.RemoveRange(lots.SelectMany(l => l.Bids));
                _context.Lots.RemoveRange(lots);
                _context.Markets.RemoveRange(await _context.Markets.Where(m => marketIds.Contains(m.Id)).ToListAsync());
                _context.Revisions.RemoveRange(await _context.Revisions.Where(r => daoId != null && r.ReviewableId == daoId).ToListAsync());
                _context.ProjectHistories.RemoveRange(await _context.ProjectHistories.Where(h => h.ProjectId == id).ToListAsync());
                _context.Notifications.RemoveRange(await _context.Notifications.Where(n => n.ProjectId == id).ToListAsync());
                _context.Documents.RemoveRange(documents);
                _context.Projects.Remove(project);
                await _context.SaveChangesAsync();

                // stored files go after the rows, best effort: a file left behind is harmless, a row without its
                // project is not
                var urls = documents.Where(d => !string.IsNullOrEmpty(d.Url)).Select(d => d.Url).ToList();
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
                _logger.LogError(ex, userId == null
                    ? "Failed to retrieve projects summary"
                    : "Failed to retrieve projects summary for user {UserId}", userId);
                throw;
            }
        }

        // The /daos list filtered and paged on the server (perf/adr/0002). Same items, in the same order, as the
        // page's client-side filtering of the unpaged summary (rules: perf/contract/README.md).
        public async Task<ProjectSummaryPageDto> GetProjectsSummaryPageAsync(string? userId, ProjectSummaryQuery query)
        {
            var rows = await _repository.GetSummaryRowsAsync(string.IsNullOrWhiteSpace(userId) ? null : userId);
            var words = SearchText.Words(query.Search);
            var matching = rows.Where(r => MatchesSummaryQuery(r, query, words)).ToList(); // rows come newest first
            matching = await MatchingFollowUpAsync(matching, query);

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
                : new Dictionary<string, List<DashboardMarketDto>>();
            var lastActivity = await _repository.GetLastActivityAsync(rows.Select(r => r.Id).ToList());
            for (var i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                items[i].WaitingOn = DaoFollowUp.RolesWaitedOn(r.DaoStage,
                    r.DaoId != null && markets.TryGetValue(r.DaoId, out var m) ? m : null).ToList();
                items[i].LastActivityAt = lastActivity.TryGetValue(r.Id, out var at) ? at : null;
            }
        }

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
                LaunchYears = rows
                    .Where(r => r.DaoExpectedLaunchDate is { } d && d != default)
                    .Select(r => r.DaoExpectedLaunchDate!.Value.Year)
                    .Distinct()
                    .OrderByDescending(y => y)
                    .ToList(),
            };
        }

        // Input of the Admin dashboard's pending-actions widget (perf/adr/0002 step 2)
        public Task<List<PendingActionProjectDto>> GetPendingActionProjectsAsync(string? userId) =>
            _repository.GetPendingActionProjectsAsync(string.IsNullOrWhiteSpace(userId) ? null : userId);

        // Input of the role dashboards and the "Mes tâches" inbox (perf/adr/0002 step 4)
        public Task<List<DashboardProjectDto>> GetDashboardProjectsAsync(string? userId) =>
            _repository.GetDashboardProjectsAsync(string.IsNullOrWhiteSpace(userId) ? null : userId);

        // The /daos filters (ProjectSummaryQuery): the search on the DAO title, reference, initiator, project title and
        // direction / division abbreviations (Utilities/SearchText rules); "all" or no value skips a filter;
        // projectMaster "none" keeps projects without a master.
        private static bool MatchesSummaryQuery(ProjectSummaryRow r, ProjectSummaryQuery q, string[] words)
        {
            if (!SearchText.Matches(words, r.DaoTitle, r.DaoReference, r.InitiatorName, r.MasterTitle,
                    r.DirectionAbbreviation, r.DivisionAbbreviation))
                return false;
            if (!PageRequest.Accepts(q.DirectionId, r.DirectionId ?? string.Empty)) return false;
            if (!PageRequest.Accepts(q.DivisionId, r.DivisionId ?? string.Empty)) return false;
            if (!DaoFollowUp.AcceptsStage(q.Stage, r.DaoStage ?? string.Empty)) return false;
            if (!PageRequest.Accepts(q.Nature, r.DaoNature ?? string.Empty)) return false;
            if (!PageRequest.Accepts(q.PassationMode, r.DaoPassationMode ?? string.Empty)) return false;
            if (!PageRequest.Accepts(q.Priority, r.DaoPriority ?? string.Empty)) return false;
            if (IsSet(q.LaunchYear)
                && !(r.DaoExpectedLaunchDate is { } launch && launch != default && launch.Year.ToString() == q.LaunchYear!.Trim()))
                return false;
            if (IsSet(q.Situation) && q.Situation!.Trim() == DaoFollowUp.SituationLate
                && !DaoFollowUp.IsLaunchLate(r.DaoStage, r.DaoExpectedLaunchDate, DateTime.UtcNow))
                return false;
            if (IsSet(q.ProjectMaster))
            {
                if (q.ProjectMaster!.Trim() == "none")
                {
                    if (!string.IsNullOrEmpty(r.ProjectMasterId)) return false;
                }
                else if (!PageRequest.Accepts(q.ProjectMaster, r.ProjectMasterId)) return false;
            }
            return true;
        }

        private static bool IsSet(string? filter) => !PageRequest.IsAny(filter);

        private static List<string> DistinctValues(IEnumerable<string?> values) =>
            values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!).Distinct().OrderBy(v => v, StringComparer.Ordinal).ToList();

        // The follow-up filters that need more than the summary row: revisions (situation "correction") and, for the
        // contracting dossiers, their markets (waitingFor). Read only when such a filter is on, for the rows left.
        private async Task<List<ProjectSummaryRow>> MatchingFollowUpAsync(List<ProjectSummaryRow> rows, ProjectSummaryQuery q)
        {
            var situation = IsSet(q.Situation) ? q.Situation!.Trim() : null;
            if (situation == DaoFollowUp.SituationCorrection)
            {
                var returned = rows.Any(r => r.DaoStage == "ELABORATION")
                    ? await _repository.GetDaoIdsWithRevisionsAsync()
                    : new HashSet<string>();
                rows = rows.Where(r => DaoFollowUp.IsReturnedForCorrection(r.DaoStage, r.DaoId != null && returned.Contains(r.DaoId))).ToList();
            }
            else if (situation != null && situation != DaoFollowUp.SituationLate)
            {
                return new List<ProjectSummaryRow>(); // an unknown situation matches nothing, like an unknown stage
            }

            if (IsSet(q.WaitingFor))
            {
                var role = q.WaitingFor!.Trim();
                var contractingDaoIds = rows.Where(r => r.DaoStage == "CONTRACTING" && r.DaoId != null).Select(r => r.DaoId!).ToList();
                var markets = contractingDaoIds.Count > 0
                    ? await _repository.GetMarketsByDaoAsync(contractingDaoIds)
                    : new Dictionary<string, List<DashboardMarketDto>>();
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
                documentCounts = new Dictionary<string, int>();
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
                    documentCounts = new Dictionary<string, int>();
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
                    .GroupBy(p => p.Dao.Stage)
                    .ToDictionary(g => g.Key, g => g.Count());

                var totalBudget = projects.Sum(p => p.Dao.Lots.Sum(l => l.EstimatedBudget));

                // Calculate average processing time (simplified - you may need more complex logic)
                var completedProjects = projects.Where(p => p.Dao.Stage == "CLOSED").ToList();
                var averageProcessingTime = completedProjects.Any()
                    ? completedProjects.Average(p => (p.UpdatedAt - p.CreatedAt).TotalDays)
                    : 0;

                // Calculate delayed projects (simplified - projects older than 30 days in non-final stages)
                var delayedProjects = projects.Count(p =>
                    p.Dao.Stage != "CLOSED" && (DateTime.UtcNow - p.CreatedAt).TotalDays > 30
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
                _logger.LogWarning("Project validation failed for {ProjectTitle}: {ValidationErrors}", project.Dao.Title, string.Join(", ", validationErrors));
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
        private void ValidateDocumentRequest(CreateDocumentRequest request, int index)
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

            if (!Enum.IsDefined(typeof(DocumentCategory), request.Category))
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
                transactionId, project.Dao.Title, files?.Count ?? 0);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Comprehensive business logic validation
                ValidateProjectForCreation(project);
                // the JSON of this request is parsed by hand: the DTO attributes never ran on it
                sigao.api.Utilities.DaoInputRules.NormalizeAndValidateNew(project.Dao);
                await EnsureReferencedRowsExistAsync(project);

                // Create the project first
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
                _logger.LogError(ex, "Transaction {TransactionId} failed for project {ProjectTitle}, initiating rollback", transactionId, project.Dao.Title);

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
                    relativePath = normalizedFilePath.Substring(currentDirectory.Length).TrimStart('/');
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
                    var pathAfterUploads = relativePath.Substring("uploads/documents/".Length);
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
        /// Updates documents associated with a project
        /// This method handles document-related updates during project updates,
        /// including metadata synchronization and conditional updates
        /// </summary>
        /// <param name="projectId">The project ID</param>
        /// <param name="projectDto">The project DTO containing potential document updates</param>
        private async Task UpdateDocumentsAsync(string projectId, ProjectDto projectDto)
        {
            try
            {
                _logger.LogInformation("Updating documents for project {ProjectId}", projectId);

                // Get current documents associated with the project
                var daoDocuments = await _documentService.GetDaoDocumentsAsync(projectId);
                var projectDocuments = await _documentService.GetProjectDocumentsAsync(projectId);

                var allDocuments = daoDocuments.Concat(projectDocuments).ToList();
                var totalDocuments = allDocuments.Count;

                _logger.LogInformation("Found {TotalDocuments} documents for project {ProjectId} (DAO: {DaoCount}, Project: {ProjectCount})",
                    totalDocuments, projectId, daoDocuments.Count(), projectDocuments.Count());

                if (totalDocuments == 0)
                {
                    _logger.LogInformation("No documents found for project {ProjectId}, skipping document updates", projectId);
                    return;
                }

                // Example document update operations based on project changes
                var documentsUpdated = 0;

                // 1. Update document categories based on project stage changes
                if (await ShouldUpdateDocumentCategoriesForStage(projectDto.Dao.Stage))
                {
                    documentsUpdated += await UpdateDocumentCategoriesForStage(allDocuments, projectDto.Dao.Stage, projectId);
                }

                // 2. Sync document metadata with project information
                documentsUpdated += await SynchronizeDocumentMetadata(allDocuments, projectDto, projectId);

                // 3. Update document paths if needed (following memory specifications)
                documentsUpdated += await UpdateDocumentPaths(allDocuments, projectId);

                // 4. Log summary of document updates
                if (documentsUpdated > 0)
                {
                    _logger.LogInformation("Successfully updated {UpdatedCount} documents for project {ProjectId}",
                        documentsUpdated, projectId);
                }
                else
                {
                    _logger.LogInformation("No document updates required for project {ProjectId}", projectId);
                }

                _logger.LogInformation("Successfully processed document updates for project {ProjectId}", projectId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update documents for project {ProjectId}", projectId);
                // Don't throw here to avoid breaking the entire project update
                // Document updates are considered non-critical for project property updates
            }
        }

        /// <summary>
        /// Determines if document categories should be updated based on project stage
        /// </summary>
        private Task<bool> ShouldUpdateDocumentCategoriesForStage(string stage)
        {
            // Business logic to determine if stage changes require document category updates
            var stagesRequiringDocumentUpdates = new[] { "DAO", "Evaluation", "Contract", "Execution" };
            return Task.FromResult(stagesRequiringDocumentUpdates.Contains(stage, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Updates document categories based on project stage
        /// </summary>
        private async Task<int> UpdateDocumentCategoriesForStage(List<Document> documents, string stage, string projectId)
        {
            var updatedCount = 0;

            try
            {
                _logger.LogDebug("Updating document categories for project {ProjectId} stage {Stage}", projectId, stage);

                foreach (var document in documents)
                {
                    // Example: Update document category based on stage
                    // Note: Category update logic disabled after category rename
                    DocumentCategory? newCategory = null; // stage.ToLowerInvariant() switch
                    // {
                    //     "dao" when document.Category == DocumentCategory.Cps => DocumentCategory.AvisDeLAppelDOffre,
                    //     "evaluation" when document.Category == DocumentCategory.Cps => DocumentCategory.NoteDePresentation,
                    //     "contract" when document.Category == DocumentCategory.Cps => DocumentCategory.Marche,
                    //     _ => null
                    // };

                    if (newCategory.HasValue && newCategory.Value != document.Category)
                    {
                        var updateRequest = new UpdateDocumentRequest
                        {
                            Category = newCategory.Value
                        };

                        // For now, we'll use a system user ID - in a real scenario, this should be the actual user
                        var systemUserId = "system";

                        try
                        {
                            await _documentManagementService.UpdateDocumentMetadataAsync(document.Id, updateRequest, systemUserId);
                            updatedCount++;
                            _logger.LogDebug("Updated document {DocumentId} category to {NewCategory}", document.Id, newCategory.Value);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to update category for document {DocumentId}", document.Id);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating document categories for project {ProjectId}", projectId);
            }

            return updatedCount;
        }

        /// <summary>
        /// Synchronizes document metadata with project information
        /// </summary>
        private async Task<int> SynchronizeDocumentMetadata(List<Document> documents, ProjectDto projectDto, string projectId)
        {
            var updatedCount = 0;

            try
            {
                _logger.LogDebug("Synchronizing document metadata for project {ProjectId}", projectId);

                foreach (var document in documents)
                {
                    // Example: Update document descriptions to include project name
                    var expectedDescription = $"Document for project: {projectDto.Name}";

                    if (string.IsNullOrEmpty(document.Description) ||
                        !document.Description.Contains(projectDto.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        var updateRequest = new UpdateDocumentRequest
                        {
                            Description = expectedDescription
                        };

                        var systemUserId = "system";

                        try
                        {
                            await _documentManagementService.UpdateDocumentMetadataAsync(document.Id, updateRequest, systemUserId);
                            updatedCount++;
                            _logger.LogDebug("Updated document {DocumentId} description", document.Id);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to update description for document {DocumentId}", document.Id);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error synchronizing document metadata for project {ProjectId}", projectId);
            }

            return updatedCount;
        }

        /// <summary>
        /// Updates document paths to ensure consistency with standardized '/uploads/documents' path
        /// Following memory specification for document path standardization
        /// </summary>
        private async Task<int> UpdateDocumentPaths(List<Document> documents, string projectId)
        {
            var updatedCount = 0;

            try
            {
                _logger.LogDebug("Checking document paths for project {ProjectId}", projectId);

                foreach (var document in documents)
                {
                    // Check if document URL needs to be updated to follow standardized path
                    if (!string.IsNullOrEmpty(document.Url) && !document.Url.Contains("/uploads/documents/"))
                    {
                        // Extract filename and reconstruct URL with standardized path
                        var fileName = Path.GetFileName(document.Url);
                        var standardizedUrl = $"/uploads/documents/{fileName}";

                        if (document.Url != standardizedUrl)
                        {
                            try
                            {
                                // Update the document URL directly through DocumentService
                                var updatedDocument = await _documentService.UpdateDocumentAsync(
                                    document.Id,
                                    document.Name,
                                    standardizedUrl,
                                    document.Size,
                                    document.Category,
                                    document.Type
                                );

                                updatedCount++;
                                _logger.LogDebug("Updated document {DocumentId} URL from {OldUrl} to {NewUrl}",
                                    document.Id, document.Url, standardizedUrl);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Failed to update URL for document {DocumentId}", document.Id);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating document paths for project {ProjectId}", projectId);
            }

            return updatedCount;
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
