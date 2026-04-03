namespace sigao.api.Interfaces
{
    public interface IUserRepository : IRepository<User>
    {
        Task<User?> GetByEmailAsync(string email);
        Task<User?> GetByEmailWithDetailsAsync(string email);
        Task<IEnumerable<User>> GetByDirectionAsync(string directionId);
        Task<IEnumerable<User>> GetByDivisionAsync(string divisionId);
        Task<IEnumerable<User>> GetActiveUsersAsync();
        Task<User?> GetByIdWithDetailsAsync(string id);
        Task<IEnumerable<User>> GetAllWithDetailsAsync();
        Task<IEnumerable<User>> GetAllWithDetailsByUserAccessAsync(string userId);
        Task FillDirectionIdInUsersAsync();
        Task<IEnumerable<User>> GetUsersByRoleAndDirectionAsync(string role, string? directionId);
        Task<IEnumerable<User>> GetUsersWithAccessToProjectAsync(string projectId);
    }
}
