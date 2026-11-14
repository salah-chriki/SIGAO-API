using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Interfaces
{
    public interface IProjectRepository : IRepository<Project>
    {
        Task<IEnumerable<ProjectKpiDto>> GetProjectsForKpis();
        /// <summary>The KPI rows of the projects the user can access (GET /projects/kpis for every role but Admin)</summary>
        Task<List<ProjectKpiDto>> GetProjectsForKpisInScopeAsync(string userId);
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
        /// <summary>
        /// The same scope as GetAccessibleProjectIdsAsync as a query (a SQL sub-select, nothing read yet), to filter
        /// other tables in the database instead of loading the ids; null when the user has no access at all.
        /// </summary>
        Task<IQueryable<string>?> GetAccessibleProjectIdsQueryAsync(string userId);
        // The latest history events, newest first: every project's for userId null, else the ones of the projects the
        // user can access; directionId (optional) keeps the events of that direction's projects
        Task<List<ProjectHistory>> GetRecentHistoryAsync(int limit, string? userId, string? directionId);
        Task<string?> ResolveProjectIdAsync(string projectDaoOrMarketId);
        Task<List<ProjectSummaryRow>> GetSummaryRowsAsync(string? userId);
        Task<List<PendingActionProjectDto>> GetPendingActionProjectsAsync(string? userId);
        // The /daos follow-up filters' inputs: the DAOs sent back with remarks, and the markets of the given DAOs
        Task<HashSet<string>> GetDaoIdsWithRevisionsAsync();
        Task<Dictionary<string, List<DashboardMarketDto>>> GetMarketsByDaoAsync(List<string> daoIds);
        /// <summary>Per project, the date of its latest history event that counts as activity (draft saves don't)</summary>
        Task<Dictionary<string, DateTime>> GetLastActivityAsync(List<string> projectIds);
        Task<List<DashboardProjectDto>> GetDashboardProjectsAsync(string? userId, string? onlyProjectId = null);
        /// <summary>The rows of /reports/delais; userId null = every project (Admin)</summary>
        Task<List<DelayReportRowDto>> GetDelayReportRowsAsync(string? userId);
        Task LoadDaosAsync(IEnumerable<string> projectIds);
        /// <summary>
        /// Per project, its DAO's current stage and title, and when the server last recorded an action on it (draft
        /// saves excluded): what a notification needs to say whether the dossier has moved on since it was sent.
        /// </summary>
        Task<Dictionary<string, ProjectNotificationContext>> GetNotificationContextAsync(IEnumerable<string> projectIds);
    }
}
