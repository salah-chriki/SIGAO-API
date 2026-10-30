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
        // The projects are tracked, so EF fixes up the navigations exactly as the Includes did.
        private async Task LoadReferencesAsync(List<Project> projects, bool allProjects)
        {
            if (projects.Count == 0) return;

            var masters = _context.ProjectMasters.AsQueryable();
            var daos = _context.Daos.AsQueryable();
            var users = _context.Users.AsQueryable();
            if (!allProjects)
            {
                var projectIds = projects.Select(p => p.Id).ToList();
                var masterIds = projects.Where(p => p.ProjectMasterId != null).Select(p => p.ProjectMasterId!).Distinct().ToList();
                var initiatorIds = projects.Where(p => p.InitiatorId != null).Select(p => p.InitiatorId!).Distinct().ToList();
                masters = masters.Where(m => masterIds.Contains(m.Id));
                daos = daos.Where(d => projectIds.Contains(d.ProjectId));
                users = users.Where(u => initiatorIds.Contains(u.Id));
            }
            await masters.LoadAsync();
            await daos.LoadAsync();
            await users.LoadAsync();
            // Small reference tables (tens of rows): loading them whole is cheaper than filtering
            await _context.Directions.LoadAsync();
            await _context.Divisions.LoadAsync();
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
                    lot.Bids = lot.Bids.OrderBy(b => b.Id, StringComparer.Ordinal).ToList();
            }
        }

        // History (with each entry's User) is loaded by its own query instead of an Include. As a split
        // query, EF re-joins the whole parent chain and sorts the joined rows, which made SQL Server ask
        // for a ~2 GB memory grant at 50k history rows and starve every other query (perf/FIXES.md, L2).
        // The projects are tracked, so EF fixes up project.History; the order matches the old Include.
        private async Task LoadHistoryAsync(List<Project> projects, bool allProjects)
        {
            if (projects.Count == 0) return;

            var query = _context.ProjectHistories.Include(h => h.User).AsQueryable();
            if (!allProjects)
            {
                var projectIds = projects.Select(p => p.Id).ToList();
                query = query.Where(h => h.ProjectId != null && projectIds.Contains(h.ProjectId));
            }
            await query.LoadAsync();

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
            // Get user access lists using shared helper
            var (directionIds, divisionIds) = await UserAccessHelper.GetUserAccessListsAsync(_context, userId);

             // If user has no access at all, return empty list
            if (!directionIds.Any() && !divisionIds.Any())
                return new List<Project>();

            // Build query with OR conditions for direction-level access and division-level access
            var query = _dbSet.AsQueryable();

            // Apply OR condition: user can access projects through either directions OR divisions
            query = query.Where(p =>
                (directionIds.Any() && p.DirectionId != null &&
                 directionIds.Contains(p.DirectionId)) ||
                (divisionIds.Any() && p.DivisionId != null &&
                 divisionIds.Contains(p.DivisionId)));

            var projects = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            await LoadReferencesAsync(projects, allProjects: false);
            await LoadLotsAsync(projects, allProjects: false);
            await LoadHistoryAsync(projects, allProjects: false);
            return projects;
        }
    }
}