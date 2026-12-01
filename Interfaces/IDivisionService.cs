namespace sigao.api.Interfaces
{
    public interface IDivisionService
    {
        Task<IEnumerable<Division>> GetAllAsync(string? userId = null);
        Task<Division?> GetByIdAsync(string id);
        Task<Division> CreateAsync(Division division);
        Task UpdateAsync(string id, Division division);
        Task DeleteAsync(string id);
        Task<IEnumerable<Division>> GetByDirectionAsync(string directionId);
        Task<Division?> GetByAbbreviationAsync(string abbreviation);
        Task<Division?> GetWithUsersAsync(string id);
    }
}
