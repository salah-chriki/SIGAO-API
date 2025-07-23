using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;

namespace sigao.api.Services
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _repository;

        public NotificationService(INotificationRepository repository)
        {
            _repository = repository;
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

        public async Task<NotificationDto> CreateAsync(NotificationDto notificationDto)
        {
            // Business logic validation
            if (string.IsNullOrWhiteSpace(notificationDto.UserId))
                throw new ArgumentException("User ID is required");

            if (string.IsNullOrWhiteSpace(notificationDto.ProjectId))
                throw new ArgumentException("Project ID is required");

            if (string.IsNullOrWhiteSpace(notificationDto.Message))
                throw new ArgumentException("Message is required");

            // if (string.IsNullOrWhiteSpace(notification.ActorName))
            //     throw new ArgumentException("Actor name is required");

            // Set default values
            notificationDto.IsRead = false;
            Notification notification = NotificationMapper.ToModel(notificationDto);

            Notification notificationRes= await _repository.AddAsync(notification);
            return NotificationMapper.ToDto(notificationRes);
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