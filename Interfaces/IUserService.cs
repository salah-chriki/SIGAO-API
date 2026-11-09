
using sigao.api.DTOs;

namespace sigao.api.Interfaces
{
    public interface IUserService
    {
        Task<IEnumerable<UserDto>> GetAllAsync();
        Task<UserDto?> GetByIdAsync(string id);
        Task<UserDto> CreateAsync(CreateUserRequest createUserRequest);
        Task UpdateAsync(string id, User user);
        Task UpdateAsync(string id, UpdateUserRequest updateUserRequest, bool callerIsAdmin);
        Task DeleteAsync(string id);
        Task<UserDto?> GetByEmailAsync(string email);
        Task<IEnumerable<UserDto>> GetActiveUsersAsync();
        Task<UserDto?> GetByIdWithDetailsAsync(string id);
        Task<IEnumerable<UserDto>> GetAllWithDetailsAsync();
        Task<IEnumerable<UserDto>> GetAllWithDetailsByUserAccessAsync(string userId);
        // One filtered page of the same list: every user for a null userId, otherwise the ones that user can reach
        Task<PagedResultDto<UserListItemDto>> GetPageAsync(string? userId, UserPageQuery query);
        Task FillDirectionIdInUsersAsync();
        Task<IEnumerable<UserDto>> GetUsersWithAccessToProjectAsync(string projectId);
    }
}
