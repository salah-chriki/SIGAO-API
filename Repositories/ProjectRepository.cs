using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;
using sigao.api.Models;
using System.Linq.Expressions;
using sigao.api.DTOs;
using sigao.api.Utilities;

namespace sigao.api.Repositories
{
    public class ProjectRepository : Repository<Project>, IProjectRepository
    {
        public ProjectRepository(AppDbContext context) : base(context)
        {
        }

        public override async Task<IEnumerable<Project>> GetAllAsync()
        {
            var projects = await _dbSet
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            await LoadReferencesAsync(projects, allProjects: true);
            await LoadLotsAsync(projects, allProjects: true);
            await LoadHistoryAsync(projects, allProjects: true);
            return projects;
        }

        // ProjectMaster, Dao, Initiator, Direction and Division are loaded by their own queries instead of
        // Includes on the root query. As Includes, every nvarchar(max) column of those rows (user password
        // hash and tokens, descriptions) went through the root query's sorts: SQL Server reserved ~605 MB
        // per execution and used 6 MB, so under load requests queued for memory (perf/fixes/LOG.md, L3).
        // The projects are tracked, so EF fixes up the navigations exactly as the Includes did. Only the rows
        // the Includes referenced are tracked: other navigations resolve through whatever is tracked (e.g. the
        // non-admin KPIs read ProjectMaster.Division), so tracking more rows would change those results.
        private async Task LoadReferencesAsync(List<Project> projects, bool allProjects)
        {
            if (projects.Count == 0) return;

            var masterIds = projects.Where(p => p.ProjectMasterId != null).Select(p => p.ProjectMasterId!).Distinct().ToList();
            var initiatorIds = projects.Where(p => p.InitiatorId != null).Select(p => p.InitiatorId!).Distinct().ToList();
            var directionIds = projects.Where(p => p.DirectionId != null).Select(p => p.DirectionId!).Distinct().ToList();
            var divisionIds = projects.Where(p => p.DivisionId != null).Select(p => p.DivisionId!).Distinct().ToList();

            var daos = _context.Daos.AsQueryable();
            if (!allProjects)
            {
                var projectIds = projects.Select(p => p.Id).ToList();
                daos = daos.Where(d => projectIds.Contains(d.ProjectId));
            }
            await _context.ProjectMasters.Where(m => masterIds.Contains(m.Id)).LoadAsync();
            await daos.LoadAsync();
            await _context.Users.Where(u => initiatorIds.Contains(u.Id)).LoadAsync();
            await _context.Directions.Where(d => directionIds.Contains(d.Id)).LoadAsync();
            await _context.Divisions.Where(d => divisionIds.Contains(d.Id)).LoadAsync();
        }

        // Lots (with Market) and Bids are loaded by their own queries for the same reason as History below:
        // the split Includes re-joined the parent chain and sorted it (316 MB grants each at 2,000 lots).
        // Order matches the old queries: lots by CreatedAt then Id, bids by Id.
        private async Task LoadLotsAsync(List<Project> projects, bool allProjects)
        {
            var daoIds = projects.Where(p => p.Dao != null).Select(p => p.Dao!.Id).ToList();
            if (daoIds.Count == 0) return;

            var lots = _context.Lots.Include(l => l.Market).AsQueryable();
            var bids = _context.Bids.AsQueryable();
            if (!allProjects)
            {
                lots = lots.Where(l => daoIds.Contains(l.DaoId));
                bids = bids.Where(b => _context.Lots.Any(l => l.Id == b.LotId && daoIds.Contains(l.DaoId)));
            }
            await lots.LoadAsync();
            await bids.LoadAsync();

            foreach (var dao in projects.Where(p => p.Dao != null).Select(p => p.Dao!))
            {
                dao.Lots = dao.Lots.OrderBy(l => l.CreatedAt).ThenBy(l => l.Id, StringComparer.Ordinal).ToList();
                foreach (var lot in dao.Lots)
                    lot.Bids = lot.Bids.OrderBy(b => b.CreatedAt).ThenBy(b => b.Id, StringComparer.Ordinal).ToList();
            }
        }

        // History (with each entry's User) is loaded by its own query instead of an Include. As a split
        // query, EF re-joins the whole parent chain and sorts the joined rows, which made SQL Server ask
        // for a ~2 GB memory grant at 50k history rows and starve every other query (perf/FIXES.md, L2).
        // The projects are tracked, so EF fixes up project.History; the order matches the old Include.
        // The entries' Users are loaded by their own query too: as an Include, the hash join over the users'
        // nvarchar(max) columns needed a memory grant, and on a memory-starved server the query queued for it
        // past the 30 s timeout, so GET /projects failed and the report page stayed empty. Without the join the
        // history query is a plain scan that needs no grant; EF fixes up h.User from the tracked users. The user
        // ids are inlined (EF.Constant): as an OPENJSON parameter the IN still asked for a grant and waited ~10 s,
        // as constants it's a key seek (~10 ms at 200 users).
        private async Task LoadHistoryAsync(List<Project> projects, bool allProjects)
        {
            if (projects.Count == 0) return;

            var query = _context.ProjectHistories.AsQueryable();
            if (!allProjects)
            {
                var projectIds = projects.Select(p => p.Id).ToList();
                query = query.Where(h => h.ProjectId != null && projectIds.Contains(h.ProjectId));
            }
            var history = await query.ToListAsync();

            var userIds = history.Where(h => h.UserId != null).Select(h => h.UserId!).Distinct().ToList();
            if (userIds.Count > 0)
                await _context.Users.Where(u => EF.Constant(userIds).Contains(u.Id)).LoadAsync();

            foreach (var project in projects)
                project.History = project.History.OrderByDescending(h => h.CreatedAt).ToList();
        }

        public async Task<IEnumerable<ProjectKpiDto>> GetProjectsForKpis()
        {
            return await _dbSet
                .Select(p => new ProjectKpiDto
                {
                    Id = p.Id,
                    DirectionId = p.DirectionId,
                    Stage = p.Dao.Stage,
                    EstimatedBudget = p.Dao.Lots.Sum(l => l.EstimatedBudget),
                    RevisionsCount = 0, // TODO: Query revisions by ReviewableId
                    CreatedAt = p.CreatedAt
                })
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public override async Task<Project?> GetByIdAsync(string id)
        {
            return await _dbSet.AsNoTracking()
                .Include("ProjectMaster")
                .Include("History")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public override async Task<IEnumerable<Project>> FindAsync(Expression<Func<Project, bool>> predicate)
        {
            return await _dbSet
                .Where(predicate)
                .ToListAsync();
        }

        public override async Task<Project> AddAsync(Project entity)
        {
            await _dbSet.AddAsync(entity);
            await _context.SaveChangesAsync();

            return await _context.Projects
                .Include("History")
                .Include("History.User")
                .FirstOrDefaultAsync(x => x.Id == entity.Id) ?? entity;
        }

        public override async Task<Project> UpdateAsync(Project entity)
        {
            _dbSet.Update(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<IEnumerable<Project>> GetByProjectMasterAsync(string projectMasterId)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.ProjectMasterId == projectMasterId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByInitiatorAsync(string initiatorId)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.InitiatorId == initiatorId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByDivisionAsync(string divisionId)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.Initiator != null && p.Initiator.DivisionId == divisionId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByDirectionAsync(string directionId)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.Initiator != null &&
                           p.Initiator.Division != null &&
                           p.Initiator.Division.DirectionId == directionId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByStageAsync(string stage)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.Dao.Stage == stage)
                .ToListAsync();
        }

        public async Task<Project?> GetWithDetailsAsync(string id)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Dao")
                .Include("Dao.Lots")
                .Include("Dao.Lots.Bids")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Include("History")
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<IEnumerable<Project>> GetByDirectionAndDivisionAsync(string directionId, string divisionId)
        {
            return await _dbSet
                // the process overview reads Dao.Stage and the lot budgets; without these it hit a null Dao
                .Include(p => p.Dao).ThenInclude(d => d.Lots)
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.Initiator != null &&
                           p.Initiator.Division != null &&
                           p.Initiator.Division.DirectionId == directionId &&
                           p.Initiator.DivisionId == divisionId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByUserAccessAsync(string userId)
        {
            var query = await AccessibleProjectsAsync(userId);
            if (query == null)
                return new List<Project>();

            var projects = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            await LoadReferencesAsync(projects, allProjects: false);
            await LoadLotsAsync(projects, allProjects: false);
            await LoadHistoryAsync(projects, allProjects: false);
            return projects;
        }

        // One project as GetAllAsync (userId null) / GetByUserAccessAsync load it, for the detail page (perf/adr/0002
        // step 3): same scope predicate and the same reference, lot and history loads, restricted to this project.
        // Null when it doesn't exist or is outside the user's scope.
        public async Task<Project?> GetInListScopeAsync(string id, string? userId)
        {
            var query = userId == null ? _dbSet : await AccessibleProjectsAsync(userId);
            if (query == null)
                return null;

            var projects = await query.Where(p => p.Id == id).ToListAsync();
            await LoadReferencesAsync(projects, allProjects: false);
            await LoadLotsAsync(projects, allProjects: false);
            await LoadHistoryAsync(projects, allProjects: false);
            return projects.SingleOrDefault();
        }

        // The /projects/summary columns for all projects (userId null) or those the user can access, newest
        // first. Reads ~20 columns and the lot budgets instead of the whole project graph (perf/fixes/LOG.md, L2).
        public async Task<List<ProjectSummaryRow>> GetSummaryRowsAsync(string? userId)
        {
            var query = _dbSet.AsQueryable();
            if (userId != null)
            {
                var accessible = await AccessibleProjectsAsync(userId);
                if (accessible == null)
                    return new List<ProjectSummaryRow>();
                query = accessible;
            }

            var rows = await query.AsNoTracking()
                .Select(p => new ProjectSummaryRow
                {
                    Id = p.Id,
                    InitiatorId = p.InitiatorId,
                    InitiatorName = p.Initiator != null ? p.Initiator.FullName : null,
                    InitiatorRole = p.Initiator != null ? p.Initiator.Role : null,
                    DirectionId = p.DirectionId,
                    DirectionAbbreviation = p.Direction != null ? p.Direction.Abbreviation : null,
                    DivisionId = p.DivisionId,
                    DivisionAbbreviation = p.Division != null ? p.Division.Abbreviation : null,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    ProjectMasterId = p.ProjectMasterId,
                    MasterId = p.ProjectMaster != null ? p.ProjectMaster.Id : null,
                    MasterTitle = p.ProjectMaster != null ? p.ProjectMaster.Title : null,
                    DaoId = p.Dao != null ? p.Dao.Id : null,
                    DaoTitle = p.Dao != null ? p.Dao.Title : null,
                    DaoStage = p.Dao != null ? p.Dao.Stage : null,
                    DaoReference = p.Dao != null ? p.Dao.Reference : null,
                    DaoExpectedLaunchDate = p.Dao != null ? p.Dao.ExpectedLaunchDate : null,
                    DaoNature = p.Dao != null ? p.Dao.Nature : null,
                    DaoPassationMode = p.Dao != null ? p.Dao.PassationMode : null,
                    DaoPriority = p.Dao != null ? p.Dao.Priority : null,
                })
                .ToListAsync();
            // Ordered here rather than in SQL so the text columns stay out of a sort (and its memory grant)
            rows = rows.OrderByDescending(r => r.CreatedAt).ToList();

            var daoIds = rows.Where(r => r.DaoId != null).Select(r => r.DaoId!).ToList();
            var lots = _context.Lots.AsNoTracking().AsQueryable();
            if (userId != null)
                lots = lots.Where(l => daoIds.Contains(l.DaoId));
            var budgetsByDao = (await lots.Select(l => new { l.DaoId, l.EstimatedBudget }).ToListAsync())
                .GroupBy(l => l.DaoId)
                .ToDictionary(g => g.Key, g => g.Select(l => l.EstimatedBudget).ToList());
            foreach (var row in rows)
            {
                if (row.DaoId != null && budgetsByDao.TryGetValue(row.DaoId, out var budgets))
                    row.LotBudgets = budgets;
            }
            return rows;
        }

        // DAO stages for which the task rules (SIGAO-3 lib/task-inbox.ts) can list a non-draft action. ELABORATION
        // counts only when the DAO came back with remarks (a correction for the ST); a plain draft is not supervised.
        private static readonly string[] PendingActionStages =
        {
            "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION", "TENDERING", "AWARDING",
            "CONTRACTING", "RECEPTION", "LIQUIDATION",
        };

        // History actions the task rules read beyond the latest event (the SB's estimation verdict, task-inbox.ts)
        private static readonly string[] PendingActionVerdicts = { "DAO_ESTIMATION_VALIDATED_SB", "DAO_ESTIMATION_REJECTED_SB" };

        // The projects (all, or those the user can access) that can produce a pending action, newest first, with the
        // fields the supervision inbox reads: the task rules' inputs, the reference and title, and for history only the
        // latest event (the inbox's "En attente depuis") and the latest SB verdict. Markets in ProjectMapper's lot order.
        public async Task<List<PendingActionProjectDto>> GetPendingActionProjectsAsync(string? userId)
        {
            var query = _dbSet.AsQueryable();
            if (userId != null)
            {
                var accessible = await AccessibleProjectsAsync(userId);
                if (accessible == null)
                    return new List<PendingActionProjectDto>();
                query = accessible;
            }

            var daoRevisions = _context.Revisions.Where(r => r.ReviewableType == ReviewableTypes.Dao);
            var projects = (await query.AsNoTracking()
                .Where(p => p.Dao != null && (PendingActionStages.Contains(p.Dao.Stage)
                    || (p.Dao.Stage == "ELABORATION" && daoRevisions.Any(r => r.ReviewableId == p.Dao.Id))))
                .Select(p => new { p.Id, p.CreatedAt, p.DirectionId, DaoId = p.Dao!.Id, p.Dao.Title, p.Dao.Stage, p.Dao.Reference })
                .ToListAsync())
                .OrderByDescending(p => p.CreatedAt)
                .ToList();
            if (projects.Count == 0)
                return new List<PendingActionProjectDto>();

            var projectIds = projects.Select(p => p.Id).ToList();
            var daoIds = projects.Select(p => p.DaoId).ToList();

            var marketsByDao = await MarketsByDaoAsync(daoIds, everyDao: userId == null);

            var revisionRows = daoRevisions.AsNoTracking();
            if (userId != null)
                revisionRows = revisionRows.Where(r => daoIds.Contains(r.ReviewableId));
            var revisionsByDao = (await revisionRows
                    .Select(r => new { r.ReviewableId, r.Id })
                    .ToListAsync())
                .GroupBy(r => r.ReviewableId)
                .ToDictionary(g => g.Key, g => g.Select(r => new DashboardIdDto { Id = r.Id }).ToList());

            var historyRows = _context.ProjectHistories.AsNoTracking().Where(h => h.ProjectId != null);
            if (userId != null)
                historyRows = historyRows.Where(h => projectIds.Contains(h.ProjectId!));
            var historyByProject = (await historyRows
                    .Select(h => new { h.ProjectId, h.Id, h.CreatedAt, h.Timestamp, h.Action, h.Stage, h.ActionDate, h.EndDate })
                    .ToListAsync())
                .GroupBy(h => h.ProjectId!)
                .ToDictionary(g => g.Key, g =>
                {
                    var newestFirst = g.OrderByDescending(h => h.CreatedAt).ThenBy(h => h.Id, StringComparer.Ordinal).ToList();
                    var latestVerdict = newestFirst.FirstOrDefault(h => PendingActionVerdicts.Contains(h.Action));
                    // the latest activity: the newest action date or record time, as lastActivity() in task-inbox.ts reads it
                    var latest = newestFirst.OrderByDescending(h => h.ActionDate > h.Timestamp ? h.ActionDate : h.Timestamp).First();
                    return new[] { latest, latestVerdict }
                        .Where(h => h != null)
                        .DistinctBy(h => h!.Id)
                        .Select(h => new DashboardHistoryDto
                        {
                            Timestamp = h!.Timestamp,
                            Action = h.Action,
                            Stage = h.Stage,
                            ActionDate = h.ActionDate,
                            EndDate = h.EndDate,
                        })
                        .ToList();
                });

            return projects.Select(p => new PendingActionProjectDto
            {
                Id = p.Id,
                Name = p.Title ?? string.Empty,
                Stage = p.Stage ?? string.Empty,
                DirectionId = p.DirectionId ?? string.Empty,
                Dao = new PendingActionDaoDto
                {
                    Title = p.Title ?? string.Empty,
                    Reference = p.Reference,
                    Revisions = revisionsByDao.TryGetValue(p.DaoId, out var revisions) ? revisions : new List<DashboardIdDto>(),
                },
                History = historyByProject.TryGetValue(p.Id, out var events) ? events : new List<DashboardHistoryDto>(),
                Markets = marketsByDao.TryGetValue(p.DaoId, out var markets) ? markets : new List<DashboardMarketDto>(),
            }).ToList();
        }

        // The markets of these DAOs in ProjectMapper's order (lots by CreatedAt then Id, one entry per market), with the
        // contract steps the task rules read and the market's awarded amount: the sum of its lots' awarded bids (the
        // SM's visa is required from 1,000,000 MAD, contracting-actions.tsx).
        // With every DAO (Admin) the lots are not filtered by id: a long id list would exceed SQL Server's parameter limit.
        public async Task<HashSet<string>> GetDaoIdsWithRevisionsAsync() =>
            (await _context.Revisions.AsNoTracking()
                .Where(r => r.ReviewableType == ReviewableTypes.Dao)
                .Select(r => r.ReviewableId)
                .Distinct()
                .ToListAsync())
            .ToHashSet();

        // Past a few hundred ids, every DAO's markets are read rather than sending a huge IN list (SQL Server caps a
        // query at 2,100 parameters)
        public Task<Dictionary<string, List<DashboardMarketDto>>> GetMarketsByDaoAsync(List<string> daoIds) =>
            MarketsByDaoAsync(daoIds, everyDao: daoIds.Count > 500);

        // task-inbox.ts lastActivity: the latest actionDate (timestamp when unset) of the history, draft saves excluded.
        // For one page of the /daos list (≤ 100 ids).
        public async Task<Dictionary<string, DateTime>> GetLastActivityAsync(List<string> projectIds)
        {
            if (projectIds.Count == 0) return new Dictionary<string, DateTime>();
            var rows = await _context.ProjectHistories.AsNoTracking()
                .Where(h => h.ProjectId != null && projectIds.Contains(h.ProjectId) && h.Action != "DAO_DRAFT_SAVED")
                .Select(h => new { h.ProjectId, h.ActionDate, h.Timestamp })
                .ToListAsync();
            return rows
                .GroupBy(h => h.ProjectId!)
                .ToDictionary(g => g.Key, g => g.Max(h => h.ActionDate != default ? h.ActionDate : h.Timestamp));
        }

        private async Task<Dictionary<string, List<DashboardMarketDto>>> MarketsByDaoAsync(List<string> daoIds, bool everyDao)
        {
            var lots = _context.Lots.AsNoTracking().Where(l => l.MarketId != null);
            if (!everyDao)
                lots = lots.Where(l => daoIds.Contains(l.DaoId));
            var rows = await lots
                .Select(l => new
                {
                    l.DaoId,
                    l.Id,
                    l.CreatedAt,
                    MarketId = l.MarketId!,
                    l.Market!.Stage,
                    MarketReference = l.Market.Reference,
                    l.Market.Contract.SignedByST,
                    l.Market.Contract.SignedByHolder,
                    l.Market.Contract.MarketApproved,
                    l.Market.Contract.BudgetApproved,
                    l.Market.Contract.MarketVisa,
                    l.Market.Contract.ApprovalNotified,
                    l.Market.Contract.PrestataireSigned,
                    l.Market.Contract.FinalGuaranteeUrl,
                    AwardedAmount = l.Bids.Where(b => b.Id == l.AwardedBidId).Select(b => (decimal?)b.Amount).FirstOrDefault(),
                })
                .ToListAsync();

            return rows
                .GroupBy(l => l.DaoId)
                .ToDictionary(g => g.Key, g =>
                {
                    var ordered = g.OrderBy(l => l.CreatedAt).ThenBy(l => l.Id, StringComparer.Ordinal).ToList();
                    return ordered
                        .DistinctBy(l => l.MarketId)
                        .Select(l => new DashboardMarketDto
                        {
                            Id = l.MarketId,
                            Reference = l.MarketReference,
                            Stage = l.Stage,
                            AwardedAmount = ordered.Where(o => o.MarketId == l.MarketId).Sum(o => o.AwardedAmount ?? 0),
                            Contract = new DashboardContractDto
                            {
                                SignedByST = l.SignedByST,
                                SignedByHolder = l.SignedByHolder,
                                MarketApproved = l.MarketApproved,
                                BudgetApproved = l.BudgetApproved,
                                MarketVisa = l.MarketVisa,
                                ApprovalNotified = l.ApprovalNotified,
                                PrestataireSigned = l.PrestataireSigned,
                                FinalGuaranteeUrl = l.FinalGuaranteeUrl,
                            },
                        })
                        .ToList();
                });
        }

        // The projects (all, or those the user can access) newest first, with what the role dashboards and the task
        // inbox read (perf/adr/0002 step 4): the values GetAllAsync / GetByUserAccessAsync + ProjectMapper give those
        // fields, read as a few column projections instead of the whole graph (bids, documents, users of history).
        // Same orders as the list: lots by CreatedAt then Id, markets in lot order, history newest first.
        public async Task<List<DashboardProjectDto>> GetDashboardProjectsAsync(string? userId, string? onlyProjectId = null)
        {
            var query = _dbSet.AsQueryable();
            if (userId != null)
            {
                var accessible = await AccessibleProjectsAsync(userId);
                if (accessible == null)
                    return new List<DashboardProjectDto>();
                query = accessible;
            }
            // one dossier (the alert centre's ?projectId=): the same scope, and the side queries below filtered on it
            if (onlyProjectId != null)
                query = query.Where(p => p.Id == onlyProjectId);
            var filterById = userId != null || onlyProjectId != null;

            var projects = (await query.AsNoTracking()
                .Select(p => new
                {
                    p.Id,
                    p.CreatedAt,
                    p.DirectionId,
                    p.DivisionId,
                    InitiatorName = p.Initiator != null ? p.Initiator.FullName : null,
                    DaoId = p.Dao != null ? p.Dao.Id : null,
                    Title = p.Dao != null ? p.Dao.Title : null,
                    Stage = p.Dao != null ? p.Dao.Stage : null,
                    Reference = p.Dao != null ? p.Dao.Reference : null,
                    ExpectedLaunchDate = p.Dao != null ? (DateTime?)p.Dao.ExpectedLaunchDate : null,
                })
                .ToListAsync())
                // ordered here so the text columns stay out of a SQL sort (and its memory grant), as in GetSummaryRowsAsync
                .OrderByDescending(p => p.CreatedAt)
                .ToList();
            if (projects.Count == 0)
                return new List<DashboardProjectDto>();

            var projectIds = projects.Select(p => p.Id).ToList();
            var daoIds = projects.Where(p => p.DaoId != null).Select(p => p.DaoId!).ToList();

            var lots = _context.Lots.AsNoTracking().AsQueryable();
            var revisions = _context.Revisions.AsNoTracking().Where(r => r.ReviewableType == ReviewableTypes.Dao);
            var history = _context.ProjectHistories.AsNoTracking().Where(h => h.ProjectId != null);
            if (filterById)
            {
                lots = lots.Where(l => daoIds.Contains(l.DaoId));
                revisions = revisions.Where(r => daoIds.Contains(r.ReviewableId));
                history = history.Where(h => projectIds.Contains(h.ProjectId!));
            }

            var lotsByDao = (await lots
                    .Select(l => new
                    {
                        l.DaoId,
                        l.Id,
                        l.CreatedAt,
                        l.EstimatedBudget,
                    })
                    .ToListAsync())
                .GroupBy(l => l.DaoId)
                .ToDictionary(g => g.Key, g => g.OrderBy(l => l.CreatedAt).ThenBy(l => l.Id, StringComparer.Ordinal).ToList());

            var marketsByDao = await MarketsByDaoAsync(daoIds, everyDao: !filterById);

            var revisionsByDao = (await revisions.Select(r => new { r.ReviewableId, r.Id }).ToListAsync())
                .GroupBy(r => r.ReviewableId)
                .ToDictionary(g => g.Key, g => g.Select(r => new DashboardIdDto { Id = r.Id }).ToList());

            var historyByProject = (await history
                    .Select(h => new { h.ProjectId, h.Id, h.CreatedAt, h.Timestamp, h.Action, h.Stage, h.ActionDate, h.EndDate })
                    .ToListAsync())
                .GroupBy(h => h.ProjectId!)
                .ToDictionary(g => g.Key, g => g
                    .OrderByDescending(h => h.CreatedAt).ThenBy(h => h.Id, StringComparer.Ordinal)
                    .Select(h => new DashboardHistoryDto
                    {
                        Timestamp = h.Timestamp,
                        Action = h.Action,
                        Stage = h.Stage,
                        ActionDate = h.ActionDate,
                        EndDate = h.EndDate,
                    })
                    .ToList());

            return projects.Select(p =>
            {
                var dto = new DashboardProjectDto
                {
                    Id = p.Id,
                    DirectionId = p.DirectionId ?? string.Empty,
                    DivisionId = p.DivisionId ?? string.Empty,
                    InitiatorName = p.InitiatorName,
                    History = historyByProject.TryGetValue(p.Id, out var events) ? events : new List<DashboardHistoryDto>(),
                };
                // A project without a DAO maps to ProjectDto's default DaoDto (stage ELABORATION, no lots or markets)
                if (p.DaoId != null)
                {
                    var daoLots = lotsByDao.TryGetValue(p.DaoId, out var found) ? found : new();
                    dto.Dao = new DashboardDaoDto
                    {
                        Title = p.Title!,
                        Stage = p.Stage!,
                        Reference = p.Reference,
                        ExpectedLaunchDate = p.ExpectedLaunchDate!.Value,
                        EstimatedBudget = daoLots.Sum(l => l.EstimatedBudget),
                        Lots = daoLots.Select(l => new DashboardIdDto { Id = l.Id }).ToList(),
                        Revisions = revisionsByDao.TryGetValue(p.DaoId, out var daoRevisions) ? daoRevisions : new List<DashboardIdDto>(),
                    };
                    dto.Markets = marketsByDao.TryGetValue(p.DaoId, out var markets) ? markets : new List<DashboardMarketDto>();
                }
                dto.Name = dto.Dao.Title ?? string.Empty;
                dto.Stage = dto.Dao.Stage ?? string.Empty;
                return dto;
            }).ToList();
        }

        // Same scope as GetByUserAccessAsync, ids only. Callers that only need to know which projects a user
        // may see used to load the whole project graph (lots, bids, history) for it (perf/fixes/LOG.md, L1).
        public async Task<List<ProjectHistory>> GetRecentHistoryAsync(int limit, string? userId, string? directionId)
        {
            // tracked, so LoadDaosAsync can attach each project's DAO (the DTO reads Project.Dao.Title)
            var history = _context.ProjectHistories.AsQueryable();
            // Scope and direction are applied in SQL, before the limit: filtering a fixed window of the latest events
            // afterwards left a viewer whose projects were quiet with an empty or short feed
            if (userId != null)
            {
                var accessible = await AccessibleProjectsAsync(userId);
                if (accessible == null)
                    return new List<ProjectHistory>();
                var ids = accessible.Select(p => p.Id);
                history = history.Where(h => h.ProjectId != null && ids.Contains(h.ProjectId));
            }
            if (!string.IsNullOrWhiteSpace(directionId))
            {
                var direction = directionId.Trim();
                history = history.Where(h => h.Project != null && h.Project.DirectionId == direction);
            }
            return await history
                .Include(h => h.User)
                .Include(h => h.Project)
                .OrderByDescending(h => h.CreatedAt)
                .Take(limit)
                .ToListAsync();
        }

        public async Task<HashSet<string>> GetAccessibleProjectIdsAsync(string userId)
        {
            var query = await AccessibleProjectsAsync(userId);
            if (query == null)
                return new HashSet<string>();

            return (await query.Select(p => p.Id).ToListAsync()).ToHashSet();
        }

        // The project an id belongs to: a project id, its DAO's id (documents use either as DocumentableId) or one
        // of its markets' ids. Null when it is none of these, so scope checks have one owner to test.
        public async Task<string?> ResolveProjectIdAsync(string projectDaoOrMarketId)
        {
            if (await _dbSet.AnyAsync(p => p.Id == projectDaoOrMarketId))
                return projectDaoOrMarketId;
            return await _context.Daos.Where(d => d.Id == projectDaoOrMarketId).Select(d => d.ProjectId).FirstOrDefaultAsync()
                ?? await _context.Lots.Where(l => l.MarketId == projectDaoOrMarketId && l.Dao != null).Select(l => l.Dao!.ProjectId).FirstOrDefaultAsync();
        }

        // Tracks the DAOs of these projects so EF fixes up Project.Dao on projects already tracked in this
        // context. Mappers read Project.Dao.Title through notifications and history entries whose queries
        // don't include it; the full project graph load used to provide it as a side effect.
        public async Task LoadDaosAsync(IEnumerable<string> projectIds)
        {
            var ids = projectIds.Distinct().ToList();
            if (ids.Count == 0) return;

            await _context.Daos.Where(d => ids.Contains(d.ProjectId)).LoadAsync();
        }

        // Projects a user can access through their direction-level or division-level access rows,
        // or null when the user has no access at all.
        private async Task<IQueryable<Project>?> AccessibleProjectsAsync(string userId)
        {
            var (directionIds, divisionIds) = await UserAccessHelper.GetUserAccessListsAsync(_context, userId);
            if (!directionIds.Any() && !divisionIds.Any())
                return null;

            return _dbSet.Where(p =>
                (directionIds.Any() && p.DirectionId != null &&
                 directionIds.Contains(p.DirectionId)) ||
                (divisionIds.Any() && p.DivisionId != null &&
                 divisionIds.Contains(p.DivisionId)));
        }
    }
}
