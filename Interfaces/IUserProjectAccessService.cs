using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Interfaces
{
    public interface IUserProjectAccessService
    {
        Task<IEnumerable<UserProjectAccessDto>> GetByUserIdAsync(string userId);
        Task<UserProjectAccessDto> CreateAsync(UserProjectAccess userProjectAccess);
        Task DeleteByUserIdAsync(string userId);
        Task SyncUserProjectAccessAsync(string userId, IEnumerable<UserProjectAccessDto> projectAccesses);
    }
}
