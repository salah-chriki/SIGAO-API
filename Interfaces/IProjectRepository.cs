using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Interfaces
{
    public interface IProjectRepository : IRepository<Project>
    {
        Task<IEnumerable<ProjectKpiDto>> GetProjectsForKpis();
        Task<IEnumerable<Project>> GetByProjectMasterAsync(string projectMasterId);
        Task<IEnumerable<Project>> GetByInitiatorAsync(string initiatorId);
        Task<IEnumerable<Project>> GetByDivisionAsync(string divisionId);
        Task<IEnumerable<Project>> GetByDirectionAsync(string directionId);
        Task<IEnumerable<Project>> GetByStageAsync(string stage);
        Task<Project?> GetWithDetailsAsync(string id);
        Task<IEnumerable<Project>> GetByDirectionAndDivisionAsync(string directionId, string divisionId);
        Task<IEnumerable<Project>> GetByUserAccessAsync(string userId);
        Task<Project?> GetInListScopeAsync(string id, string? userId);
        Task<HashSet<string>> GetAccessibleProjectIdsAsync(string userId);
        Task<string?> ResolveProjectIdAsync(string projectDaoOrMarketId);
        Task<List<ProjectSummaryRow>> GetSummaryRowsAsync(string? userId);
        Task<List<PendingActionProjectDto>> GetPendingActionProjectsAsync(string? userId);
        Task<List<DashboardProjectDto>> GetDashboardProjectsAsync(string? userId);
        Task LoadDaosAsync(IEnumerable<string> projectIds);
    }
}
