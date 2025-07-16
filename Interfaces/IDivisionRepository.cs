namespace sigao.api.Interfaces
{
    public interface IDivisionRepository : IRepository<Division>
    {
        Task<IEnumerable<Division>> GetByDirectionAsync(string directionId);
        Task<Division?> GetByAbbreviationAsync(string abbreviation);
        Task<Division?> GetWithUsersAsync(string id);
        Task<Division?> GetWithDirectionAsync(string id);
    }
}