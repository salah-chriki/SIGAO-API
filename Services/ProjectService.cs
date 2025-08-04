using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Mappers;
using sigao.api.Core.Services;
using sigao.api.Models;
using sigao.api.Core.Interfaces;
using Serilog;

namespace sigao.api.Services
{
    public class ProjectService : IProjectService
    {
        private readonly IProjectRepository _repository;
        private readonly IProjectPropertiesService _propertiesService;
        private readonly IProjectHistoryService _historyService;
        private readonly IBidService _bidService;

        public ProjectService(
            IProjectRepository repository,
            IProjectPropertiesService propertiesService,
            IProjectHistoryService historyService,
            IBidService bidService)
        {
            _repository = repository;
            _propertiesService = propertiesService;
            _historyService = historyService;
            _bidService = bidService;
        }

        public async Task<IEnumerable<ProjectDto>> GetAllAsync()
        {
            try
            {
                var projects = await _repository.GetAllAsync();
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to retrieve all projects");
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
                    Log.Warning("Project {ProjectId} not found", id);
                    return null;
                }
                return ProjectMapper.ToDto(project);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to get project {ProjectId}", id);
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
                    Log.Warning("Attempt to create project with empty name");
                    throw new ArgumentException("Project name is required");
                }

                if (string.IsNullOrWhiteSpace(project.ProjectMasterId))
                {
                    Log.Warning("Attempt to create project with empty ProjectMasterId");
                    throw new ArgumentException("Project Master ID is required");
                }
                if (string.IsNullOrWhiteSpace(project.InitiatorId))
                {
                    Log.Warning("Attempt to create project with empty InitiatorId");
                    throw new ArgumentException("Initiator ID is required");
                }

                var created = await _repository.AddAsync(project);
                return ProjectMapper.ToDto(created);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to create project {ProjectName}", project.Name);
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
                    Log.Warning("Project {ProjectId} not found for update", id);
                    throw new KeyNotFoundException($"Project with id {id} not found");
                }

                _propertiesService.UpdateProjectProperties(existing, projectDto);
                _bidService.UpdateBids(existing, projectDto);
                await _historyService.UpdateProjectHistory(projectDto);
                await _repository.UpdateAsync(existing);
            }
            catch (Exception ex) when (ex is not KeyNotFoundException)
            {
                Log.Error(ex, "Failed to update project {ProjectId}", id);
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
                    Log.Warning("Project {ProjectId} not found for deletion", id);
                    throw new KeyNotFoundException($"Project with id {id} not found");
                }

                await _repository.DeleteAsync(id);
            }
            catch (Exception ex) when (ex is not KeyNotFoundException)
            {
                Log.Error(ex, "Failed to delete project {ProjectId}", id);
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
                Log.Error(ex, "Failed to get projects for ProjectMaster {ProjectMasterId}", projectMasterId);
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
                Log.Error(ex, "Failed to get projects for Initiator {InitiatorId}", initiatorId);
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
                Log.Error(ex, "Failed to get projects for Stage {Stage}", stage);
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
                    Log.Warning("Project {ProjectId} not found with details", id);
                    return null;
                }
                return ProjectMapper.ToDto(project);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to get project details for {ProjectId}", id);
                throw;
            }
        }
    }
}

