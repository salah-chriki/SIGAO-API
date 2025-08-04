using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;

namespace sigao.api.Repositories
{
    public class NotificationRepository : Repository<Notification>, INotificationRepository
    {
        public NotificationRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Notification>> GetByUserAsync(string userId)
        {
            return await _dbSet
                .Include(n => n.Actor)
                .Include(n => n.Project)
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Notification>> GetByProjectAsync(string projectId)
        {
            return await _dbSet
                .Include(n => n.User)
                .Include(n => n.Project)
                .Where(n => n.ProjectId == projectId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Notification>> GetUnreadByUserAsync(string userId)
        {
            return await _dbSet
                .Include(n => n.User)
                .Include(n => n.Project)
                .Where(n => n.UserId == userId && !n.IsRead)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public async Task MarkAsReadAsync(string id)
        {
            var notification = await _dbSet.FindAsync(id);
            if (notification != null)
            {
                notification.IsRead = true;
                await _context.SaveChangesAsync();
            }
        }

        public async Task MarkAllAsReadByUserAsync(string userId)
        {
            var notifications = await _dbSet
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();
        }

        public override async Task<IEnumerable<Notification>> GetAllAsync()
        {
            return await _dbSet
                .Include(n => n.Actor)            
                .Include(n => n.Project)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public override async Task<Notification?> GetByIdAsync(string id)
        {
            return await _dbSet
                .Include(n => n.User)
                .Include(n => n.Project)
                .FirstOrDefaultAsync(n => n.Id == id);
        }
    }
}