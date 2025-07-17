using sigao.api.Interfaces;

namespace sigao.api.Services
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _repository;

        public NotificationService(INotificationRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Notification>> GetAllAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<Notification?> GetByIdAsync(string id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Notification> CreateAsync(Notification notification)
        {
            // Business logic validation
            if (string.IsNullOrWhiteSpace(notification.UserId))
                throw new ArgumentException("User ID is required");

            if (string.IsNullOrWhiteSpace(notification.ProjectId))
                throw new ArgumentException("Project ID is required");

            if (string.IsNullOrWhiteSpace(notification.Message))
                throw new ArgumentException("Message is required");

            // if (string.IsNullOrWhiteSpace(notification.ActorName))
            //     throw new ArgumentException("Actor name is required");

            // Set default values
            notification.IsRead = false;

            return await _repository.AddAsync(notification);
        }

        public async Task UpdateAsync(string id, Notification notification)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Notification with id {id} not found");

            // Update properties
            existing.UserId = notification.UserId;
            // existing.ActorName = notification.ActorName;
            // existing.ActorRole = notification.ActorRole;
            existing.ProjectId = notification.ProjectId;
            // existing.ProjectName = notification.ProjectName;
            existing.Message = notification.Message;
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

        public async Task<IEnumerable<Notification>> GetByUserAsync(string userId)
        {
            return await _repository.GetByUserAsync(userId);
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