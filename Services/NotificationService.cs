using sigao.api.Utilities;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;

namespace sigao.api.Services
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _repository;
        private readonly IProjectRepository _projectRepository;
        private readonly IUserRepository _userRepository;

        /// <summary>The longest message the views send is a few hundred characters</summary>
        public const int MaxMessageLength = 2000;

        public NotificationService(
            INotificationRepository repository,
            IProjectRepository projectRepository,
            IUserRepository userRepository)
        {
            _repository = repository;
            _projectRepository = projectRepository;
            _userRepository = userRepository;
        }

        public async Task<IEnumerable<NotificationDto>> GetAllAsync()
        {
            var notifications = await _repository.GetAllAsync();
            return NotificationMapper.ToDtos(notifications);
        }

        public async Task<Notification?> GetByIdAsync(string id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<List<NotificationDto>> CreateAsync(NotificationDto notificationDto)
        {
            // Business logic validation
            if (string.IsNullOrWhiteSpace(notificationDto.ProjectId))
                throw new ArgumentException("Project ID is required");

            if (string.IsNullOrWhiteSpace(notificationDto.Message))
                throw new ArgumentException("Message is required");
            if (notificationDto.Message.Length > MaxMessageLength)
                throw new ArgumentException($"Message must not exceed {MaxMessageLength} characters");

            // Set default values
            notificationDto.IsRead = false;

            List<string> targetUserIds = [];

            if (!string.IsNullOrWhiteSpace(notificationDto.UserId))
            {
                // A named recipient must be able to open the dossier, as the role path below already requires: the
                // endpoint used to deliver any text, under the caller's name, to any account (security audit R3-02)
                var usersWithAccess = await _userRepository.GetUsersWithAccessToProjectAsync(notificationDto.ProjectId);
                if (!usersWithAccess.Any(u => u.Id == notificationDto.UserId))
                    throw new UnauthorizedAccessException("The recipient cannot access this project");
                targetUserIds.Add(notificationDto.UserId);
            }
            else if (!string.IsNullOrWhiteSpace(notificationDto.UserRole))
            {
                var usersWithAccess = await _userRepository.GetUsersWithAccessToProjectAsync(notificationDto.ProjectId);
                var usersWithRole = usersWithAccess.Where(u => u.Role == notificationDto.UserRole);

                foreach (var user in usersWithRole)
                {
                    targetUserIds.Add(user.Id);
                }
            }
            else
            {
                throw new ArgumentException("Either User ID or Actor Role must be provided for notification creation.");
            }

            // if (!targetUserIds.Any())
            // {
            //     throw new InvalidOperationException("No target users found for notification.");
            // }

            List<NotificationDto> createdNotifications = [];
            foreach (var userId in targetUserIds)
            {
                notificationDto.UserId = userId;
                Notification notification = NotificationMapper.ToModel(notificationDto);
                Notification notificationRes = await _repository.AddAsync(notification);
                createdNotifications.Add(NotificationMapper.ToDto(notificationRes));
            }
            return createdNotifications;
        }

        public async Task UpdateAsync(string id, Notification notification)
        {
            var existing = await _repository.GetByIdAsync(id) ?? throw new KeyNotFoundException($"Notification with id {id} not found");

            // Update properties
            // existing.UserId = notification.UserId;
            // existing.ActorName = notification.ActorName;
            // existing.ActorRole = notification.ActorRole;
            // existing.ProjectId = notification.ProjectId;
            // existing.ProjectName = notification.ProjectName;
            // existing.Message = notification.Message;
            existing.IsRead = notification.IsRead;

            await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(string id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Notification with id {id} not found");

            await _repository.DeleteAsync(id);
        }

        public async Task<IEnumerable<NotificationDto>> GetByUserAsync(string userId)
        {
            var notifications = await _repository.GetByUserAsync(userId);
            return NotificationMapper.ToDtos(notifications);
        }

        public async Task<IEnumerable<Notification>> GetByProjectAsync(string projectId)
        {
            return await _repository.GetByProjectAsync(projectId);
        }

        public async Task<IEnumerable<Notification>> GetUnreadByUserAsync(string userId)
        {
            return await _repository.GetUnreadByUserAsync(userId);
        }

        // Every notification of the user that is not tied to a project, or tied to one they can access. Only the DTO
        // columns are read: it used to load every notification as a tracked entity with its actor and project (perf/round-4).
        public async Task<IEnumerable<NotificationDto>> GetByUserWithProjectAccessAsync(string userId)
        {
            var accessible = await _projectRepository.GetAccessibleProjectIdsAsync(userId);
            var (visible, _, _) = await _repository.GetVisibleAsync(userId, accessible, limit: null);
            await AddProjectContextAsync(visible, await RoleOfAsync(userId));
            return visible;
        }

        // The header bell shows the latest few and the unread count; it used to download every notification ever received
        // (15 MB for a reviewer with 27,000) on each refresh to do that (perf/round-4)
        public async Task<NotificationFeedDto> GetFeedAsync(string userId, int limit)
        {
            var accessible = await _projectRepository.GetAccessibleProjectIdsAsync(userId);
            var (items, total, unread) = await _repository.GetVisibleAsync(userId, accessible, limit);
            var role = await RoleOfAsync(userId);
            await AddProjectContextAsync(items, role);
            // « À vous » notifications whose turn is over are no longer something to read: out of the badge's count
            var unreadTurns = (await _repository.GetUnreadTurnsAsync(userId)).Where(t => accessible.Contains(t.ProjectId)).ToList();
            var passed = 0;
            if (role != null && unreadTurns.Count > 0)
            {
                var context = await _projectRepository.GetNotificationContextAsync(unreadTurns.Select(t => t.ProjectId));
                passed = unreadTurns.Count(t => context.TryGetValue(t.ProjectId, out var project)
                    && NotificationTurns.IsPassed(t.Message, role, project.Pending));
            }
            return new NotificationFeedDto { Items = items, Total = total, UnreadCount = Math.Max(0, unread - passed) };
        }

        private async Task<string?> RoleOfAsync(string userId) => (await _userRepository.GetByIdAsync(userId))?.Role;

        private async Task AddProjectContextAsync(List<NotificationDto> visible, string? role)
        {
            // The dossier as it is now: its stage, its title (the DTOs were mapped before any DAO was loaded, so
            // ProjectName came back empty), and whether an action was recorded after the notification, in which case
            // the task it announced may already be done (one grouped query, not the project graph)
            var context = await _projectRepository.GetNotificationContextAsync(
                visible.Where(n => !string.IsNullOrEmpty(n.ProjectId)).Select(n => n.ProjectId));
            foreach (var notification in visible)
            {
                if (string.IsNullOrEmpty(notification.ProjectId) ||
                    !context.TryGetValue(notification.ProjectId, out var project))
                {
                    continue;
                }

                notification.ProjectStage = project.Stage;
                if (string.IsNullOrEmpty(notification.ProjectName)) notification.ProjectName = project.Title;
                notification.ProjectChangedSince = project.LastRecordedAt is DateTime last && last > notification.CreatedAt;
                notification.TurnPassed = NotificationTurns.IsPassed(notification.Message, role, project.Pending);
            }
        }

        // The unread subset of my-notifications. It used to return the notification entities themselves, after
        // loading the user's whole project graph into the same context to check access, so each notification
        // serialised its project with DAO, lots, bids and history: 585 MB for a busy SM (perf/fixes/LOG.md).
        public async Task<IEnumerable<NotificationDto>> GetUnreadByUserWithProjectAccessAsync(string userId)
        {
            var notifications = await GetByUserWithProjectAccessAsync(userId);
            return notifications.Where(n => !n.IsRead);
        }

        public async Task MarkAsReadAsync(string id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Notification with id {id} not found");

            await _repository.MarkAsReadAsync(id);
        }

        public async Task MarkAllAsReadByUserAsync(string userId)
        {
            await _repository.MarkAllAsReadByUserAsync(userId);
        }
    }
}
