namespace sigao.api.Interfaces
{
    public interface IDirectionRepository : IRepository<Direction>
    {
        Task<Direction?> GetByAbbreviationAsync(string abbreviation);
        Task<Direction?> GetWithDivisionsAsync(string id);
        Task<Direction?> GetWithUsersAsync(string id);
        Task<IEnumerable<Direction>> GetByUserAccessAsync(string userId);
    }
}
