using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;

namespace sigao.api.Repositories
{
    public class ProjectHistoryRepository : Repository<ProjectHistory>, IProjectHistoryRepository
    {
        public ProjectHistoryRepository(AppDbContext context) : base(context)
        {
        }

        

        public async Task<IEnumerable<ProjectHistory>> GetByProjectAsync(string projectId)
        {
            return await _dbSet
                .Include(n => n.User)
                .Include(n => n.Project)
                .Where(n => n.ProjectId == projectId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<ProjectHistory>> GetRecentHistory(int limit)
        {
            return await _dbSet
                .Include(n => n.User)
                .Include(n => n.Project)
                .OrderByDescending(n => n.CreatedAt)
                .Take(limit)
                .ToListAsync();
        }

        public async Task<int> DeleteByProjectAndStageAsync(string projectId, string stage)
        {
            var entries = await _dbSet
                .Where(n => n.ProjectId == projectId && n.Stage == stage)
                .ToListAsync();

            if (entries.Count == 0) return 0;

            _dbSet.RemoveRange(entries);
            await _context.SaveChangesAsync();
            return entries.Count;
        }
    }
}
