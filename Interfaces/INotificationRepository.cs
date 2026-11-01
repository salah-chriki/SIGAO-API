namespace sigao.api.Interfaces
{
    public interface INotificationRepository : IRepository<Notification>
    {
        Task<IEnumerable<Notification>> GetByUserAsync(string userId);
        Task<IEnumerable<Notification>> GetByProjectAsync(string projectId);
        Task<IEnumerable<Notification>> GetUnreadByUserAsync(string userId);
        Task MarkAsReadAsync(string id);
        Task MarkAllAsReadByUserAsync(string userId);
    }
}
