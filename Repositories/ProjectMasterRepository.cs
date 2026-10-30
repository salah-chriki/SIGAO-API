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
        
        public override async Task<IEnumerable<ProjectMaster>> GetAllAsync()
        {
            return await _dbSet
                .Include(pm => pm.Division)
                    .ThenInclude(d => d != null ? d.Direction : null)
                .OrderByDescending(pm => pm.CreatedAt)
                .ToListAsync();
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

            // Build query with OR conditions for direction-level access and division-level access
            var query = _dbSet.AsQueryable();

            // Apply OR condition: user can access projects through either directions OR divisions
            query = query.Where(pm =>
                (directionIds.Any() && pm.Division != null &&
                 pm.Division.DirectionId != null &&
                 directionIds.Contains(pm.Division.DirectionId)) ||
                (divisionIds.Any() && pm.DivisionId != null &&
                 divisionIds.Contains(pm.DivisionId)));

            return await query
                .Include(pm => pm.Division)
                    .ThenInclude(d => d != null ? d.Direction : null)
                .OrderByDescending(pm => pm.CreatedAt)
                .ToListAsync();
        }
    }
}