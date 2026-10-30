using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;
using sigao.api.Utilities;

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
                .Include(d => d.Direction)
                .Include(u => u.Division)
                .Include(u => u.ProjectAccesses)
                .Include(u => u.Permissions)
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
                .Include(d => d.Direction)
                .Include(u => u.Division)
                .Include(u => u.ProjectAccesses)
                .Include(u => u.Permissions)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<IEnumerable<User>> GetAllWithDetailsAsync()
        {
            return await _dbSet
                .Include(d => d.Direction)
                .Include(u => u.Division)            
                .Include(u => u.ProjectAccesses)
                .Include(u => u.Permissions)
                .OrderByDescending(u => u.UpdatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<User>> GetAllWithDetailsByUserAccessAsync(string userId)
        {
            var (directionIds, divisionIds) = await UserAccessHelper.GetUserAccessListsAsync(_context, userId);

            if (!directionIds.Any() && !divisionIds.Any())
            {
                return new List<User>();
            }

            var query = _dbSet.AsQueryable();

            query = query.Where(u =>
                (directionIds.Any() &&
                    ((u.DirectionId != null && directionIds.Contains(u.DirectionId)) ||
                     (u.Division != null && u.Division.DirectionId != null && directionIds.Contains(u.Division.DirectionId)))) ||
                (divisionIds.Any() && u.DivisionId != null && divisionIds.Contains(u.DivisionId)));

            return await query
                .Include(d => d.Direction)
                .Include(u => u.Division)
                .Include(u => u.ProjectAccesses)
                .Include(u => u.Permissions)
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

        public async Task<IEnumerable<User>> GetUsersWithAccessToProjectAsync(string projectId)
        {
            var project = await _context.Projects.Where(p => p.Id == projectId).Select(u => new { u.DirectionId, u.DivisionId }).FirstOrDefaultAsync();
            if(project == null)
            {
                throw new KeyNotFoundException($"Project with id {projectId} not found");
            }

            var usersIds = await _context.UserProjectAccess
                .Where(u => u.DirectionId == project.DirectionId && (u.DivisionId == project.DivisionId || u.DivisionId == null))
                .ToListAsync();            

            var users = await _dbSet
                .Where(u => usersIds.Select(upa => upa.UserId).Contains(u.Id))
                .Include(d => d.Direction)
                .Include(u => u.Division)                    
                .ToListAsync();
                
            return users;
        }
    }
}
