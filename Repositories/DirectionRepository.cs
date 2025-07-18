using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;

namespace sigao.api.Repositories
{
    public class DirectionRepository : Repository<Direction>, IDirectionRepository
    {
        public DirectionRepository(AppDbContext context) : base(context)
        {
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
    }
}