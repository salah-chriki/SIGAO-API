using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;
using sigao.api.Utilities;

namespace sigao.api.Repositories
{
    public class DirectionRepository : Repository<Direction>, IDirectionRepository
    {
        public DirectionRepository(AppDbContext context) : base(context)
        {
        }

        public override async Task<IEnumerable<Direction>> GetAllAsync()
        {
            return await _dbSet
                .OrderByDescending(d => d.CreatedAt)
                .ThenBy(d => d.Type)
                .ThenBy(d => d.Name)
                .ToListAsync();
        }

        public async Task<Direction?> GetByAbbreviationAsync(string abbreviation)
        {
            return await _dbSet
                .FirstOrDefaultAsync(d => d.Abbreviation == abbreviation);
        }

        public async Task<Direction?> GetWithDivisionsAsync(string id)
        {
            return await _dbSet
                .Include(d => d.Divisions)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<Direction?> GetWithUsersAsync(string id)
        {
            return await _dbSet
                // .Include(d => d.Users)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<IEnumerable<Direction>> GetByUserAccessAsync(string userId)
        {
            var access = await UserAccessHelper.GetUserAccessListsAsync(_context, userId);
            List<string> directionIds = access.DirectionIds;
            List<string> divisionIds = access.DivisionIds;

            if (!directionIds.Any() && !divisionIds.Any())
                return new List<Direction>();

            var query = _dbSet.AsQueryable();

            query = query.Where(d =>
                (directionIds.Any() && d.Id != null && directionIds.Contains(d.Id)) ||
                (divisionIds.Any() && d.Divisions.Any(div => div != null && divisionIds.Contains(div.Id)))
            );
            return await query.ToListAsync();
        }
    }
}
