using Serilog;
using sigao.api.Core.Interfaces;
using sigao.api.Core.Services;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;
using sigao.api.Models;

namespace sigao.api.Services
{
    public class ProjectService : IProjectService
    {
        private readonly IProjectRepository _repository;
        private readonly IProjectPropertiesService _propertiesService;
        private readonly IProjectHistoryService _historyService;
        private readonly IBidService _bidService;
        private readonly ILogger<ProjectService> _logger;

        public ProjectService(
            IProjectRepository repository,
            IProjectPropertiesService propertiesService,
            IProjectHistoryService historyService,
            IBidService bidService,
            ILogger<ProjectService> logger
        )
        {
            _repository = repository;
            _propertiesService = propertiesService;
            _historyService = historyService;
            _bidService = bidService;
            _logger = logger;
        }

        public async Task<IEnumerable<ProjectDto>> GetAllAsync(string? userId = null)
        {
            try
            {
                IEnumerable<Project> projects;
                if (string.IsNullOrWhiteSpace(userId))
                    projects = await _repository.GetAllAsync();
                else
                    projects = await _repository.GetByUserAccessAsync(userId);

                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all projects");
                throw;
            }
        }

        public async Task<IEnumerable<ProjectKpiDto>> GetProjectsForKpis(string? userId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                {
                    var projects = await _repository.GetProjectsForKpis();
                    return projects;
                }

                var projectsForUser = await _repository.GetByUserAccessAsync(userId);
                return projectsForUser.Select(p => new ProjectKpiDto
                {
                    Id = p.Id,
                    DirectionId = p.ProjectMaster != null && p.ProjectMaster.Division != null ? p.ProjectMaster.Division.DirectionId : null,
                    Stage = p.Stage,
                    EstimatedBudget = p.Dao.EstimatedBudget,
                    RevisionsCount = p.Dao.Revisions.Count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve projects for KPIs");
                throw;
            }
        }

        public async Task<ProjectDto?> GetByIdAsync(string id)
        {
            try
            {
                var project = await _repository.GetByIdAsync(id);
                if (project == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found", id);
                    return null;
                }
                return ProjectMapper.ToDto(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get project {ProjectId}", id);
                throw;
            }
        }

        public async Task<ProjectDto> CreateAsync(Project project)
        {
            try
            {
                // Business logic validation
                if (string.IsNullOrWhiteSpace(project.Name))
                {
                    _logger.LogWarning("Attempt to create project with empty name");
                    throw new ArgumentException("Project name is required");
                }

                if (string.IsNullOrWhiteSpace(project.ProjectMasterId))
                {
                    _logger.LogWarning("Attempt to create project with empty ProjectMasterId");
                    throw new ArgumentException("Project Master ID is required");
                }
                if (string.IsNullOrWhiteSpace(project.InitiatorId))
                {
                    _logger.LogWarning("Attempt to create project with empty InitiatorId");
                    throw new ArgumentException("Initiator ID is required");
                }

                var created = await _repository.AddAsync(project);
                return ProjectMapper.ToDto(created);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create project {ProjectName}", project.Name);
                throw;
            }
        }

        public async Task UpdateAsync(string id, ProjectDto projectDto)
        {
            try
            {
                var existing = await _repository.GetWithDetailsAsync(id);
                if (existing == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found for update", id);
                    throw new KeyNotFoundException($"Project with id {id} not found");
                }

                _propertiesService.UpdateProjectProperties(existing, projectDto);
                _bidService.UpdateBids(existing, projectDto);
                await _historyService.UpdateProjectHistory(projectDto);
                await _repository.UpdateAsync(existing);
            }
            catch (Exception ex) when (ex is not KeyNotFoundException)
            {
                _logger.LogError(ex, "Failed to update project {ProjectId}", id);
                throw;
            }
        }

        public async Task DeleteAsync(string id)
        {
            try
            {
                var exists = await _repository.ExistsAsync(id);
                if (!exists)
                {
                    _logger.LogWarning("Project {ProjectId} not found for deletion", id);
                    throw new KeyNotFoundException($"Project with id {id} not found");
                }

                await _repository.DeleteAsync(id);
            }
            catch (Exception ex) when (ex is not KeyNotFoundException)
            {
                _logger.LogError(ex, "Failed to delete project {ProjectId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByProjectMasterAsync(string projectMasterId)
        {
            try
            {
                var projects = await _repository.GetByProjectMasterAsync(projectMasterId);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get projects for ProjectMaster {ProjectMasterId}",
                    projectMasterId
                );
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByInitiatorAsync(string initiatorId)
        {
            try
            {
                var projects = await _repository.GetByInitiatorAsync(initiatorId);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get projects for Initiator {InitiatorId}",
                    initiatorId
                );
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByStageAsync(string stage)
        {
            try
            {
                var projects = await _repository.GetByStageAsync(stage);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get projects for Stage {Stage}", stage);
                throw;
            }
        }

        public async Task<ProjectDto?> GetWithDetailsAsync(string id)
        {
            try
            {
                var project = await _repository.GetWithDetailsAsync(id);
                if (project == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found with details", id);
                    return null;
                }
                return ProjectMapper.ToDto(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get project details for {ProjectId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<ProjectSummaryDto>> GetProjectsSummaryAsync()
        {
            try
            {
                var projects = await _repository.GetAllAsync();
                return ProjectMapper.ToProjectSummaryDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve projects summary");
                throw;
            }
        }
        
        public async Task<IEnumerable<ProjectSummaryDto>> GetProjectsSummaryForUserAsync(string userId)
        {
            try
            {
                var projects = await _repository.GetByUserAccessAsync(userId);
                return ProjectMapper.ToProjectSummaryDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve projects summary for user {UserId}", userId);
                throw;
            }
        }

        public async Task<IEnumerable<DirectionDaoSummaryDto>> GetDirectionDaoSummaryAsync(
            string directionId
        )
        {
            try
            {
                var projects = await _repository.GetByDirectionAsync(directionId);
                return ProjectMapper.ToDirectionDaoSummaryDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve direction DAO summary for direction {DirectionId}",
                    directionId
                );
                throw;
            }
        }

        public async Task<DaoDetailSummaryDto?> GetDaoDetailSummaryAsync(string id)
        {
            try
            {
                var project = await _repository.GetWithDetailsAsync(id);
                if (project == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found for DAO detail summary", id);
                    return null;
                }
                return ProjectMapper.ToDaoDetailSummaryDto(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get DAO detail summary for project {ProjectId}",
                    id
                );
                throw;
            }
        }

        public async Task<ProcessOverviewSummaryDto> GetProcessOverviewSummaryAsync(
            string directionId,
            string divisionId
        )
        {
            try
            {
                var projects = await _repository.GetByDirectionAndDivisionAsync(
                    directionId,
                    divisionId
                );

                var stageCounts = projects
                    .GroupBy(p => p.Stage)
                    .ToDictionary(g => g.Key, g => g.Count());

                var totalBudget = projects.Sum(p => p.Dao.EstimatedBudget);

                // Calculate average processing time (simplified - you may need more complex logic)
                var completedProjects = projects.Where(p => p.Stage == "Completed").ToList();
                var averageProcessingTime = completedProjects.Any()
                    ? completedProjects.Average(p => (p.UpdatedAt - p.CreatedAt).TotalDays)
                    : 0;

                // Calculate delayed projects (simplified - projects older than 30 days in non-final stages)
                var delayedProjects = projects.Count(p =>
                    p.Stage != "Completed" && (DateTime.UtcNow - p.CreatedAt).TotalDays > 30
                );

                return new ProcessOverviewSummaryDto
                {
                    DirectionId = directionId,
                    DivisionId = divisionId,
                    StageCounts = stageCounts,
                    TotalProjects = projects.Count(),
                    TotalBudget = totalBudget,
                    AverageProcessingTime = averageProcessingTime,
                    DelayedProjects = delayedProjects,
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get process overview summary for direction {DirectionId} and division {DivisionId}",
                    directionId,
                    divisionId
                );
                throw;
            }
        }
        public async Task<IEnumerable<ProjectHistoryDto>> GetRecentHistory(int limit = 5, string? userId = null)
        {
            // If no userId, just return global recent history
            if (string.IsNullOrWhiteSpace(userId))
            {
                var history = await _historyService.GetRecentHistory(limit);
                return ProjectHistoryMapper.ToDtos(history);
            }

            // Get recent history entries and filter by user's project access
            var historyAll = await _historyService.GetRecentHistory(limit * 5); // fetch more, then filter

            var accessibleProjects = (await _repository.GetByUserAccessAsync(userId)).Select(p => p.Id).ToHashSet();

            var filtered = historyAll.Where(h => h.ProjectId != null && accessibleProjects.Contains(h.ProjectId)).OrderByDescending(h => h.CreatedAt).Take(limit);

            return ProjectHistoryMapper.ToDtos(filtered);
        }

        public async Task FixDirectionAndDivisionIdAsync()
        {
            try
            {
                var projects = await _repository.GetAllAsync();
                foreach (var project in projects)
                {
                    if (string.IsNullOrWhiteSpace(project.DirectionId))
                    {
                        project.DirectionId = project.Initiator?.Division?.DirectionId;
                    }
                    if (string.IsNullOrWhiteSpace(project.DivisionId))
                    {
                        project.DivisionId = project.Initiator?.DivisionId;
                    }
                    await _repository.UpdateAsync(project);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to fix Direction and Division IDs for projects");
                throw;
            }
        }
    }
}
