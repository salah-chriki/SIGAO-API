namespace sigao.api.Interfaces
{
    public interface IProjectHistoryRepository : IRepository<ProjectHistory>
    {
        Task<IEnumerable<ProjectHistory>> GetByProjectAsync(string projectId);
    }
}