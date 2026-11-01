namespace sigao.api.Interfaces
{
    public interface IDirectionService
    {
        Task<IEnumerable<Direction>> GetAllAsync(string? userId = null);
        Task<Direction?> GetByIdAsync(string id);
        Task<Direction> CreateAsync(Direction direction);
        Task UpdateAsync(string id, Direction direction);
        Task DeleteAsync(string id);
        Task<Direction?> GetByAbbreviationAsync(string abbreviation);
        Task<Direction?> GetWithDivisionsAsync(string id);
        Task<Direction?> GetWithUsersAsync(string id);
    }
}
