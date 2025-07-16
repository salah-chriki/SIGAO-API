namespace sigao.api.Interfaces
{
    public interface IProjectService
    {
        Task<IEnumerable<Project>> GetAllAsync();
        Task<Project?> GetByIdAsync(string id);
        Task<Project> CreateAsync(Project project);
        Task UpdateAsync(string id, Project project);
        Task DeleteAsync(string id);
        Task<IEnumerable<Project>> GetByProjectMasterAsync(string projectMasterId);
        Task<IEnumerable<Project>> GetByInitiatorAsync(string initiatorId);
        Task<IEnumerable<Project>> GetByStageAsync(string stage);
        Task<Project?> GetWithDetailsAsync(string id);
    }
}