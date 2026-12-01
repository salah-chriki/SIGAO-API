using sigao.api.Models;

namespace sigao.api.Interfaces
{
    public interface IUserProjectAccessRepository : IRepository<UserProjectAccess>
    {
        Task<IEnumerable<UserProjectAccess>> GetByUserIdAsync(string userId);
        Task<UserProjectAccess?> GetByUserAndProjectAsync(string userId, string? directionId, string? divisionId);
        Task DeleteByUserIdAsync(string userId);
    }
}
