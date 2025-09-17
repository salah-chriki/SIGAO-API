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

            // Set default values
            notificationDto.IsRead = false;

            List<string> targetUserIds = new List<string>();

            if (!string.IsNullOrWhiteSpace(notificationDto.UserId))
            {
                targetUserIds.Add(notificationDto.UserId);
            }
            else if (!string.IsNullOrWhiteSpace(notificationDto.UserRole))
            {
                var project = await _projectRepository.GetByIdAsync(notificationDto.ProjectId);
                if (project == null)
                {
                    throw new KeyNotFoundException($"Project with ID {notificationDto.ProjectId} not found.");
                }

                var usersWithRole = await _userRepository.GetUsersByRoleAndDirectionAsync(notificationDto.UserRole, project.DirectionId);

                foreach (var user in usersWithRole)
                {
                    if (user.DivisionId == null || user.DivisionId == project.DivisionId)
                    {
                        targetUserIds.Add(user.Id);
                    }
                }
            }
            else
            {
                throw new ArgumentException("Either User ID or Actor Role must be provided for notification creation.");
            }

            if (!targetUserIds.Any())
            {
                throw new InvalidOperationException("No target users found for notification.");
            }

            List<NotificationDto> createdNotifications = new List<NotificationDto>();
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
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Notification with id {id} not found");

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

        public async Task<IEnumerable<NotificationDto>> GetByUserWithProjectAccessAsync(string userId)
        {
            // Get user's notifications
            var notifications = await GetByUserAsync(userId);

            // Get projects the user has access to
            var accessibleProjects = await _projectRepository.GetByUserAccessAsync(userId);
            var accessibleProjectIds = accessibleProjects.Select(p => p.Id).ToHashSet();

            // Filter notifications by accessible projects
            return notifications.Where(n => 
                n.ProjectId == null || // Keep notifications not tied to any project
                accessibleProjectIds.Contains(n.ProjectId)
            );
        }

        public async Task<IEnumerable<Notification>> GetUnreadByUserWithProjectAccessAsync(string userId)
        {
            // Get user's unread notifications
            var notifications = await GetUnreadByUserAsync(userId);

            // Get projects the user has access to
            var accessibleProjects = await _projectRepository.GetByUserAccessAsync(userId);
            var accessibleProjectIds = accessibleProjects.Select(p => p.Id).ToHashSet();

            // Filter notifications by accessible projects
            return notifications.Where(n => 
                n.ProjectId == null || // Keep notifications not tied to any project
                accessibleProjectIds.Contains(n.ProjectId)
            );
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
