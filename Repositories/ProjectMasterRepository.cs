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
                .Where(pm => pm.DirectionId == directionId)
                .ToListAsync();
        }

        public async Task<IEnumerable<ProjectMaster>> GetByDivisionAsync(string divisionId)
        {
            return await _dbSet
                .Where(pm => pm.DivisionId == divisionId)
                .ToListAsync();
        }

        public async Task<ProjectMaster?> GetByIdentifierAsync(string identifier)
        {
            return await _dbSet
                .FirstOrDefaultAsync(pm => pm.Identifier == identifier);
        }
    }
}