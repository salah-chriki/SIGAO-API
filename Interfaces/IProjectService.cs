using Microsoft.AspNetCore.Http;
using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Interfaces
{
    public interface IProjectService
    {
        Task<IEnumerable<ProjectDto>> GetAllAsync(string? userId = null);
        Task<IEnumerable<ProjectKpiDto>> GetProjectsForKpis(string? userId = null);
        Task<ProjectDto?> GetInListScopeAsync(string id, string? userId);
        Task<bool> ExistsAsync(string id);
        Task<ProjectDto?> GetByIdAsync(string id);
        Task<ProjectDto> CreateAsync(Project project);
        Task UpdateAsync(string id, ProjectDto projectDto, string? currentUserId);
        Task<ReferenceCheckDto> CheckReferenceAsync(string kind, string reference, string? excludeId);
        Task DeleteAsync(string id);
        Task<IEnumerable<ProjectDto>> GetByProjectMasterAsync(string projectMasterId);
        Task<IEnumerable<ProjectDto>> GetByInitiatorAsync(string initiatorId);
        Task<IEnumerable<ProjectDto>> GetByStageAsync(string stage);
        Task<ProjectDto?> GetWithDetailsAsync(string id);
        Task<IEnumerable<ProjectSummaryDto>> GetProjectsSummaryAsync(string? userId = null);
        Task<ProjectSummaryPageDto> GetProjectsSummaryPageAsync(string? userId, ProjectSummaryQuery query);
        Task<ProjectSummaryFacetsDto> GetProjectsSummaryFacetsAsync(string? userId);
        Task<List<PendingActionProjectDto>> GetPendingActionProjectsAsync(string? userId);
        Task<IEnumerable<DirectionDaoSummaryDto>> GetDirectionDaoSummaryAsync(string directionId);
        Task<DaoDetailSummaryDto?> GetDaoDetailSummaryAsync(string id);
        Task<ProcessOverviewSummaryDto> GetProcessOverviewSummaryAsync(string directionId, string divisionId);
        Task<IEnumerable<ProjectHistoryDto>> GetRecentHistory(int limit = 5, string? userId = null);
        Task<int> DeleteHistoryForStage(string projectId, string stage);
        Task FixDirectionAndDivisionIdAsync();
        Task<ProjectDto> CreateWithDocumentsAsync(Project project, IFormFileCollection files, string[]? documentCategories = null);
    }
}
