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
        /// <summary>The ids of the projects a non-admin user may access (their direction/division access rows).</summary>
        Task<HashSet<string>> GetAccessibleProjectIdsAsync(string userId);
        /// <summary>The project a project, DAO or market id belongs to; null when there is none.</summary>
        Task<string?> ResolveProjectIdAsync(string projectDaoOrMarketId);
        Task<ProjectDto?> GetByIdAsync(string id);
        Task<ProjectDto> CreateAsync(Project project);
        Task UpdateAsync(string id, ProjectDto projectDto, string? currentUserId);
        // scopeUserId: null for Admin; the title of a DAO outside that user's scope is not given
        Task<ReferenceCheckDto> CheckReferenceAsync(string kind, string reference, string? excludeId, string? scopeUserId);
        Task DeleteAsync(string id);
        Task<IEnumerable<ProjectDto>> GetByProjectMasterAsync(string projectMasterId);
        Task<IEnumerable<ProjectDto>> GetByInitiatorAsync(string initiatorId);
        Task<IEnumerable<ProjectDto>> GetByStageAsync(string stage);
        Task<ProjectDto?> GetWithDetailsAsync(string id);
        Task<IEnumerable<ProjectSummaryDto>> GetProjectsSummaryAsync(string? userId = null);
        Task<ProjectSummaryPageDto> GetProjectsSummaryPageAsync(string? userId, ProjectSummaryQuery query);
        /// <summary>The dossier's journey and where it stands now (DossierHoldService).</summary>
        Task<JourneyDto?> GetJourneyAsync(string id);
        Task<ProjectSummaryFacetsDto> GetProjectsSummaryFacetsAsync(string? userId);
        Task<List<PendingActionProjectDto>> GetPendingActionProjectsAsync(string? userId);
        Task<List<DashboardProjectDto>> GetDashboardProjectsAsync(string? userId);
        /// <param name="scopeUserId">null = every project (Admin); otherwise only those this user can access</param>
        Task<List<DelayReportRowDto>> GetDelayReportRowsAsync(string? scopeUserId);
        Task<IEnumerable<DirectionDaoSummaryDto>> GetDirectionDaoSummaryAsync(string directionId);
        Task<DaoDetailSummaryDto?> GetDaoDetailSummaryAsync(string id);
        /// <param name="directionId">The direction whose divisions are counted</param>
        /// <param name="divisionId">The division to count, or "all"</param>
        /// <param name="scopeUserId">null = every project (Admin); otherwise only those this user can access</param>
        Task<ProcessOverviewSummaryDto> GetProcessOverviewSummaryAsync(string directionId, string divisionId, string? scopeUserId = null);
        Task<IEnumerable<ProjectHistoryDto>> GetRecentHistory(int limit = 5, string? userId = null, string? directionId = null);
        Task<int> DeleteHistoryForStage(string projectId, string stage);
        Task FixDirectionAndDivisionIdAsync();
        Task<ProjectDto> CreateWithDocumentsAsync(Project project, IFormFileCollection files, string[]? documentCategories = null);
    }
}
