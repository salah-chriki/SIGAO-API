using Microsoft.AspNetCore.Http;
using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Interfaces
{
    public interface IProjectService
    {
        Task<IEnumerable<ProjectDto>> GetAllAsync();
        Task<IEnumerable<ProjectKpiDto>> GetProjectsForKpis();
        Task<ProjectDto?> GetByIdAsync(string id);
        Task<ProjectDto> CreateAsync(Project project);
        Task UpdateAsync(string id, ProjectDto projectDto);
        Task DeleteAsync(string id);
        Task<IEnumerable<ProjectDto>> GetByProjectMasterAsync(string projectMasterId);
        Task<IEnumerable<ProjectDto>> GetByInitiatorAsync(string initiatorId);
        Task<IEnumerable<ProjectDto>> GetByStageAsync(string stage);
        Task<ProjectDto?> GetWithDetailsAsync(string id);
        Task<IEnumerable<ProjectSummaryDto>> GetProjectsSummaryAsync();
        Task<IEnumerable<ProjectSummaryDto>> GetProjectsSummaryForUserAsync(string userId);
        Task<IEnumerable<DirectionDaoSummaryDto>> GetDirectionDaoSummaryAsync(string directionId);
        Task<DaoDetailSummaryDto?> GetDaoDetailSummaryAsync(string id);
        Task<ProcessOverviewSummaryDto> GetProcessOverviewSummaryAsync(string directionId, string divisionId);
        Task<IEnumerable<ProjectHistoryDto>> GetRecentHistory(int limit = 5);
        Task FixDirectionAndDivisionIdAsync();
        Task<ProjectDto> CreateWithDocumentsAsync(Project project, IEnumerable<CreateDocumentRequest> documentRequests);
        Task<ProjectDto> CreateWithDocumentsAsync(Project project, IFormFileCollection files, string[]? documentCategories = null);
    }
}
