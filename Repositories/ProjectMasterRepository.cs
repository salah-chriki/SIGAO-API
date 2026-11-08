using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;
using sigao.api.Utilities;

namespace sigao.api.Repositories
{
    public class ProjectMasterRepository : Repository<ProjectMaster>, IProjectMasterRepository
    {
        public ProjectMasterRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<ProjectMaster>> GetByDirectionAsync(string directionId)
        {
            return await _dbSet
                .Include(pm => pm.Division)
                    .ThenInclude(d => d != null ? d.Direction : null)
                .Where(pm => pm.Division != null && pm.Division.DirectionId == directionId)
                .ToListAsync();
        }

        public async Task<IEnumerable<ProjectMaster>> GetByDivisionAsync(string divisionId)
        {
            return await _dbSet
                .Include(pm => pm.Division)
                    .ThenInclude(d => d != null ? d.Direction : null)
                .Where(pm => pm.DivisionId == divisionId)
                .ToListAsync();
        }

        public async Task<ProjectMaster?> GetByIdentifierAsync(string identifier)
        {
            return await _dbSet
                .Include(pm => pm.Division)
                    .ThenInclude(d => d != null ? d.Direction : null)
                .FirstOrDefaultAsync(pm => pm.Identifier == identifier);
        }

        // The two list reads below used to join Division and Direction into the same query. SQL Server then sorted
        // every project master (five nvarchar(max) columns) by DivisionId for a merge join and again by CreatedAt:
        // grants of 93-503 MB for < 7 MB used, which queued other queries under load (SIGAO-API perf/round-2, D4).
        // Now the masters are read alone, in index order (IX_ProjectMasters_CreatedAt), and their divisions with
        // directions are loaded into the same context afterwards; tracking fills in Division and Division.Direction
        // exactly as the Include did. Same entities, same order (CreatedAt is unique), same responses.
        public override async Task<IEnumerable<ProjectMaster>> GetAllAsync()
        {
            var masters = await _dbSet
                .OrderByDescending(pm => pm.CreatedAt)
                .ToListAsync();
            await LoadDivisionsAsync(masters);
            return masters;
        }

        private async Task LoadDivisionsAsync(List<ProjectMaster> masters)
        {
            var divisionIds = masters.Where(pm => pm.DivisionId != null).Select(pm => pm.DivisionId!).Distinct().ToList();
            if (divisionIds.Count == 0) return;
            await _context.Divisions
                .Include(d => d.Direction)
                .Where(d => divisionIds.Contains(d.Id))
                .LoadAsync();
        }

        public override async Task<ProjectMaster?> GetByIdAsync(string id)
        {
            return await _dbSet
                .Include(pm => pm.Division)
                    .ThenInclude(d => d != null ? d.Direction : null)
                .FirstOrDefaultAsync(pm => pm.Id == id);
        }

        public async Task<IEnumerable<ProjectMaster>> GetAllWithProjectsAsync()
        {
            return await _dbSet
                .Include(pm => pm.Division)
                    .ThenInclude(d => d != null ? d.Direction : null)
                .Include(pm => pm.Projects)
                .ToListAsync();
        }

        public async Task<IEnumerable<ProjectMaster>> GetByUserAccessAsync(string userId)
        {
            // Get user access lists using shared helper
            var (directionIds, divisionIds) = await UserAccessHelper.GetUserAccessListsAsync(_context, userId);

            // If user has no access at all, return empty list
            if (!directionIds.Any() && !divisionIds.Any())
                return new List<ProjectMaster>();

            // A user sees a master through its division's direction or through the division itself. Resolved to one
            // list of division ids first, so the masters query needs no join (see GetAllAsync). Same rule as before:
            // (division exists and its DirectionId is in directionIds) or (DivisionId is in divisionIds).
            var allowedDivisionIds = new HashSet<string>(divisionIds);
            if (directionIds.Any())
            {
                allowedDivisionIds.UnionWith(await _context.Divisions
                    .AsNoTracking()
                    .Where(d => d.DirectionId != null && directionIds.Contains(d.DirectionId))
                    .Select(d => d.Id)
                    .ToListAsync());
            }
            var allowed = allowedDivisionIds.ToList();

            var masters = await _dbSet
                .Where(pm => pm.DivisionId != null && allowed.Contains(pm.DivisionId))
                .OrderByDescending(pm => pm.CreatedAt)
                .ToListAsync();
            await LoadDivisionsAsync(masters);
            return masters;
        }
    }
}
