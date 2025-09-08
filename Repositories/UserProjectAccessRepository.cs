using Microsoft.EntityFrameworkCore;
using sigao.api.Data;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Repositories
{
    public class UserProjectAccessRepository : Repository<UserProjectAccess>, IUserProjectAccessRepository
    {
        public UserProjectAccessRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<UserProjectAccess>> GetByUserIdAsync(string userId)
        {
            return await _dbSet
                .Where(up => up.UserId == userId)
                .ToListAsync();
        }

        public async Task<UserProjectAccess?> GetByUserAndProjectAsync(string userId, string? directionId, string? divisionId)
        {
            return await _dbSet
                .FirstOrDefaultAsync(up => up.UserId == userId && 
                                          up.DirectionId == directionId && 
                                          up.DivisionId == divisionId);
        }

        public async Task DeleteByUserIdAsync(string userId)
        {
            var userAccesses = await _dbSet
                .Where(up => up.UserId == userId)
                .ToListAsync();
            
            _dbSet.RemoveRange(userAccesses);
            await _context.SaveChangesAsync();
        }
    }
}