using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Mappers;
using sigao.api.Core.Services;
using sigao.api.Models;
using sigao.api.Core.Interfaces;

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
            ILogger<ProjectService> logger)
        {
            _repository = repository;
            _propertiesService = propertiesService;
            _historyService = historyService;
            _bidService = bidService;
            _logger = logger;
        }

        public async Task<IEnumerable<ProjectDto>> GetAllAsync()
        {
            try
            {
                _logger.LogInformation("Retrieving all projects");
                var projects = await _repository.GetAllAsync();
                _logger.LogInformation("Retrieved {Count} projects", projects.Count());
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving all projects");
                throw;
            }
        }

        public async Task<ProjectDto?> GetByIdAsync(string id)
        {
            try
            {
                _logger.LogInformation("Retrieving project with ID: {ProjectId}", id);
                var project = await _repository.GetByIdAsync(id);

                if (project == null)
                {
                    _logger.LogWarning("Project with ID: {ProjectId} not found", id);
                    return null;
                }

                _logger.LogDebug("Successfully retrieved project {ProjectId}", id);
                return ProjectMapper.ToDto(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving project with ID: {ProjectId}", id);
                throw;
            }
        }

        public async Task<ProjectDto> CreateAsync(Project project)
        {
            try
            {
                _logger.LogInformation("Creating new project. Name: {ProjectName}, ProjectMasterId: {ProjectMasterId}",
                    project.Name, project.ProjectMasterId);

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
                _logger.LogInformation("Successfully created project. ID: {ProjectId}, Name: {ProjectName}",
                    created.Id, created.Name);

                ProjectDto projectDto = ProjectMapper.ToDto(created);
                return projectDto;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating project. Name: {ProjectName}", project.Name);
                throw;
            }
        }

        public async Task UpdateAsync(string id, ProjectDto projectDto)
        {
            try
            {
                _logger.LogInformation("Updating project. ID: {ProjectId}", id);

                var existing = await _repository.GetWithDetailsAsync(id);
                if (existing == null)
                {
                    _logger.LogWarning("Project not found for update. ID: {ProjectId}", id);
                    throw new KeyNotFoundException($"Project with id {id} not found");
                }

                _logger.LogDebug("Updating basic properties for project {ProjectId}", id);
                _propertiesService.UpdateProjectProperties(existing, projectDto);

                _logger.LogDebug("Updating bids for project {ProjectId}", id);
                _bidService.UpdateBids(existing, projectDto);

                _logger.LogDebug("Updating project history for project {ProjectId}", id);
                await _historyService.UpdateProjectHistory(projectDto);

                await _repository.UpdateAsync(existing);
                _logger.LogInformation("Successfully updated project {ProjectId}", id);
            }
            catch (Exception ex) when (ex is not KeyNotFoundException)
            {
                _logger.LogError(ex, "Error updating project {ProjectId}", id);
                throw;
            }
        }


        public async Task DeleteAsync(string id)
        {
            try
            {
                _logger.LogInformation("Deleting project. ID: {ProjectId}", id);

                var exists = await _repository.ExistsAsync(id);
                if (!exists)
                {
                    _logger.LogWarning("Project not found for deletion. ID: {ProjectId}", id);
                    throw new KeyNotFoundException($"Project with id {id} not found");
                }

                await _repository.DeleteAsync(id);
                _logger.LogInformation("Successfully deleted project {ProjectId}", id);
            }
            catch (Exception ex) when (ex is not KeyNotFoundException)
            {
                _logger.LogError(ex, "Error deleting project {ProjectId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByProjectMasterAsync(string projectMasterId)
        {
            try
            {
                _logger.LogInformation("Retrieving projects for ProjectMaster: {ProjectMasterId}", projectMasterId);
                var projects = await _repository.GetByProjectMasterAsync(projectMasterId);
                _logger.LogInformation("Retrieved {Count} projects for ProjectMaster {ProjectMasterId}",
                    projects.Count(), projectMasterId);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving projects for ProjectMaster {ProjectMasterId}", projectMasterId);
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByInitiatorAsync(string initiatorId)
        {
            try
            {
                _logger.LogInformation("Retrieving projects for Initiator: {InitiatorId}", initiatorId);
                var projects = await _repository.GetByInitiatorAsync(initiatorId);
                _logger.LogInformation("Retrieved {Count} projects for Initiator {InitiatorId}",
                    projects.Count(), initiatorId);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving projects for Initiator {InitiatorId}", initiatorId);
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByStageAsync(string stage)
        {
            try
            {
                _logger.LogInformation("Retrieving projects for Stage: {Stage}", stage);
                var projects = await _repository.GetByStageAsync(stage);
                _logger.LogInformation("Retrieved {Count} projects for Stage {Stage}",
                    projects.Count(), stage);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving projects for Stage {Stage}", stage);
                throw;
            }
        }

        public async Task<ProjectDto?> GetWithDetailsAsync(string id)
        {
            try
            {
                _logger.LogInformation("Retrieving project with details. ID: {ProjectId}", id);
                var project = await _repository.GetWithDetailsAsync(id);

                if (project == null)
                {
                    _logger.LogWarning("Project not found with details. ID: {ProjectId}", id);
                    return null;
                }

                _logger.LogDebug("Successfully retrieved project with details {ProjectId}", id);
                return ProjectMapper.ToDto(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving project with details {ProjectId}", id);
                throw;
            }
        }
    }
}

