using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;

namespace sigao.api.Repositories
{
    public class UserRepository : Repository<User>, IUserRepository
    {
        public UserRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _dbSet.FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<User?> GetByEmailWithDetailsAsync(string email)
        {
            return await _dbSet
                .Include(u => u.Division)
                    .ThenInclude(d => d.Direction)
                .Include(u => u.ProjectAccesses)
                .FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<IEnumerable<User>> GetByDirectionAsync(string directionId)
        {
            return await _dbSet.ToListAsync();
        }

        public async Task<IEnumerable<User>> GetByDivisionAsync(string divisionId)
        {
            return await _dbSet
                .Where(u => u.DivisionId == divisionId)
                .ToListAsync();
        }

        public async Task<IEnumerable<User>> GetActiveUsersAsync()
        {
            return await _dbSet
                .Where(u => u.IsActive)
                .ToListAsync();
        }

        public override async Task<IEnumerable<User>> GetAllAsync()
        {
            return await _dbSet.ToListAsync();
        }

        public override async Task<User?> GetByIdAsync(string id)
        {
            return await _dbSet.FirstOrDefaultAsync(u => u.Id == id);
        }

        // Add specific methods for when you need related data
        public async Task<User?> GetByIdWithDetailsAsync(string id)
        {
            return await _dbSet
                .Include(u => u.Division)
                    .ThenInclude(d => d.Direction)
                .Include(u => u.ProjectAccesses)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<IEnumerable<User>> GetAllWithDetailsAsync()
        {
            return await _dbSet
                .Include(u => u.Division)
                    .ThenInclude(d => d.Direction)
                .Include(u => u.ProjectAccesses)
                .OrderByDescending(u => u.UpdatedAt)
                .ToListAsync();
        }

        public async Task FillDirectionIdInUsersAsync()
        {
            var users = await _dbSet
                .Include(u => u.Division)
                .Where(u => u.DirectionId == null && u.Division != null)
                .ToListAsync();
                
            bool hasChanges = false;
            foreach (var user in users)
            {
                if (user.DirectionId == null && user.Division?.DirectionId != null)
                {
                    user.DirectionId = user.Division.DirectionId;
                    hasChanges = true;
                }
            }
            
            if (hasChanges)
            {
                await _context.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<User>> GetUsersByRoleAndDirectionAsync(string role, string? directionId)
        {
            return await _dbSet
                .Where(u => u.Role == role && u.DirectionId == directionId)
                .ToListAsync();
        }
    }
}
