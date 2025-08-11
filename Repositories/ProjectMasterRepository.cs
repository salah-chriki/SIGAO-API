using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;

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
    }
}