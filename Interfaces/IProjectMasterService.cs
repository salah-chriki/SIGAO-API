using sigao.api.DTOs;

namespace sigao.api.Interfaces
{
    public interface IProjectMasterService
    {
        Task<IEnumerable<ProjectMasterDto>> GetAllAsync(string? userId = null);
        // One filtered page of the same list as GetAllAsync(userId)
        Task<PagedResultDto<ProjectMasterDto>> GetPageAsync(string? userId, ProjectMasterPageQuery query);
        Task<ProjectMasterDto?> GetByIdAsync(string id);
        Task<ProjectMasterDto> CreateAsync(ProjectMaster projectMaster);
        Task UpdateAsync(string id, ProjectMaster projectMaster);
        Task DeleteAsync(string id);
        Task<IEnumerable<ProjectMasterDto>> GetByDirectionAsync(string directionId);
        Task<IEnumerable<ProjectMasterDto>> GetByDivisionAsync(string divisionId);
        Task<IEnumerable<ProjectMasterSummaryDto>> GetProjectMasterSummaryAsync();
        // Use GetAllAsync(userId) for per-user results
    }
}
