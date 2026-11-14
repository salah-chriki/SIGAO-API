using sigao.api.DTOs;

namespace sigao.api.Interfaces
{
    public interface INotificationService
    {
        Task<IEnumerable<NotificationDto>> GetAllAsync();
        Task<Notification?> GetByIdAsync(string id);
        Task<List<NotificationDto>> CreateAsync(NotificationDto notificationDto);
        Task UpdateAsync(string id, Notification notification);
        Task DeleteAsync(string id);
        Task<IEnumerable<NotificationDto>> GetByUserAsync(string userId);
        Task<IEnumerable<NotificationDto>> GetByUserWithProjectAccessAsync(string userId);
        /// <summary>The bell: the `limit` latest of GetByUserWithProjectAccessAsync, with the counts of all of them</summary>
        Task<NotificationFeedDto> GetFeedAsync(string userId, int limit);
        Task<IEnumerable<Notification>> GetByProjectAsync(string projectId);
        Task<IEnumerable<Notification>> GetUnreadByUserAsync(string userId);
        Task<IEnumerable<NotificationDto>> GetUnreadByUserWithProjectAccessAsync(string userId);
        Task MarkAsReadAsync(string id);
        Task MarkAllAsReadByUserAsync(string userId);
    }
}
