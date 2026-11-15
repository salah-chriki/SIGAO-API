namespace sigao.api.Interfaces
{
    public interface INotificationRepository : IRepository<Notification>
    {
        Task<IEnumerable<Notification>> GetByUserAsync(string userId);
        Task<IEnumerable<Notification>> GetByProjectAsync(string projectId);
        Task<IEnumerable<Notification>> GetUnreadByUserAsync(string userId);
        Task MarkAsReadAsync(string id);
        Task MarkAllAsReadByUserAsync(string userId);
        /// <summary>The user's notifications without a project or on an accessible one, newest first, at most `limit`</summary>
        /// <summary>…all of them (limit null) or the `limit` latest, with the total and unread counts of all of them</summary>
        Task<(List<sigao.api.DTOs.NotificationDto> Items, int Total, int Unread)> GetVisibleAsync(
            string userId, IReadOnlySet<string> accessibleProjectIds, int? limit);
        /// <summary>The project and message of each unread « À vous : … » notification of the user</summary>
        Task<List<(string ProjectId, string Message)>> GetUnreadTurnsAsync(string userId);
    }
}
