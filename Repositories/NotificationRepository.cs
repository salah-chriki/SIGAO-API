using sigao.api.Utilities;
using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;
using sigao.api.DTOs;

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

        // One UPDATE in the database. It used to load every unread notification as a tracked entity and save them one
        // statement each: a busy reviewer with 27,000 unread notifications waited seconds (perf/round-4).
        public async Task MarkAllAsReadByUserAsync(string userId)
        {
            await _dbSet
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        }

        // The user's notifications that are not tied to a project or tied to one of `accessibleProjectIds`, newest first:
        // all of them (limit null) or the `limit` latest, with the total and unread counts of all of them. Content is
        // mapped as NotificationMapper.ToDto did; ProjectName stays empty (the mapper read Project.Dao.Title, never loaded
        // on this path): the service fills it from the dossier.
        // The access filter runs here on narrow rows (id, project, read flag, date: index-only reads): as SQL (an IN list
        // or a scope sub-select OR-ed with "no project") the plans re-read the list per row, up to 5x slower (perf/round-4).
        public async Task<(List<NotificationDto> Items, int Total, int Unread)> GetVisibleAsync(
            string userId, IReadOnlySet<string> accessibleProjectIds, int? limit)
        {
            bool Visible(string? projectId) => string.IsNullOrEmpty(projectId) || accessibleProjectIds.Contains(projectId);

            if (limit is not > 0)
            {
                var all = (await Dtos(_dbSet.Where(n => n.UserId == userId)).ToListAsync())
                    .Where(n => Visible(n.ProjectId))
                    .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id, StringComparer.Ordinal)
                    .ToList();
                return (all, all.Count, all.Count(n => !n.IsRead));
            }

            var heads = (await _dbSet.AsNoTracking()
                    .Where(n => n.UserId == userId)
                    .Select(n => new { n.Id, n.ProjectId, n.IsRead, n.CreatedAt })
                    .ToListAsync())
                .Where(n => Visible(n.ProjectId))
                .ToList();
            var pageIds = heads
                .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id, StringComparer.Ordinal)
                .Take(limit.Value)
                .Select(n => n.Id)
                .ToList();
            var page = await Dtos(_dbSet.Where(n => pageIds.Contains(n.Id))).ToListAsync();
            var order = pageIds.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);
            return (page.OrderBy(n => order[n.Id]).ToList(), heads.Count, heads.Count(n => !n.IsRead));
        }

        public async Task<List<(string ProjectId, string Message)>> GetUnreadTurnsAsync(string userId) =>
            [.. (await _dbSet.AsNoTracking()
                    .Where(n => n.UserId == userId && !n.IsRead && n.ProjectId != null
                        && n.Message.StartsWith(NotificationTurns.Prefix))
                    .Select(n => new { n.ProjectId, n.Message })
                    .ToListAsync())
                .Select(n => (n.ProjectId!, n.Message))];

        private static IQueryable<NotificationDto> Dtos(IQueryable<Notification> notifications) =>
            notifications.AsNoTracking().Select(n => new NotificationDto
            {
                Id = n.Id,
                UserId = n.UserId ?? string.Empty,
                ActorName = n.Actor != null ? n.Actor.FullName : string.Empty,
                ActorRole = n.Actor != null ? n.Actor.Role : string.Empty,
                ActorId = n.ActorId ?? string.Empty,
                ProjectId = n.ProjectId ?? string.Empty,
                ProjectName = string.Empty,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt,
            });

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
