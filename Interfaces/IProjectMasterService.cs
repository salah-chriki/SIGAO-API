namespace sigao.api.Interfaces
{
    public interface IProjectMasterService
    {
        Task<IEnumerable<ProjectMaster>> GetAllAsync();
        Task<ProjectMaster?> GetByIdAsync(string id);
        Task<ProjectMaster> CreateAsync(ProjectMaster projectMaster);
        Task UpdateAsync(string id, ProjectMaster projectMaster);
        Task DeleteAsync(string id);
        Task<IEnumerable<ProjectMaster>> GetByDirectionAsync(string directionId);
        Task<IEnumerable<ProjectMaster>> GetByDivisionAsync(string divisionId);
    }
}