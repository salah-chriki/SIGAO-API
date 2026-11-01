using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;
using sigao.api.Utilities;

namespace sigao.api.Repositories
{
    public class DivisionRepository : Repository<Division>, IDivisionRepository
    {
        public DivisionRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Division>> GetByDirectionAsync(string directionId)
        {
            return await _dbSet
                .Where(d => d.DirectionId == directionId)
                .OrderByDescending(d => d.CreatedAt)
                .ThenBy(d => d.Type)
                .ThenBy(d => d.Name)
                .ToListAsync();
        }

        public async Task<Division?> GetByAbbreviationAsync(string abbreviation)
        {
            return await _dbSet
                .FirstOrDefaultAsync(d => d.Abbreviation == abbreviation);
        }

        public async Task<Division?> GetWithUsersAsync(string id)
        {
            return await _dbSet
                .Include(d => d.Users)
                .Include(d => d.Direction)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<Division?> GetWithDirectionAsync(string id)
        {
            return await _dbSet
                .Include(d => d.Direction)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public override async Task<IEnumerable<Division>> GetAllAsync()
        {
            return await _dbSet
                .OrderByDescending(d => d.CreatedAt)
                .ThenBy(d => d.Type)
                .ThenBy(d => d.DirectionId)
                .ThenBy(d => d.Name)
                .ToListAsync();
        }

        public override async Task<Division?> GetByIdAsync(string id)
        {
            return await _dbSet.FirstOrDefaultAsync(d => d.Id == id);
        }

        // Keep the detailed versions for when needed
        public async Task<IEnumerable<Division>> GetAllWithDirectionAsync()
        {
            return await _dbSet
                .Include(d => d.Direction)
                .OrderByDescending(d => d.CreatedAt)
                .ThenBy(d => d.Type)
                .ThenBy(d => d.DirectionId)
                .ThenBy(d => d.Name)
                .ToListAsync();
        }

        public async Task<Division?> GetByIdWithDirectionAsync(string id)
        {
            return await _dbSet
                .Include(d => d.Direction)
                .FirstOrDefaultAsync(d => d.Id == id);
        }
        public async Task<IEnumerable<Division>> GetByUserAccessAsync(string userId)
        {
            var access = await UserAccessHelper.GetUserAccessListsAsync(_context, userId);
            List<string> directionIds = access.DirectionIds;
            List<string> divisionIds = access.DivisionIds;

            if (!directionIds.Any() && !divisionIds.Any())
                return new List<Division>();

            var query = _dbSet.AsQueryable();

            // If direction-level access, include divisions with those DirectionIds
            query = query.Where(d =>
                (directionIds.Any() && d.DirectionId != null && directionIds.Contains(d.DirectionId)) ||
                (divisionIds.Any() && d.Id != null && divisionIds.Contains(d.Id))
            );

            return await query.ToListAsync();
        }
    }
}
