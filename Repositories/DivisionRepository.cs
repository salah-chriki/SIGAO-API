using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;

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
            return await _dbSet.ToListAsync();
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
                .ToListAsync();
        }

        public async Task<Division?> GetByIdWithDirectionAsync(string id)
        {
            return await _dbSet
                .Include(d => d.Direction)
                .FirstOrDefaultAsync(d => d.Id == id);
        }
    }
}