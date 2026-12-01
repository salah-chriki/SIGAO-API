namespace sigao.api.Interfaces
{
    public interface IProjectMasterRepository : IRepository<ProjectMaster>
    {
        Task<IEnumerable<ProjectMaster>> GetByDirectionAsync(string directionId);
        Task<IEnumerable<ProjectMaster>> GetByDivisionAsync(string divisionId);
        Task<ProjectMaster?> GetByIdentifierAsync(string identifier);
        Task<IEnumerable<ProjectMaster>> GetAllWithProjectsAsync();
        Task<IEnumerable<ProjectMaster>> GetByUserAccessAsync(string userId);
    }
}
