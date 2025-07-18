using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;

namespace sigao.api.Repositories
{
    public class ProjectRepository : Repository<Project>, IProjectRepository
    {
        public ProjectRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Project>> GetByProjectMasterAsync(string projectMasterId)
        {
            return await _dbSet
                .Include(p => p.ProjectMaster)
                .Include(p => p.Initiator)
                .Where(p => p.ProjectMasterId == projectMasterId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByInitiatorAsync(string initiatorId)
        {
            return await _dbSet
                .Include(p => p.ProjectMaster)
                .Include(p => p.Initiator)
                .Where(p => p.InitiatorId == initiatorId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByDivisionAsync(string divisionId)
        {
            return await _dbSet
                .Include(p => p.ProjectMaster)
                .Include(p => p.Initiator)
                // .Where(p => p.DivisionId == divisionId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByDirectionAsync(string directionId)
        {
            return await _dbSet
                .Include(p => p.ProjectMaster)
                .Include(p => p.Initiator)
                // .Where(p => p.DirectionId == directionId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByStageAsync(string stage)
        {
            return await _dbSet
                .Include(p => p.ProjectMaster)
                .Include(p => p.Initiator)
                .Where(p => p.Stage == stage)
                .ToListAsync();
        }

        public async Task<Project?> GetWithDetailsAsync(string id)
        {
            return await _dbSet
                .Include(p => p.ProjectMaster)
                .Include(p => p.Initiator)
                .Include(p => p.Bids)
                .Include(p => p.History)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public override async Task<IEnumerable<Project>> GetAllAsync()
        {
            return await _dbSet
                .Include(p => p.ProjectMaster)
                .Include(p => p.Initiator)
                .ToListAsync();
        }

        public override async Task<Project?> GetByIdAsync(string id)
        {
            return await _dbSet
                .Include(p => p.ProjectMaster)
                .Include(p => p.Initiator)
                .FirstOrDefaultAsync(p => p.Id == id);
        }
    }
}